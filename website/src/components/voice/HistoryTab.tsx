"use client";

import { DownloadIcon, TrashIcon, ClockIcon, WaveIcon } from "@/components/icons";
import { downloadBlob } from "@/lib/voiceApi";
import type { HistoryEntry } from "@/lib/historyStore";

function modeLabel(mode: HistoryEntry["mode"]): string {
  switch (mode) {
    case "tts":
      return "SPEAK";
    case "design":
      return "DESIGN";
    case "clone-controllable":
      return "CLONE · A";
    case "clone-ultimate":
      return "CLONE · B";
  }
}

export default function HistoryTab({
  entries,
  onRemove,
  onClear,
}: {
  entries: HistoryEntry[];
  onRemove: (id: string) => void;
  onClear: () => void;
}) {
  if (entries.length === 0) {
    return (
      <section className="bgrid" id="history" role="tabpanel" aria-labelledby="tab-history">
        <div className="cell px-5 py-12 flex flex-col items-center justify-center gap-3 text-center">
          <ClockIcon className="w-8 h-8 opacity-40" aria-hidden="true" />
          <p className="lbl-sm opacity-60">EMPTY. YOUR LAST 10 GENERATIONS LIVE HERE — IN THIS BROWSER ONLY.</p>
          <p className="lbl-xs opacity-50">TEXT, SETTINGS AND AUDIO. NO KEYS, NO SERVER, NO UPLOADS.</p>
        </div>
      </section>
    );
  }

  return (
    <section className="bgrid" id="history" role="tabpanel" aria-labelledby="tab-history">
      <div className="cell px-5 py-4 flex items-center justify-between gap-4 flex-wrap">
        <p className="lbl-sm flex items-center gap-2">
          <ClockIcon className="w-4 h-4" aria-hidden="true" />
          LAST {entries.length} GENERATION{entries.length === 1 ? "" : "S"} — STORED ON THIS DEVICE.
        </p>
        <button type="button" className="btn" onClick={onClear}>
          <span>CLEAR ALL</span>
          <TrashIcon className="w-4 h-4" />
        </button>
      </div>

      {entries.map((e) => (
        <div key={e.id} className="bgrid lg:grid-cols-[130px_1fr_190px]">
          <div className="cell px-4 py-4 flex lg:flex-col items-center lg:items-start justify-between gap-2">
            <span className="chip">{modeLabel(e.mode)}</span>
            <p className="lbl-xs opacity-60">{new Date(e.createdAt).toLocaleString()}</p>
          </div>

          <div className="cell px-4 py-4 flex flex-col gap-2 min-w-0">
            <p className="para break-words line-clamp-3">{e.text || "— no text —"}</p>
            {e.description && <p className="lbl-xs opacity-60">DESIGN: {e.description.toUpperCase()}</p>}
            {e.styleText && <p className="lbl-xs opacity-60">STYLE: {e.styleText.toUpperCase()}</p>}
            {e.transcript && <p className="lbl-xs opacity-60">CLIP SAID: {e.transcript.toUpperCase()}</p>}
            <p className="lbl-xs opacity-60">
              SEED {e.settings.seed ?? "RANDOM"} · GUIDANCE {e.settings.guidance.toFixed(1)} · STEPS {e.settings.steps} ·{" "}
              {e.durationSec.toFixed(1)}S AUDIO
            </p>
          </div>

          <div className="cell px-4 py-4 flex flex-col justify-center gap-2">
            {e.audioUrl ? (
              <audio controls preload="none" src={e.audioUrl} aria-label={`Audio for generation from ${new Date(e.createdAt).toLocaleString()}`} className="w-full" />
            ) : (
              <p className="lbl-xs counter-warn flex items-center gap-2">
                <WaveIcon className="w-4 h-4" aria-hidden="true" />
                AUDIO BLOB UNAVAILABLE — TEXT AND SETTINGS KEPT.
              </p>
            )}
            <div className="flex gap-2">
              <button
                type="button"
                className="btn flex-1 justify-center"
                disabled={!e.audioUrl}
                onClick={() => {
                  /* fetch the blob through the object URL */
                  fetch(e.audioUrl!)
                    .then((r) => r.blob())
                    .then((b) => downloadBlob(b, e.fileName))
                    .catch(() => {});
                }}
              >
                <DownloadIcon className="w-4 h-4" aria-hidden="true" />
                <span>WAV</span>
              </button>
              <button type="button" className="btn" onClick={() => onRemove(e.id)} aria-label={`Delete generation from ${new Date(e.createdAt).toLocaleString()}`}>
                <TrashIcon className="w-4 h-4" aria-hidden="true" />
              </button>
            </div>
          </div>
        </div>
      ))}
    </section>
  );
}
