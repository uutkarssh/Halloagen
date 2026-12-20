"use client";

import { useEffect, useRef, useState } from "react";
import EngineStatusCard from "./EngineStatusCard";
import { fetchHealth, type EngineHealthView } from "@/lib/voiceApi";

/**
 * Live hero card: polls /api/health every 20 s while the engine is down
 * (matching the banner re-check) and every 60 s while healthy.
 */
export default function EngineStatusLive() {
  const [health, setHealth] = useState<EngineHealthView | null>(null);
  const healthRef = useRef<EngineHealthView | null>(null);

  useEffect(() => {
    let alive = true;
    let timer: number | undefined;

    const tick = async () => {
      try {
        const h = await fetchHealth();
        if (alive) {
          healthRef.current = h;
          setHealth(h);
        }
      } catch {
        if (alive) {
          const fallback: EngineHealthView = {
            ok: false,
            state: "unreachable",
            detail: "The health endpoint did not answer.",
            engine: null,
            checkedAt: Date.now(),
          };
          healthRef.current = fallback;
          setHealth(fallback);
        }
      }
      if (alive) {
        const gap = healthRef.current?.ok ? 60_000 : 20_000;
        timer = window.setTimeout(tick, gap);
      }
    };

    void tick();
    return () => {
      alive = false;
      if (timer) window.clearTimeout(timer);
    };
  }, []);

  return <EngineStatusCard health={health} />;
}
