/**
 * Shared input validation for the voice API routes.
 * Every rule returns a friendly, client-safe message; none of them ever
 * echo back secrets.
 */

export class ValidationError extends Error {
  status = 400;
}

export const MAX_TEXT_CHARS = 1000;
export const MAX_DESCRIPTION_CHARS = 200;
export const MAX_TRANSCRIPT_CHARS = 800;
export const MAX_AUDIO_BYTES = 10 * 1024 * 1024; // 10 MB
/** UI/upload ceiling; with a transcript OmniVoice only accepts 20 s. */
export const MAX_REFERENCE_SECONDS = 30;
/** With a matching transcript the engine hard-rejects longer clips. */
export const MAX_TRANSCRIPT_REFERENCE_SECONDS = 20;
export const MIN_REFERENCE_SECONDS = 0.5;

export function cleanText(v: unknown, field: string, max: number): string {
  if (typeof v !== "string") throw new ValidationError(`${field} is required.`);
  const t = v.trim();
  if (!t) throw new ValidationError(`${field} is required.`);
  if (t.length > max) throw new ValidationError(`${field} is longer than ${max} characters.`);
  return t;
}

/** OmniVoice generation knobs: guidance_scale (1–3) and num_step (1–30). */
export function cleanParams(raw: unknown): { guidanceScale: number; numStep: number; seed?: number } {
  const p = (raw && typeof raw === "object" ? raw : {}) as Record<string, unknown>;
  const guidance = p.guidanceScale === undefined ? 2.0 : Number(p.guidanceScale);
  if (!Number.isFinite(guidance) || guidance < 1 || guidance > 3)
    throw new ValidationError("guidance (cfg) must be between 1.0 and 3.0.");
  const steps = p.numStep === undefined ? 10 : Number(p.numStep);
  if (!Number.isInteger(steps) || steps < 1 || steps > 30)
    throw new ValidationError("steps must be an integer between 1 and 30.");
  const out: { guidanceScale: number; numStep: number; seed?: number } = {
    guidanceScale: Math.round(guidance * 10) / 10,
    numStep: steps,
  };
  if (p.seed !== undefined && p.seed !== null && p.seed !== "") {
    const seed = Number(p.seed);
    if (!Number.isInteger(seed) || seed < 0 || seed > 2147483647)
      throw new ValidationError("seed must be an integer between 0 and 2147483647.");
    out.seed = seed;
  }
  return out;
}

/** Sniff the real container type from magic bytes — never trust the mime. */
export function sniffAudioType(buf: ArrayBuffer): "wav" | "mp3" | "m4a" | "unknown" {
  const b = new Uint8Array(buf, 0, Math.min(12, buf.byteLength));
  const ascii = (i: number, len: number) => String.fromCharCode(...b.slice(i, i + len));
  if (ascii(0, 4) === "RIFF" && ascii(8, 4) === "WAVE") return "wav";
  if (ascii(0, 3) === "ID3" || (b[0] === 0xff && (b[1] & 0xe0) === 0xe0)) return "mp3";
  if (ascii(4, 4) === "ftyp") return "m4a";
  return "unknown";
}

/** Parse a PCM WAV header to get the real duration in seconds. */
export function wavDurationSec(buf: ArrayBuffer): number | null {
  try {
    const view = new DataView(buf);
    if (ascii4(view, 0) !== "RIFF" || ascii4(view, 8) !== "WAVE") return null;
    let pos = 12;
    let rate = 0;
    let channels = 0;
    let bits = 0;
    let dataBytes = 0;
    while (pos + 8 <= buf.byteLength) {
      const id = ascii4(view, pos);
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

function ascii4(view: DataView, offset: number): string {
  let s = "";
  for (let i = 0; i < 4; i++) s += String.fromCharCode(view.getUint8(offset + i));
  return s;
}

export function validateReference(
  buf: ArrayBuffer,
  claimedDuration: number,
): { durationSec: number } {
  if (buf.byteLength === 0) throw new ValidationError("A reference audio file is required.");
  if (buf.byteLength > MAX_AUDIO_BYTES)
    throw new ValidationError(`Reference clip is too large (${(buf.byteLength / 1048576).toFixed(1)} MB). Limit is 10 MB.`);
  const type = sniffAudioType(buf);
  if (type === "unknown") throw new ValidationError("Unsupported reference format. Use WAV, MP3 or M4A.");
  const parsed = type === "wav" ? wavDurationSec(buf) : null;
  const duration = parsed ?? (Number.isFinite(claimedDuration) && claimedDuration > 0 ? claimedDuration : 0);
  if (duration <= 0 && type !== "wav") {
    // Non-WAV with no claimed duration: rely on the client's durationSec.
    throw new ValidationError("Could not determine the clip length. Re-upload the file.");
  }
  if (duration > MAX_REFERENCE_SECONDS + 0.5)
    throw new ValidationError(`Reference clip is ${duration.toFixed(1)}s long. Keep it under 30 seconds.`);
  if (duration > 0 && duration < MIN_REFERENCE_SECONDS)
    throw new ValidationError("Reference clip is too short — record at least half a second.");
  return { durationSec: duration || claimedDuration };
}
