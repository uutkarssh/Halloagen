"use client";

import { WaveIcon, SleepIcon } from "@/components/icons";
import type { EngineHealthView } from "@/lib/voiceApi";

/**
 * Live engine card in the hero: the tool's control-room tile.
 * Shows the real model, device, sample rate and speed — the honest numbers.
 */
export default function EngineStatusCard({ health }: { health: EngineHealthView | null }) {
  if (!health) {
    return (
      <div className="cell p-5 flex flex-col justify-center gap-4 skeleton min-h-[220px]">
        <p className="dsp dsp-sm">ENGINE.</p>
        <p className="lbl-sm opacity-60">CHECKING THE ENGINE…</p>
      </div>
    );
  }

  const e = health.engine;
  const ready = health.state === "ready";
  const stateLabel =
    health.state === "ready"
      ? "READY"
      : health.state === "busy"
        ? "BUSY"
        : health.state === "asleep"
          ? "ASLEEP"
          : health.state === "waking"
            ? "WAKING UP"
            : health.state === "unconfigured"
              ? "NOT SET"
              : "NO ANSWER";

  return (
    <div
      className={`cell p-5 flex flex-col gap-4 min-h-[220px] ${ready ? "" : health.state === "busy" || health.state === "waking" ? "bg-signal" : "bg-alert"}`}
    >
      <div className="flex items-center justify-between gap-4">
        <p className="dsp dsp-sm flex items-center gap-3">
          {ready ? <WaveIcon className="w-7 h-7" aria-hidden="true" /> : <SleepIcon className="w-7 h-7" aria-hidden="true" />}
          ENGINE.
        </p>
        <span className="chip">{stateLabel}</span>
      </div>

      <ul className="flex flex-col gap-1.5">
        {e ? (
          <>
            <Row label="MODEL" value={e.modelLabel.toUpperCase()} />
            <Row label="DEVICE" value={`${e.device.toUpperCase()}${e.lastRtf ? ` · RTF ${e.lastRtf.toFixed(1)}` : ""}`} />
            <Row label="OUTPUT" value={`${(e.sampleRate / 1000).toFixed(1)} KHZ WAV`} />
            <Row label="GENERATIONS" value={String(e.generations ?? 0)} />
          </>
        ) : (
          <Row label="MODEL" value={health.detail ? "UNAVAILABLE" : "UNKNOWN"} />
        )}
      </ul>

      <p className="lbl-xs opacity-70 mt-auto">
        {e && !e.supportsDesign
          ? "THIS BUILD RUNS A CPU-CLASS MODEL (ZH + EN SPEECH STRONGEST). VOXCPM2 UNLOCKS FULL VOICE DESIGN."
          : "AUTO-PAUSES AFTER 30 MIN IDLE. THE SITE KEEPS WORKING; THE ENGINE NAPS."}
      </p>
    </div>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <li className="flex items-baseline justify-between gap-4 border-b border-ink/20 pb-1.5">
      <span className="lbl-xs opacity-60">{label}</span>
      <span className="lbl-sm text-right">{value}</span>
    </li>
  );
}
