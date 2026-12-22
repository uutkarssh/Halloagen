"use client";

import { RefreshIcon, SleepIcon, AlertIcon } from "@/components/icons";
import type { EngineHealthView } from "@/lib/voiceApi";

/**
 * The friendly status band. Shows when the engine is not usable:
 * asleep / waking / unconfigured / unreachable / busy.
 * Retry button re-checks instantly; the studio re-checks every 20 s
 * while this banner is visible.
 */
export default function EngineBanner({
  health,
  onRetry,
  retrying,
}: {
  health: EngineHealthView;
  onRetry: () => void;
  retrying: boolean;
}) {
  const red = health.state === "asleep" || health.state === "unconfigured" || health.state === "unreachable";
  const copy = bannerCopy(health);

  return (
    <div className={`bgrid lg:grid-cols-[110px_1fr_180px] ${red ? "bg-alert" : "bg-signal"}`} role="alert">
      <div className="cell flex items-center justify-center p-4">
        {red ? <SleepIcon className="w-9 h-9" aria-hidden="true" /> : <AlertIcon className="w-9 h-9" aria-hidden="true" />}
      </div>
      <div className="cell flex flex-col justify-center gap-2 px-5 py-4">
        <p className="dsp dsp-sm">{copy.title}</p>
        <p className="para max-w-[38rem]">{copy.body}</p>
      </div>
      <div className="cell flex items-center justify-center p-4">
        <button type="button" className="btn btn-solid" onClick={onRetry} disabled={retrying}>
          <span>{retrying ? "CHECKING…" : "RETRY"}</span>
          <RefreshIcon className="w-4 h-4" />
        </button>
      </div>
    </div>
  );
}

function bannerCopy(health: EngineHealthView): { title: string; body: string } {
  switch (health.state) {
    case "asleep":
      return {
        title: "VOICE ENGINE IS ASLEEP.",
        body:
          "The engine VPS auto-pauses after 30 minutes of idle and right now it is paused. Ask the owner to resume it — the tool re-checks every 20 seconds and unlocks itself the moment the engine is back.",
      };
    case "waking":
      return {
        title: "ENGINE IS WAKING UP.",
        body: "The host is booting or the speech model is loading. First generations after a wake-up can take an extra minute — or longer while the model weights load.",
      };
    case "starting":
      return {
        title: "ENGINE IS STARTING.",
        body: "The model is loading into memory. Give it a minute, then retry.",
      };
    case "busy":
      return {
        title: "ENGINE IS BUSY.",
        body: "Another generation is running on the single-slot CPU engine. It will free up in a moment.",
      };
    case "unconfigured":
      return {
        title: "ENGINE NOT CONFIGURED.",
        body: "The server has no VOICESTUDIO_API_URL set. The site owner must add it to the environment — see the README.",
      };
    default:
      return {
        title: "ENGINE NOT ANSWERING.",
        body: "The voice engine did not respond. It may be waking up or down. Retry in a few seconds.",
      };
  }
}
