/**
 * voiceEngine — the ONLY file that talks to the VoiceStudio backend on the VPS.
 *
 * The engine behind the site is VoiceStudio (github.com/debpalash/VoiceStudio)
 * running its default OmniVoice TTS engine (k2-fsa/OmniVoice). Swap engines or
 * hosts by editing this one file: the routes and the UI never see the engine's
 * real URL or credentials — only the shapes below.
 *
 * Env (see .env.example):
 *   VOICESTUDIO_API_URL     base URL of the backend (required)
 *   VOICESTUDIO_API_KEY     Bearer key; required for non-loopback callers
 *   INSTABOX_API_KEY        optional; used only to read machine state for
 *   INSTABOX_MACHINE_ID     an exact "asleep" / "running" health answer
 *
 * Backend contract (verified against the VoiceStudio backend source and its
 * OpenAPI document — voicestudio.sh/voicestudio-openapi.json):
 *   GET  /health                 -> 200 {status:"ok", device, engine, version}
 *                                   503 {status:"starting", step, label, ...}
 *   GET  /model/status           -> {status: idle|loading|ready, sub_stage,
 *                                    detail, error, checkpoint, loaded_at}
 *   GET  /sysinfo                -> {cpu, ram, total_ram, vram, gpu_active}
 *   POST /v1/audio/speech        -> WAV bytes (response_format="wav");
 *        body {model:"omnivoice", input, voice, response_format, speed,
 *              language?, seed?, num_step?, guidance_scale?, instruct?}
 *        errors come in OpenAI's shape {"error":{message,type,param,code}}
 *   POST /profiles (multipart)   -> the new profile record; `id` is the key
 *        fields name, ref_audio, ref_text, instruct?, kind="clone",
 *        language="Auto"
 *   DEL  /profiles/{id}          -> {deleted: id}
 * Every non-loopback request must carry `Authorization: Bearer <key>`.
 * OmniVoice outputs 24 kHz mono WAV and reads `instruct` as a fixed attribute
 * vocabulary (gender, age, pitch, whisper, English accents, Chinese dialects).
 */

const HEALTH_TIMEOUT_MS = 6_000;
const MODEL_STATUS_TIMEOUT_MS = 6_000;
const GENERATE_TIMEOUT_MS = 280_000; // route maxDuration is 300s on Vercel
const PROFILE_UPLOAD_TIMEOUT_MS = 60_000; // profile save may auto-transcribe
const PROFILE_DELETE_TIMEOUT_MS = 15_000;
const INSTABOX_TIMEOUT_MS = 3_000;

/** OmniVoice's documented output rate (24 kHz mono WAV). */
export const ENGINE_SAMPLE_RATE = 24_000;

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

export type SpeechParams = {
  guidanceScale: number; // 1.0 .. 3.0, default 2.0 (engine: guidance_scale)
  numStep: number; // 1 .. 30, default 10 (engine: num_step; 16 is the app default)
  seed?: number | null;
};

export type GenerateResult = {
  audio: ArrayBuffer; // WAV bytes
  durationSec: number;
  genSeconds: number;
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
  const url = (process.env.VOICESTUDIO_API_URL || "").trim();
  if (!url)
    throw new EngineError(
      "engine_unconfigured",
      "The voice engine URL is not configured on the server.",
      500,
    );
  return url.replace(/\/+$/, "");
}

function authHeaders(): Record<string, string> {
  const key = (process.env.VOICESTUDIO_API_KEY || "").trim();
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
    res = await fetchWithTimeout(`${url}/health`, { headers: authHeaders() }, HEALTH_TIMEOUT_MS);
  } catch {
    // Proxy says the host is off, or the network dropped: treat as asleep.
    return { ok: false, state: "asleep", detail: "The engine host did not answer.", checkedAt: now };
  }

  // Backend answers 503 {status:"starting"} while it boots.
  if (res.status === 503) {
    let step = "";
    try {
      const b = (await res.json()) as { status?: string; step?: string; label?: string };
      step = b.step || b.label || "";
    } catch {
      /* non-JSON body */
    }
    return {
      ok: false,
      state: "waking",
      detail: `The backend is starting${step ? ` (${step})` : ""}. First use after a wake-up also loads the model.`,
      checkedAt: now,
    };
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

  const device = typeof body.device === "string" ? body.device : "cpu";
  const engineLabel = typeof body.engine === "string" ? body.engine : "omnivoice";
  // OmniVoice loads lazily: the app can be up while the model is still loading.
  let modelState = "";
  try {
    const ms = await fetchWithTimeout(
      `${url}/model/status`,
      { headers: authHeaders() },
      MODEL_STATUS_TIMEOUT_MS,
    );
    if (ms.ok) {
      const msBody = (await ms.json()) as { status?: string };
      modelState = typeof msBody.status === "string" ? msBody.status : "";
    }
  } catch {
    /* model status is best-effort */
  }

  const supportsDesign = engineLabel.toLowerCase().includes("omnivoice");
  return {
    ok: body.status === "ok",
    state:
      modelState === "loading"
        ? "waking"
        : body.status === "ok"
          ? "ready"
          : body.status === "starting"
            ? "waking"
            : "starting",
    detail:
      modelState === "loading"
        ? "The speech model is loading into memory. Give it a minute."
        : undefined,
    checkedAt: now,
    engine: {
      status: body.status === "ok" ? "ready" : String(body.status ?? "unknown"),
      busy: false,
      modelId: "omnivoice",
      modelLabel: `OmniVoice (VoiceStudio)`,
      sampleRate: ENGINE_SAMPLE_RATE,
      device,
      supportsDesign,
    },
  };
}

