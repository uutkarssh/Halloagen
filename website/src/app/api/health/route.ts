import { checkHealth } from "@/server/voiceEngine";
import { jsonOk } from "@/server/http";

export const dynamic = "force-dynamic";
export const maxDuration = 30;

/**
 * GET /api/health — the browser's only view of the engine state.
 * Always answers 200 with a state, so the UI can pick the right banner
 * without ever seeing a raw proxy error.
 */
export async function GET() {
  const health = await checkHealth();
  return jsonOk({
    health: {
      state: health.state,
      ok: health.ok,
      detail: health.detail || null,
      engine: health.engine || null,
      checkedAt: health.checkedAt,
    },
  });
}
