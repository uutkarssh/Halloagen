/**
 * voiceEngine — the ONLY file that talks to the VoxCPM engine on the VPS.
 *
 * Swap the engine (GPU host, different VoxCPM model, GGUF build, custom
 * wrapper) by editing this one file. The routes and the UI never see the
 * engine's real URL or credentials — they only see the shapes below.
 *
 * Env (see .env.example):
 *   VOXCPM_API_URL        base URL of the engine (required)
 *   VOXCPM_API_KEY        optional; sent as a Bearer token if set
 *   INSTABOX_API_KEY      optional; used only to read machine state for
 *   INSTABOX_MACHINE_ID   an exact "asleep" / "running" health answer
 *
 * Engine contract (verified live against the deployed VoxCPM Studio):
 *   GET  /api/health           -> { status, busy, model_id, models, ... }
 *   POST /api/generate         -> WAV bytes + X-Audio-Duration /
 *                                  X-Generation-Time / X-History-Id headers
 *        body { mode: "tts" | "design" | "clone", text, voiceId?,
 *               transcript?, params: { cfg_value, inference_timesteps,
 *               seed, normalize } }
 *   POST /api/voices (form)    -> { voice: { id } }  (reference upload)
 *   DEL  /api/voices/{id}      -> { ok: true }
 * The engine answers 503 "Sandbox offline" while the VPS is suspended,
 * 409 { error: "busy" } while another generation is running, and
 * 400 { error: "cloning requires the transcript of the reference audio" }
 * when a reference clip has no transcript (Mode A on this engine build).
 */

const HEALTH_TIMEOUT_MS = 6_000;
const GENERATE_TIMEOUT_MS = 190_000; // CPU-only VPS: up to ~3 minutes
const INSTABOX_TIMEOUT_MS = 3_000;

export type EngineHealth = {
  ok: boolean;
  /** ready | waking | starting | busy | asleep | unconfigured | unreachable */
  state: "ready" | "waking" | "starting" | "busy" | "asleep" | "unconfigured" | "unreachable";
  detail?: string;
  engine?: {
    status: string;
    busy: boolean;
    modelId: string;
    modelLabel: string;
    sampleRate: number;
    device: string;
    lastRtf?: number;
    generations?: number;
    supportsDesign: boolean;
  };
  checkedAt: number;
};

export type GenerateParams = {
  cfg_value: number; // 1.0 .. 3.0, default 2.0
  inference_timesteps: number; // 1 .. 50, default 10 (lower = faster on CPU)
  seed?: number | null;
  normalize?: boolean;
};

export type GenerateResult = {
  audio: ArrayBuffer; // WAV bytes
  durationSec: number;
  genSeconds: number;
  engineHistoryId: string | null;
};

export class EngineError extends Error {
  code: string;
  status: number;
  constructor(code: string, message: string, status = 502) {
    super(message);
    this.code = code;
    this.status = status;
  }
}

function base(): string {
  const url = (process.env.VOXCPM_API_URL || "").trim();
  if (!url)
    throw new EngineError(
      "engine_unconfigured",
      "The voice engine URL is not configured on the server.",
      500,
    );
  return url.replace(/\/+$/, "");
}

function authHeaders(): Record<string, string> {
  const key = (process.env.VOXCPM_API_KEY || "").trim();
  const h: Record<string, string> = {};
  if (key) h.Authorization = `Bearer ${key}`;
  return h;
}

/** Never include credentials or the engine URL in any client-facing text. */
function describeNetworkFailure(): string {
  return "Could not reach the voice engine.";
}

async function fetchWithTimeout(url: string, init: RequestInit, ms: number): Promise<Response> {
  const ctl = new AbortController();
  const timer = setTimeout(() => ctl.abort(), ms);
  try {
    return await fetch(url, { ...init, signal: ctl.signal, cache: "no-store" });
  } finally {
    clearTimeout(timer);
  }
}

/* ------------------------------------------------------------------ */
/* Health                                                              */
/* ------------------------------------------------------------------ */

