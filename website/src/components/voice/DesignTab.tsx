"use client";

import { useState } from "react";
import { WaveIcon, BoltIcon } from "@/components/icons";
import AudioResult from "./AudioResult";
import { CharCount } from "./SpeakTab";
import { useGeneration, phaseFor } from "@/lib/useGeneration";
import {
  design,
  ApiError,
  type GeneratedClip,
  type GenerateSettings,
  type EngineHealthView,
} from "@/lib/voiceApi";

const MAX_TEXT = 1000;
const MAX_DESC = 200;

/** Clickable preset descriptions — one tap fills the field.
 * OmniVoice reads a fixed attribute vocabulary: gender, age, pitch, whisper,
 * English accents and Chinese dialects. */
const PRESETS = [
  "female, young adult, high pitch",
  "male, middle-aged, moderate pitch, american accent",
  "male, elderly, low pitch, whisper",
  "female, teenager, high pitch, australian accent",
  "male, young adult, low pitch, british accent",
  "female, child, high pitch",
];

export default function DesignTab({
  health,
  settings,
  onClip,
  onError,
}: {
  health: EngineHealthView | null;
  settings: GenerateSettings;
  onClip: (clip: GeneratedClip, meta: Record<string, unknown>) => void;
  onError: (msg: string) => void;
}) {
  const [description, setDescription] = useState("");
  const [text, setText] = useState("");
  const [clip, setClip] = useState<GeneratedClip | null>(null);
  const gen = useGeneration();

  const supportsDesign = health?.engine?.supportsDesign ?? false;

  const disabled =
    gen.running ||
    description.trim().length === 0 ||
    text.trim().length === 0 ||
    text.length > MAX_TEXT ||
    description.length > MAX_DESC ||
    !health ||
    health.state !== "ready";

  async function handleGenerate() {
    try {
      const result = await gen.run(() => design(description, text, settings));
      setClip(result);
      onClip(result, { mode: "design", text, description, settings });
    } catch (e) {
      const msg = e instanceof ApiError ? e.message : "Generation failed. Check the status banner and retry.";
      onError(msg);
    }
  }

  return (
    <section className="bgrid" id="design" role="tabpanel" aria-labelledby="tab-design">
      <div className="cell px-5 py-5 flex flex-col gap-3">
        <div className="flex items-center justify-between gap-4">
          <h3 className="lbl flex items-center gap-2">
            <WaveIcon className="w-4 h-4" aria-hidden="true" />
            DESCRIBE THE VOICE.
          </h3>
          <CharCount n={description.length} max={MAX_DESC} />
        </div>
        <textarea
          id="design-desc"
          className="inp w-full min-h-[70px]"
          placeholder="Attributes, comma-separated: gender, age, pitch, accent. Example: female, young adult, high pitch, british accent."
          value={description}
          maxLength={MAX_DESC + 50}
          onChange={(e) => setDescription(e.target.value)}
          aria-label="Voice description"
        />
        <p className="lbl-xs opacity-70">
          OMNIVOICE DESIGNS FROM A FIXED VOCABULARY: GENDER (MALE/FEMALE) · AGE (CHILD…ELDERLY) · PITCH (VERY LOW…VERY
          HIGH) · WHISPER · ENGLISH ACCENTS · CHINESE DIALECTS. OTHER WORDS ARE IGNORED.
        </p>
        <div className="flex flex-wrap gap-2" role="group" aria-label="Preset voice descriptions">
          {PRESETS.map((p) => (
            <button key={p} type="button" className="chip" onClick={() => setDescription(p)}>
              {p.toUpperCase()}
            </button>
          ))}
        </div>
      </div>

      <div className="cell px-5 py-5 flex flex-col gap-3">
        <div className="flex items-center justify-between gap-4">
          <label htmlFor="design-text" className="lbl">
            WHAT IT SAYS.
          </label>
          <CharCount n={text.length} max={MAX_TEXT} />
        </div>
        <textarea
          id="design-text"
          className="inp w-full min-h-[90px]"
          placeholder="The text the designed voice will speak."
          value={text}
          maxLength={MAX_TEXT + 200}
          onChange={(e) => setText(e.target.value)}
        />
        <p className="lbl-xs opacity-70 break-all">
          SENT AS INSTRUCT: {description.trim() || "…"}
        </p>
      </div>

      {!supportsDesign && (
        <div className="cell bg-signal px-5 py-4 flex items-start gap-3">
          <BoltIcon className="w-5 h-5 flex-none mt-0.5" aria-hidden="true" />
          <p className="para">
            THIS ENGINE DOES NOT DESIGN FROM A DESCRIPTION. THE REQUEST WILL STILL RUN, BUT THE DESCRIPTION MAY BE
            IGNORED.
          </p>
        </div>
      )}

      <div className="cell bg-signal px-5 py-5 flex flex-col gap-3">
        <button type="button" className="btn btn-solid" onClick={handleGenerate} disabled={disabled}>
          <span>{gen.running ? `DESIGNING — ${gen.elapsed.toFixed(0)}S` : "DESIGN THE VOICE"}</span>
          <WaveIcon className="w-4 h-4" />
        </button>
        <p className="lbl-xs opacity-80">{gen.running ? phaseFor(gen.elapsed) : "NO REFERENCE AUDIO NEEDED."}</p>
      </div>

      {gen.running && (
        <div className="cell px-5 py-6 skeleton" aria-busy="true">
          <div className="flex flex-col gap-3">
            <span className="lbl-sm block h-3 w-40 skeleton" />
            <span className="lbl-sm block h-3 w-64 skeleton" />
          </div>
        </div>
      )}
      {!gen.running && clip && <AudioResult clip={clip} mode="design" extra={[{ label: "MODE", value: "DESIGN" }]} />}
      {!gen.running && !clip && (
        <div className="cell px-5 py-8 flex items-center justify-center">
          <p className="lbl-sm opacity-60">NO DESIGNED VOICE YET. PICK A PRESET. PRESS DESIGN.</p>
        </div>
      )}
    </section>
  );
}
