"use client";

/** Browser-side client for the Halloagen voice API. No secrets, ever. */

export type EngineHealthView = {
  state: "ready" | "waking" | "starting" | "busy" | "asleep" | "unconfigured" | "unreachable";
  ok: boolean;
  detail: string | null;
  engine: {
    status: string;
    busy: boolean;
    modelId: string;
    modelLabel: string;
    sampleRate: number;
    device: string;
    lastRtf?: number;
    generations?: number;
    supportsDesign: boolean;
  } | null;
  checkedAt: number;
};

export type GenerateSettings = {
  cfg: number;
  timesteps: number;
  seed: number | null; // null = random each time
};

export type GeneratedClip = {
  blob: Blob;
  durationSec: number;
  genSeconds: number;
  seed: number | null;
};

export class ApiError extends Error {
  code: string;
  status: number;
  constructor(message: string, code: string, status: number) {
    super(message);
    this.code = code;
    this.status = status;
  }
}

async function errorFrom(res: Response): Promise<ApiError> {
  let message = `Request failed (HTTP ${res.status}).`;
  let code = `http_${res.status}`;
  try {
    const body = (await res.json()) as { error?: string; code?: string };
    if (body.error) message = body.error;
    if (body.code) code = body.code;
  } catch {
    /* keep defaults */
  }
  return new ApiError(message, code, res.status);
}

export async function fetchHealth(): Promise<EngineHealthView> {
  const res = await fetch("/api/health", { cache: "no-store" });
  if (!res.ok) throw await errorFrom(res);
  const body = (await res.json()) as { health?: EngineHealthView };
  if (!body.health) throw new ApiError("Bad health response.", "bad_health", 500);
  return body.health;
}

async function readClip(res: Response, seed: number | null): Promise<GeneratedClip> {
  if (!res.ok) throw await errorFrom(res);
  const blob = await res.blob();
  if (!blob || blob.size < 200) throw new ApiError("The engine returned no audio.", "no_audio", 502);
  return {
    blob,
    durationSec: parseFloat(res.headers.get("X-Audio-Duration") || "") || 0,
    genSeconds: parseFloat(res.headers.get("X-Generation-Time") || "") || 0,
    seed,
  };
}

export async function tts(text: string, language: string, s: GenerateSettings): Promise<GeneratedClip> {
  const res = await fetch("/api/tts", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      text,
      language,
      params: { cfg_value: s.cfg, inference_timesteps: s.timesteps, seed: s.seed },
    }),
  });
  return readClip(res, s.seed);
}

export async function design(description: string, text: string, s: GenerateSettings): Promise<GeneratedClip> {
  const res = await fetch("/api/design", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      description,
      text,
      params: { cfg_value: s.cfg, inference_timesteps: s.timesteps, seed: s.seed },
    }),
  });
  return readClip(res, s.seed);
}

export type CloneMode = "controllable" | "ultimate";

export async function clone(opts: {
  audio: Blob;
  fileName: string;
  durationSec: number;
  mode: CloneMode;
  text: string;
  transcript?: string;
  styleText?: string;
  settings: GenerateSettings;
}): Promise<GeneratedClip> {
  const form = new FormData();
  form.append("audio", opts.audio, opts.fileName);
  form.append("mode", opts.mode);
  form.append("text", opts.text);
  if (opts.transcript) form.append("transcript", opts.transcript);
  if (opts.styleText) form.append("styleText", opts.styleText);
  form.append("consent", "true");
  form.append("durationSec", String(opts.durationSec));
  form.append(
    "params",
    JSON.stringify({
      cfg_value: opts.settings.cfg,
      inference_timesteps: opts.settings.timesteps,
      seed: opts.settings.seed,
    }),
  );
  const res = await fetch("/api/clone", { method: "POST", body: form });
  return readClip(res, opts.settings.seed);
}

export function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 5000);
}

export function clipName(mode: string, at = new Date()): string {
  const stamp = at.toISOString().slice(0, 19).replace(/[:T-]/g, "");
  return `halloagen-${mode}-${stamp}.wav`;
}
