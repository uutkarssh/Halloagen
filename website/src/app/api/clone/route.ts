import {
  generate,
  uploadReferenceVoice,
  deleteReferenceVoice,
  EngineError,
} from "@/server/voiceEngine";
import { hitRateLimit } from "@/server/rateLimit";
import { jsonError } from "@/server/http";
import {
  cleanParams,
  cleanText,
  validateReference,
  MAX_TEXT_CHARS,
  MAX_TRANSCRIPT_CHARS,
  MAX_DESCRIPTION_CHARS,
} from "@/server/validate";

export const dynamic = "force-dynamic";
export const maxDuration = 300;

/**
 * POST /api/clone — voice cloning from a reference clip.
 * multipart/form-data fields:
 *   audio        the reference clip (wav/mp3/m4a, <= 10 MB, <= 30 s)
 *   mode         "controllable" (reference only, optional style) or
 *                "ultimate" (reference + exact transcript)
 *   text         the new text to speak
 *   transcript   required for ultimate mode: exactly what the clip says
 *   styleText    optional parenthetical style, e.g. "slightly faster, cheerful tone"
 *   consent      must be "true": "I own this voice or have permission to use it."
 *   durationSec  clip length as measured by the browser
 *   params       JSON string { cfg_value, inference_timesteps, seed }
 */
export async function POST(req: Request) {
  const rl = hitRateLimit(req);
  if (!rl.allowed) {
    return jsonError(`Too many requests. Try again in ${rl.retryAfterSec}s.`, "rate_limited", 429);
  }

  let form: FormData;
  try {
    form = await req.formData();
  } catch {
    return jsonError("Expected multipart/form-data.", "bad_form", 400);
  }

  const consent = form.get("consent");
  if (consent !== "true") {
    return jsonError(
      "You must confirm you own this voice or have permission to use it.",
      "consent_required",
      403,
    );
  }

  const mode = form.get("mode") === "ultimate" ? "ultimate" : "controllable";

  let text: string;
  let params: { cfg_value: number; inference_timesteps: number; seed?: number };
  let transcript = "";
  let styleText = "";
  try {
    text = cleanText(form.get("text"), "Text", MAX_TEXT_CHARS);
    params = cleanParams(safeJson(form.get("params")));
    const rawTranscript = form.get("transcript");
    if (typeof rawTranscript === "string") {
      transcript = rawTranscript.trim();
      if (transcript.length > MAX_TRANSCRIPT_CHARS)
        throw new Error(`Transcript is longer than ${MAX_TRANSCRIPT_CHARS} characters.`);
    }
    const rawStyle = form.get("styleText");
    if (typeof rawStyle === "string") styleText = rawStyle.trim().replace(/[()（）]/g, "").slice(0, MAX_DESCRIPTION_CHARS);
    if (mode === "ultimate" && !transcript) {
      throw new Error("Ultimate cloning needs the exact transcript of the reference clip.");
    }
  } catch (e) {
    const msg = e instanceof Error ? e.message : "Invalid input.";
    return jsonError(msg, "invalid_input", 400);
  }

  const file = form.get("audio");
  if (!(file instanceof File)) {
    return jsonError("A reference audio file is required.", "no_audio", 400);
  }
  if (file.size > 10 * 1024 * 1024) {
    return jsonError("Reference clip is larger than 10 MB.", "file_too_large", 413);
  }

  const buf = await file.arrayBuffer();
  let durationSec: number;
  try {
    ({ durationSec } = validateReference(buf, Number(form.get("durationSec") || 0)));
  } catch (e) {
    const msg = e instanceof Error ? e.message : "Invalid reference audio.";
    return jsonError(msg, "invalid_audio", 400);
  }

  // Reference text: controllable mode may carry a parenthetical style.
  const finalText = mode === "controllable" && styleText ? `(${styleText})${text}` : text;

  let voiceId: string | null = null;
  try {
    voiceId = await uploadReferenceVoice(buf, file.name || "reference.wav", durationSec, 16000);
    const result = await generate({
      mode: "clone",
      text: finalText,
      voiceId,
      transcript: mode === "ultimate" ? transcript : null,
      params,
    });
    const headers = new Headers({
      "Content-Type": "audio/wav",
      "Cache-Control": "no-store",
      "X-Audio-Duration": String(result.durationSec),
      "X-Generation-Time": String(result.genSeconds),
      "X-Seed": String(params.seed ?? ""),
      "X-Mode": mode,
    });
    return new Response(result.audio, { status: 200, headers });
  } catch (e) {
    if (e instanceof EngineError) return jsonError(e.message, e.code, e.status);
    return jsonError("Cloning failed on the server.", "server_error", 500);
  } finally {
    if (voiceId) await deleteReferenceVoice(voiceId);
  }
}

function safeJson(v: FormDataEntryValue | null): unknown {
  if (typeof v !== "string" || !v) return {};
  try {
    return JSON.parse(v);
  } catch {
    return {};
  }
}
