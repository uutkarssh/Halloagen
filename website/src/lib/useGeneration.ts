"use client";

import { useCallback, useEffect, useRef, useState } from "react";

/**
 * Wraps a generation call with an honest elapsed-time state.
 * The engine gives no progress feed on this build, so the UI shows the
 * clock instead: "GENERATING — 12s. CPU ENGINES ARE SLOW. THIS IS NORMAL."
 */
export function useGeneration() {
  const [running, setRunning] = useState(false);
  const [elapsed, setElapsed] = useState(0);
  const startedRef = useRef(0);
  const timerRef = useRef<number | null>(null);

  const stopTimer = useCallback(() => {
    if (timerRef.current !== null) {
      window.clearInterval(timerRef.current);
      timerRef.current = null;
    }
  }, []);

  useEffect(() => stopTimer, [stopTimer]);

  const run = useCallback(
    async <T,>(fn: () => Promise<T>): Promise<T> => {
      if (running) return Promise.reject(new Error("Already running."));
      setRunning(true);
      setElapsed(0);
      startedRef.current = Date.now();
      stopTimer();
      timerRef.current = window.setInterval(() => {
        setElapsed((Date.now() - startedRef.current) / 1000);
      }, 500);
      try {
        return await fn();
      } finally {
        stopTimer();
        setRunning(false);
      }
    },
    [running, stopTimer],
  );

  return { running, elapsed, run };
}

export function phaseFor(elapsed: number): string {
  if (elapsed < 3) return "WARMING UP THE ENGINE";
  if (elapsed < 12) return "DIFFUSING AUDIO SAMPLES";
  if (elapsed < 40) return "STILL DIFFUSING. CPU ENGINES ARE SLOW — THIS IS NORMAL.";
  return "HOLD ON. LONG TEXTS CAN TAKE A COUPLE OF MINUTES ON A CPU ENGINE.";
}
