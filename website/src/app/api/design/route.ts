import { generate, EngineError } from "@/server/voiceEngine";
import { hitRateLimit } from "@/server/rateLimit";
import { jsonError } from "@/server/http";
import { cleanParams, cleanText, MAX_DESCRIPTION_CHARS, MAX_TEXT_CHARS } from "@/server/validate";

export const dynamic = "force-dynamic";
export const maxDuration = 300;

/**
 * POST /api/design — voice design from a plain-language description.
 * Body: { description, text, params }
 * The engine prompt is built exactly as VoxCPM expects it:
 *   "(A young woman, gentle and sweet voice)Hello!"
 */
export async function POST(req: Request) {
  const rl = hitRateLimit(req);
  if (!rl.allowed) {
    return jsonError(`Too many requests. Try again in ${rl.retryAfterSec}s.`, "rate_limited", 429);
  }

  let body: Record<string, unknown>;
  try {
    body = (await req.json()) as Record<string, unknown>;
  } catch {
    return jsonError("Invalid JSON body.", "bad_json", 400);
  }

  let description: string;
  let text: string;
  let params: { cfg_value: number; inference_timesteps: number; seed?: number };
  try {
    description = cleanText(body.description, "Voice description", MAX_DESCRIPTION_CHARS);
    text = cleanText(body.text, "Text", MAX_TEXT_CHARS);
    params = cleanParams(body.params);
  } catch (e) {
    const msg = e instanceof Error ? e.message : "Invalid input.";
    return jsonError(msg, "invalid_input", 400);
  }

  // Keep parentheses out of the description so the "(control)text" format stays valid.
  const clean = description.replace(/[()（）]/g, "").trim();

  try {
    const result = await generate({
      mode: "design",
      text: `(${clean})${text}`,
      params,
    });
    const headers = new Headers({
      "Content-Type": "audio/wav",
      "Cache-Control": "no-store",
      "X-Audio-Duration": String(result.durationSec),
      "X-Generation-Time": String(result.genSeconds),
      "X-Seed": String(params.seed ?? ""),
      "X-History-Id": result.engineHistoryId || "",
    });
    return new Response(result.audio, { status: 200, headers });
  } catch (e) {
    if (e instanceof EngineError) return jsonError(e.message, e.code, e.status);
    return jsonError("Generation failed on the server.", "server_error", 500);
  }
}
