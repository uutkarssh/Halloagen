"use client";

import { DownloadIcon, WaveIcon } from "@/components/icons";
import { downloadBlob, clipName } from "@/lib/voiceApi";
import type { GeneratedClip } from "@/lib/voiceApi";

/**
 * Result cell used by Speak, Design and Clone: native audio element
 * (keyboard + screen-reader friendly, no custom player to break),
 * stats line and a WAV download button.
 */
export default function AudioResult({
  clip,
  mode,
  extra,
}: {
  clip: GeneratedClip;
  mode: string;
  extra?: { label: string; value: string }[];
}) {
  const url = URL.createObjectURL(clip.blob);
  const name = clipName(mode);

  return (
    <div className="bgrid">
      <div className="cell px-5 py-5 flex flex-col gap-4">
        <p className="dsp dsp-sm flex items-center gap-3">
          <WaveIcon className="w-6 h-6" aria-hidden="true" />
          FRESH AUDIO.
        </p>
        <audio controls preload="metadata" src={url} className="w-full" aria-label="Generated audio player" />
        <dl className="grid grid-cols-2 sm:grid-cols-4 gap-x-4 gap-y-2">
          <Stat label="LENGTH" value={`${clip.durationSec.toFixed(1)}S`} />
          <Stat label="TOOK" value={`${clip.genSeconds.toFixed(1)}S`} />
          <Stat label="SEED" value={clip.seed === null ? "RANDOM" : String(clip.seed)} />
          {extra?.map((x) => (
            <Stat key={x.label} label={x.label} value={x.value} />
          ))}
        </dl>
        <div className="flex items-center gap-3 flex-wrap">
          <button
            type="button"
            className="btn btn-solid"
            onClick={() => downloadBlob(clip.blob, name)}
          >
            <span>DOWNLOAD WAV</span>
            <DownloadIcon className="w-4 h-4" />
          </button>
          <p className="lbl-xs opacity-70">{name.toUpperCase()}</p>
        </div>
        <p className="lbl-xs opacity-70">
          SAVED TO HISTORY ON THIS DEVICE. SAME SEED + SAME TEXT = THE SAME VOICE.
        </p>
      </div>
    </div>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="lbl-xs opacity-60">{label}</dt>
      <dd className="lbl-sm">{value}</dd>
    </div>
  );
}
