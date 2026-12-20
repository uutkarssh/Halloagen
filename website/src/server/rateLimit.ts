/**
 * Tiny in-memory sliding-window rate limiter (per IP).
 * 10 requests / minute on the generation endpoints; /api/health is exempt.
 * Good enough for a single Node process; swap for Redis if you scale out.
 */

const WINDOW_MS = 60_000;
const MAX_HITS = 10;

const buckets = new Map<string, number[]>();

export function clientIp(req: Request): string {
  const fwd = req.headers.get("x-forwarded-for");
  if (fwd) return fwd.split(",")[0].trim();
  return req.headers.get("x-real-ip")?.trim() || "local";
}

export function hitRateLimit(req: Request): { allowed: boolean; retryAfterSec: number } {
  const ip = clientIp(req);
  const now = Date.now();
  const hits = (buckets.get(ip) || []).filter((t) => now - t < WINDOW_MS);
  if (hits.length >= MAX_HITS) {
    buckets.set(ip, hits);
    const oldest = hits[0];
    return { allowed: false, retryAfterSec: Math.max(1, Math.ceil((WINDOW_MS - (now - oldest)) / 1000)) };
  }
  hits.push(now);
  buckets.set(ip, hits);
  return { allowed: true, retryAfterSec: 0 };
}

/** Prevent the map from growing forever. */
setInterval(() => {
  const now = Date.now();
  for (const [ip, hits] of buckets) {
    const alive = hits.filter((t) => now - t < WINDOW_MS);
    if (alive.length === 0) buckets.delete(ip);
    else buckets.set(ip, alive);
  }
}, 60_000).unref?.();