async function instaboxState(): Promise<"running" | "suspended" | "other" | "unknown"> {
  const key = (process.env.INSTABOX_API_KEY || "").trim();
  const machine = (process.env.INSTABOX_MACHINE_ID || "").trim();
  if (!key || !machine) return "unknown";
  try {
    const res = await fetchWithTimeout(
      `https://api.instabox.sh/v1/machines/${machine}`,
      { headers: { "X-API-Key": key } },
      INSTABOX_TIMEOUT_MS,
    );
    if (!res.ok) return "unknown";
    const body = (await res.json()) as { state?: string };
    if (body.state === "running") return "running";
    if (body.state === "suspended") return "suspended";
    return "other";
  } catch {
    return "unknown";
  }
}

export async function checkHealth(): Promise<EngineHealth> {
  const now = Date.now();
  let url: string;
  try {
    url = base();
  } catch {
    return { ok: false, state: "unconfigured", detail: "Engine URL missing on the server.", checkedAt: now };
  }

  // Definitive sleep answer from the VPS provider, when configured.
  const machineState = await instaboxState();
  if (machineState === "suspended") {
    return {
      ok: false,
      state: "asleep",
      detail: "The VPS is suspended. Only its owner can resume it.",
      checkedAt: now,
    };
  }

  let res: Response;
  try {
    res = await fetchWithTimeout(`${url}/api/health`, { headers: authHeaders() }, HEALTH_TIMEOUT_MS);
  } catch {
    // Proxy says the sandbox is off, or the network dropped: treat as asleep.
    return { ok: false, state: "asleep", detail: "The engine host did not answer.", checkedAt: now };
  }

  if (res.status === 503) {
    return { ok: false, state: "asleep", detail: "The engine host is paused.", checkedAt: now };
  }
  if (!res.ok) {
    return { ok: false, state: "unreachable", detail: `Engine answered HTTP ${res.status}.`, checkedAt: now };
  }

  let body: Record<string, unknown>;
  try {
    body = (await res.json()) as Record<string, unknown>;
  } catch {
    return { ok: false, state: "unreachable", detail: "Engine health response was not valid JSON.", checkedAt: now };
  }

  const status = typeof body.status === "string" ? body.status : "unknown";
  const busy = body.busy === true;
  const modelId = typeof body.model_id === "string" ? body.model_id : "unknown";
  const models = (body.models && typeof body.models === "object" ? body.models : {}) as Record<
    string,
    { label?: string }
  >;
  const modelLabel = models[modelId]?.label || modelId;
  return {
    ok: status === "ready",
    state:
      status === "ready"
        ? busy
          ? "busy"
          : "ready"
        : status === "starting" || status === "loading" || status === "waking"
          ? "waking"
          : "starting",
    checkedAt: now,
    engine: {
      status,
      busy,
      modelId,
      modelLabel,
      sampleRate: typeof body.sample_rate === "number" ? body.sample_rate : 0,
      device: typeof body.device === "string" ? body.device : "cpu",
      lastRtf: typeof body.last_rtf === "number" ? body.last_rtf : undefined,
      generations: typeof body.generations === "number" ? body.generations : undefined,
      supportsDesign: modelId.startsWith("voxcpm2"),
    },
  };
}

/* ------------------------------------------------------------------ */
/* Generation                                                          */
/* ------------------------------------------------------------------ */

export type EngineGenerateRequest = {
  mode: "tts" | "design" | "clone";
  text: string;
  voiceId?: string | null;
  transcript?: string | null;
  params: GenerateParams;
};

