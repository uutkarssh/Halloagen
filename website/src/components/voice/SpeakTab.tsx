"use client";

import { useState } from "react";
import { PlayIcon, Globe, SquareDot } from "@/components/icons";
import AudioResult from "./AudioResult";
import { useGeneration, phaseFor } from "@/lib/useGeneration";
import { tts, ApiError, type GeneratedClip, type GenerateSettings, type EngineHealthView } from "@/lib/voiceApi";
import { LANGUAGES } from "@/lib/languages";

const MAX_CHARS = 1000;

export default function SpeakTab({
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
  const [text, setText] = useState("");
  const [language, setLanguage] = useState("auto");
  const [clip, setClip] = useState<GeneratedClip | null>(null);
  const gen = useGeneration();

  const disabled =
    gen.running ||
    text.trim().length === 0 ||
    text.length > MAX_CHARS ||
    !health ||
    health.state !== "ready";

  const engineSlow = health?.engine && health.engine.device === "cpu";

  async function handleGenerate() {
    try {
      const result = await gen.run(() => tts(text, language, settings));
      setClip(result);
      onClip(result, { mode: "tts", text, language, settings });
    } catch (e) {
      const msg = e instanceof ApiError ? e.message : "Generation failed. Check the status banner and retry.";
      onError(msg);
    }
  }

  return (
    <section className="bgrid" id="speak" role="tabpanel" aria-labelledby="tab-speak">
      {/* TEXT INPUT */}
      <div className="cell px-5 py-5 flex flex-col gap-3">
        <div className="flex items-center justify-between gap-4">
          <label htmlFor="tts-text" className="lbl flex items-center gap-2">
            <PlayIcon className="w-4 h-4" aria-hidden="true" />
            TEXT TO SPEAK.
          </label>
          <CharCount n={text.length} max={MAX_CHARS} />
        </div>
        <textarea
          id="tts-text"
          className="inp w-full min-h-[110px]"
          placeholder="Type or paste any text — up to 1000 characters. The engine auto-detects the language."
          value={text}
          maxLength={MAX_CHARS + 200}
          onChange={(e) => setText(e.target.value)}
          aria-describedby="tts-hint"
        />
        <p id="tts-hint" className="lbl-xs opacity-70">
          30 LANGUAGES SUPPORTED BY VOXCPM2. NO LANGUAGE TAG NEEDED — THE ENGINE SNIFFS THE TEXT.
        </p>
      </div>

      {/* LANGUAGE + ACTION */}
      <div className="bgrid lg:grid-cols-[1fr_220px]">
        <div className="cell px-5 py-5 flex flex-col gap-3">
          <label htmlFor="tts-lang" className="lbl flex items-center gap-2">
            <Globe className="w-4 h-4" aria-hidden="true" />
            LANGUAGE.
          </label>
          <select id="tts-lang" className="inp w-full" value={language} onChange={(e) => setLanguage(e.target.value)}>
            {LANGUAGES.map((l) => (
              <option key={l.code} value={l.code}>
                {l.name}
              </option>
            ))}
          </select>
          <p className="lbl-xs opacity-70">
            A HINT FOR YOUR EARS — THE ENGINE AUTO-DETECTS. THIS CPU BUILD SPEAKS ENGLISH + CHINESE BEST.
          </p>
        </div>
        <div className="cell bg-signal px-5 py-5 flex flex-col justify-center gap-3">
          <button type="button" className="btn btn-solid" onClick={handleGenerate} disabled={disabled}>
            <span>{gen.running ? `GENERATING — ${gen.elapsed.toFixed(0)}S` : "SPEAK IT"}</span>
            <PlayIcon className="w-4 h-4" />
          </button>
          <p className="lbl-xs opacity-80 flex items-center gap-2">
            <SquareDot className="w-3 h-3 flex-none" />
            {gen.running ? phaseFor(gen.elapsed) : engineSlow ? "CPU ENGINE — EXPECT ~3× REAL-TIME." : "PRESS AND WAIT."}
          </p>
        </div>
      </div>

      {/* RESULT */}
      {gen.running && (
        <div className="cell px-5 py-6 skeleton" aria-busy="true">
          <div className="flex flex-col gap-3">
            <span className="lbl-sm block h-3 w-40 skeleton" />
            <span className="lbl-sm block h-3 w-64 skeleton" />
            <span className="lbl-sm block h-3 w-24 skeleton" />
          </div>
        </div>
      )}
      {!gen.running && clip && <AudioResult clip={clip} mode="tts" />}
      {!gen.running && !clip && (
        <div className="cell px-5 py-8 flex items-center justify-center">
          <p className="lbl-sm opacity-60">NOTHING YET. TYPE TEXT. PRESS SPEAK IT.</p>
        </div>
      )}
    </section>
  );
}

export function CharCount({ n, max }: { n: number; max: number }) {
  const over = n > max;
  return (
    <p className={`lbl-xs ${over ? "counter-warn" : "opacity-70"}`} aria-live="polite">
      {n} / {max} {over ? "— TOO LONG" : ""}
    </p>
  );
}