/* ------------------------------------------------------------------ */
/* Speech generation (TTS, design, clone-through-profile)              */
/* ------------------------------------------------------------------ */

export type EngineSpeechRequest = {
  text: string;
  /** "default", or a clone profile id from createCloneProfile(). */
  voice?: string;
  /** ISO 639-1 hint; null/undefined omits the field (auto-detect). */
  language?: string | null;
  /** OmniVoice attribute tags for voice design / clone styling. */
  instruct?: string | null;
  params: SpeechParams;
};

/** Pull a readable message out of OpenAI-style or FastAPI error bodies. */
async function readEngineError(res: Response): Promise<{ message: string; code: string }> {
  let message = "";
  let code = "";
  try {
    const body = (await res.json()) as Record<string, unknown>;
    // OpenAI shape: {"error": {message, type, param, code}}
    const err = body.error as Record<string, unknown> | undefined;
    if (err && typeof err.message === "string") {
      message = err.message;
      code = typeof err.code === "string" ? err.code : "";
    } else if (typeof body.detail === "string") {
      message = body.detail;
    } else if (Array.isArray(body.detail) && body.detail.length > 0) {
      const first = body.detail[0] as { msg?: string } | undefined;
      message = (first && typeof first.msg === "string" && first.msg) || "The engine rejected the request.";
    }
  } catch {
    /* non-JSON error body */
  }
  return { message, code };
}

function mapEngineError(res: Response, message: string, code: string): EngineError {
  const lower = `${message} ${code}`.toLowerCase();

  if (res.status === 401 || res.status === 403) {
    return new EngineError(
      "engine_unauthorized",
      "The voice engine refused the site's API key. The site owner must check VOICESTUDIO_API_KEY.",
      502,
    );
  }

  if (lower.includes("busy") || (res.status === 503 && lower.includes("retry"))) {
    return new EngineError(
      "engine_busy",
      "The engine is already generating for someone. Wait a moment and retry.",
      429,
    );
  }

  if (lower.includes("clone_ref_too_long")) {
    return new EngineError(
      "reference_too_long",
      "This engine only accepts reference clips up to 20 seconds with a transcript. Trim the clip — and the transcript to the same passage — and retry.",
      422,
    );
  }

  if (
    lower.includes("transcript") ||
    lower.includes("transcribe") ||
    lower.includes("recognizer") ||
    lower.includes("speech-to-text")
  ) {
    return new EngineError(
      "transcript_required",
      "This engine needs the transcript of the reference clip. Switch to Ultimate cloning and type exactly what the clip says.",
      422,
    );
  }

  if (res.status === 400 || res.status === 422) {
    return new EngineError(
      "engine_rejected",
      message || "The engine rejected the request.",
      400,
    );
  }

  if (res.status === 503) {
    return new EngineError("engine_asleep", "The voice engine is asleep. Ask the owner to resume it.", 503);
  }

  return new EngineError("engine_error", message ? `Engine error: ${message}` : describeNetworkFailure(), 502);
}