export async function generate(req: EngineGenerateRequest): Promise<GenerateResult> {
  const url = base();
  const payload: Record<string, unknown> = {
    mode: req.mode,
    text: req.text,
    params: {
      cfg_value: req.params.cfg_value,
      inference_timesteps: req.params.inference_timesteps,
      seed: req.params.seed ?? null,
      normalize: req.params.normalize ?? true,
    },
  };
  if (req.voiceId) payload.voiceId = req.voiceId;
  if (req.transcript) payload.transcript = req.transcript;

  let res: Response;
  try {
    res = await fetchWithTimeout(
      `${url}/api/generate`,
      {
        method: "POST",
        headers: { "Content-Type": "application/json", ...authHeaders() },
        body: JSON.stringify(payload),
      },
      GENERATE_TIMEOUT_MS,
    );
  } catch {
    // Slow engine or a suspended VPS that is waking on the visit.
    throw new EngineError(
      "engine_timeout_or_offline",
      "The voice engine did not answer in time. It may be asleep or busy — check the status banner and retry.",
      504,
    );
  }

  if (res.status === 409) {
    throw new EngineError(
      "engine_busy",
      "The engine is already generating for someone. Wait a moment and retry.",
      429,
    );
  }

  if (!res.ok) {
    let detail = "";
    try {
      const errBody = (await res.json()) as { error?: string; detail?: string };
      detail = errBody?.detail || errBody?.error || "";
    } catch {
      /* non-JSON error body */
    }
    if (detail.includes("transcript")) {
      throw new EngineError(
        "transcript_required",
        "This engine build only clones WITH a transcript. Switch to Ultimate cloning and type exactly what the reference clip says.",
        422,
      );
    }
    if (res.status === 400) {
      throw new EngineError("engine_rejected", detail || "The engine rejected the request.", 400);
    }
    if (res.status === 503) {
      throw new EngineError("engine_asleep", "The voice engine is asleep. Ask the owner to resume it.", 503);
    }
    throw new EngineError("engine_error", detail ? `Engine error: ${detail}` : describeNetworkFailure(), 502);
  }

  const audio = await res.arrayBuffer();
  if (audio.byteLength < 200) {
    throw new EngineError("engine_no_audio", "The engine returned no audio.", 502);
  }
  const num = (h: string | null): number => {
    const v = parseFloat(h || "");
    return Number.isFinite(v) ? v : 0;
  };
  return {
    audio,
    durationSec: num(res.headers.get("X-Audio-Duration")),
    genSeconds: num(res.headers.get("X-Generation-Time")),
    engineHistoryId: res.headers.get("X-History-Id"),
  };
}

/* ------------------------------------------------------------------ */
/* Reference-voice upload / cleanup (clone flows)                      */
/* ------------------------------------------------------------------ */

export async function uploadReferenceVoice(
  wav: ArrayBuffer,
  fileName: string,
  durationSec: number,
  sampleRate: number,
): Promise<string> {
  const url = base();
  const form = new FormData();
  form.append("audio", new Blob([wav], { type: "audio/wav" }), fileName || "reference.wav");
  form.append("name", "Halloagen clone reference");
  if (Number.isFinite(durationSec) && durationSec > 0) form.append("durationSec", String(durationSec));
  if (Number.isFinite(sampleRate) && sampleRate > 0) form.append("sampleRate", String(Math.round(sampleRate)));

  let res: Response;
  try {
    res = await fetchWithTimeout(`${url}/api/voices`, { method: "POST", body: form }, 30_000);
  } catch {
    throw new EngineError(
      "engine_unreachable",
      "Could not reach the voice engine to upload the reference clip.",
      502,
    );
  }
  if (!res.ok) {
    throw new EngineError(
      "engine_upload_failed",
      "The engine refused the reference clip (is it a valid audio file?).",
      502,
    );
  }
  const body = (await res.json()) as { voice?: { id?: string } };
  const id = body.voice?.id;
  if (!id) throw new EngineError("engine_upload_failed", "The engine did not confirm the reference upload.", 502);
  return id;
}

/** Best-effort cleanup — never throws. */
export async function deleteReferenceVoice(voiceId: string): Promise<void> {
  try {
    const url = base();
    await fetchWithTimeout(
      `${url}/api/voices/${voiceId}`,
      { method: "DELETE", ...authHeaders() },
      15_000,
    );
  } catch {
    /* ignore cleanup failures */
  }
}