export async function generateSpeech(req: EngineSpeechRequest): Promise<GenerateResult> {
  const url = base();
  const started = Date.now();
  const payload: Record<string, unknown> = {
    model: "omnivoice",
    input: req.text,
    voice: req.voice || "default",
    response_format: "wav",
    speed: 1,
    num_step: req.params.numStep,
    guidance_scale: req.params.guidanceScale,
  };
  if (req.language && req.language !== "auto") payload.language = req.language;
  if (req.params.seed !== undefined && req.params.seed !== null) payload.seed = req.params.seed;
  if (req.instruct && req.instruct.trim()) payload.instruct = req.instruct.trim();

  let res: Response;
  try {
    res = await fetchWithTimeout(
      `${url}/v1/audio/speech`,
      {
        method: "POST",
        headers: { "Content-Type": "application/json", ...authHeaders() },
        body: JSON.stringify(payload),
      },
      GENERATE_TIMEOUT_MS,
    );
  } catch {
    // Slow engine, a suspended VPS waking on the visit, or the first call
    // still downloading the multi-GB model weights.
    throw new EngineError(
      "engine_timeout_or_offline",
      "The voice engine did not answer in time. It may be asleep, busy, or loading its model after a restart — check the status banner and retry.",
      504,
    );
  }

  if (!res.ok) {
    const { message, code } = await readEngineError(res);
    throw mapEngineError(res, message, code);
  }

  const audio = await res.arrayBuffer();
  if (audio.byteLength < 200) {
    throw new EngineError("engine_no_audio", "The engine returned no audio.", 502);
  }
  // The engine returns raw WAV bytes with no timing headers, so measure here.
  const genSeconds = (Date.now() - started) / 1000;
  const durationSec = wavDuration(audio) ?? 0;
  return { audio, durationSec, genSeconds };
}

/** Minimal WAV header parse (44/46+ byte PCM header, mono or stereo). */
function wavDuration(buf: ArrayBuffer): number | null {
  try {
    const view = new DataView(buf);
    if (buf.byteLength < 44) return null;
    if (
      String.fromCharCode(view.getUint8(0), view.getUint8(1), view.getUint8(2), view.getUint8(3)) !== "RIFF" ||
      String.fromCharCode(view.getUint8(8), view.getUint8(9), view.getUint8(10), view.getUint8(11)) !== "WAVE"
    ) {
      return null;
    }
    let pos = 12;
    let rate = 0;
    let channels = 0;
    let bits = 0;
    let dataBytes = 0;
    while (pos + 8 <= buf.byteLength) {
      const id = String.fromCharCode(
        view.getUint8(pos),
        view.getUint8(pos + 1),
        view.getUint8(pos + 2),
        view.getUint8(pos + 3),
      );
      const size = view.getUint32(pos + 4, true);
      if (id === "fmt ") {
        channels = view.getUint16(pos + 10, true);
        rate = view.getUint32(pos + 12, true);
        bits = view.getUint16(pos + 22, true);
      } else if (id === "data") {
        dataBytes = size;
        break;
      }
      pos += 8 + size + (size % 2);
    }
    if (!rate || !channels || !bits || !dataBytes) return null;
    return dataBytes / (rate * channels * (bits / 8));
  } catch {
    return null;
  }
}

/* ------------------------------------------------------------------ */
/* Clone profiles (reference-voice upload / cleanup)                   */
/* ------------------------------------------------------------------ */

/**
 * Create a clone profile from a reference clip. The transcript (ref_text)
 * skips the backend's auto-transcription, which would otherwise need a
 * speech-recognition model this deployment does not install.
 */
export async function createCloneProfile(
  wav: ArrayBuffer,
  fileName: string,
  transcript: string,
  instruct?: string,
): Promise<string> {
  const url = base();
  const form = new FormData();
  form.append("name", "Halloagen clone reference");
  form.append(
    "ref_audio",
    new Blob([wav], { type: "audio/wav" }),
    fileName || "reference.wav",
  );
  form.append("ref_text", transcript || "");
  if (instruct && instruct.trim()) form.append("instruct", instruct.trim());
  form.append("kind", "clone");
  form.append("language", "Auto");

  let res: Response;
  try {
    res = await fetchWithTimeout(
      `${url}/profiles`,
      { method: "POST", body: form, headers: authHeaders() },
      PROFILE_UPLOAD_TIMEOUT_MS,
    );
  } catch {
    throw new EngineError(
      "engine_unreachable",
      "Could not reach the voice engine to upload the reference clip.",
      502,
    );
  }

  if (!res.ok) {
    const { message, code } = await readEngineError(res);
    throw mapEngineError(res, message, code);
  }

  const body = (await res.json()) as { id?: string };
  const id = body.id;
  if (!id) throw new EngineError("engine_upload_failed", "The engine did not confirm the reference upload.", 502);
  return id;
}

/** Best-effort cleanup — never throws. */
export async function deleteCloneProfile(profileId: string): Promise<void> {
  try {
    const url = base();
    await fetchWithTimeout(
      `${url}/profiles/${encodeURIComponent(profileId)}`,
      { method: "DELETE", headers: authHeaders() },
      PROFILE_DELETE_TIMEOUT_MS,
    );
  } catch {
    /* ignore cleanup failures */
  }
}
