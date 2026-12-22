"use client";

import { useEffect, useRef, useState } from "react";
import { MicIcon, UploadIcon, StopIcon, PlayIcon, BookIcon, CheckIcon, AlertIcon, WaveIcon } from "@/components/icons";
import AudioResult from "./AudioResult";
import { useGeneration, phaseFor } from "@/lib/useGeneration";
import {
  clone,
  ApiError,
  type GeneratedClip,
  type GenerateSettings,
  type EngineHealthView,
} from "@/lib/voiceApi";
import {
  prepareReference,
  startRecording,
  micAvailable,
  MAX_REFERENCE_SECONDS,
  MAX_REFERENCE_BYTES,
} from "@/lib/audio";

type Reference = {
  blob: Blob;
  durationSec: number;
  fileName: string;
  previewUrl: string;
};

type CloneMode = "controllable" | "ultimate";

const MAX_TEXT = 1000;
const MAX_TRANSCRIPT = 800;
const MAX_STYLE = 200;

export default function CloneTab({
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
  const [ref, setRef] = useState<Reference | null>(null);
  const [mode, setMode] = useState<CloneMode>("controllable");
  const [targetText, setTargetText] = useState("");
  const [styleText, setStyleText] = useState("");
  const [transcript, setTranscript] = useState("");
  const [consent, setConsent] = useState(false);
  const [clip, setClip] = useState<GeneratedClip | null>(null);
  const [inlineError, setInlineError] = useState<string | null>(null);
  const [transcriptRequired, setTranscriptRequired] = useState(false);
  const [recording, setRecording] = useState(false);
  const [recSeconds, setRecSeconds] = useState(0);
  const [working, setWorking] = useState(false);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const recorderRef = useRef<{ stop: () => Promise<Blob>; cancel: () => void } | null>(null);
  const gen = useGeneration();

  useEffect(() => {
    return () => {
      recorderRef.current?.cancel();
    };
  }, []);

  async function acceptSource(source: Blob, fileName: string) {
    setInlineError(null);
    setTranscriptRequired(false);
    if (source.size > MAX_REFERENCE_BYTES) {
      setInlineError("REFERENCE CLIP IS LARGER THAN 10 MB. TRIM IT AND TRY AGAIN.");
      return;
    }
    setWorking(true);
    try {
      const prepared = await prepareReference(source);
      if (prepared.durationSec > MAX_REFERENCE_SECONDS + 0.5) {
        setInlineError(`CLIP IS ${prepared.durationSec.toFixed(1)}S LONG. KEEP IT UNDER ${MAX_REFERENCE_SECONDS}S.`);
        return;
      }
      if (prepared.durationSec < 0.5) {
        setInlineError("CLIP IS TOO SHORT — HALF A SECOND MINIMUM.");
        return;
      }
      setRef({
        blob: prepared.blob,
        durationSec: prepared.durationSec,
        fileName: fileName.replace(/\.[^.]+$/, "") + ".wav",
        previewUrl: URL.createObjectURL(prepared.blob),
      });
    } catch {
      setInlineError("COULD NOT DECODE THAT FILE. USE WAV, MP3 OR M4A.");
    } finally {
      setWorking(false);
    }
  }

  async function handleFile(file: File | undefined) {
    if (!file) return;
    await acceptSource(file, file.name);
    if (fileInputRef.current) fileInputRef.current.value = "";
  }

  async function toggleRecording() {
    if (recording) {
      const blob = await recorderRef.current?.stop();
      recorderRef.current = null;
      setRecording(false);
      if (blob && blob.size > 1000) await acceptSource(blob, "mic-recording.webm");
      else if (blob) setInlineError("RECORDING TOO SHORT. TRY AGAIN.");
      return;
    }
    if (!micAvailable()) {
      setInlineError("MICROPHONE NOT AVAILABLE IN THIS BROWSER.");
      return;
    }
    setInlineError(null);
    try {
      recorderRef.current = await startRecording(
        (s) => setRecSeconds(s),
        () => setRecording(false),
      );
      setRecording(true);
      setRecSeconds(0);
    } catch {
      setInlineError("MICROPHONE PERMISSION DENIED.");
    }
  }

  const disabled =
    gen.running ||
    !ref ||
    !consent ||
    targetText.trim().length === 0 ||
    targetText.length > MAX_TEXT ||
    (mode === "ultimate" && transcript.trim().length === 0) ||
    !health ||
    health.state !== "ready";

  async function handleGenerate() {
    if (!ref) return;
    setInlineError(null);
    setTranscriptRequired(false);
    try {
      const result = await gen.run(() =>
        clone({
          audio: ref.blob,
          fileName: ref.fileName,
          durationSec: ref.durationSec,
          mode,
          text: targetText,
          transcript: mode === "ultimate" ? transcript : undefined,
          styleText: mode === "controllable" ? styleText : undefined,
          settings,
        }),
      );
      setClip(result);
      onClip(result, {
        mode: `clone-${mode}`,
        text: targetText,
        transcript: mode === "ultimate" ? transcript : undefined,
        styleText: mode === "controllable" ? styleText : undefined,
        settings,
      });
    } catch (e) {
      if (e instanceof ApiError && e.code === "transcript_required") {
        setTranscriptRequired(true);
        setInlineError(e.message);
      } else {
        const msg = e instanceof ApiError ? e.message : "Cloning failed. Check the status banner and retry.";
        onError(msg);
      }
    }
  }

  return (
    <section className="bgrid" id="clone" role="tabpanel" aria-labelledby="tab-clone">
      {/* STEP 1 — REFERENCE */}
      <div className="cell px-5 py-5 flex flex-col gap-4">
        <p className="lbl flex items-center gap-2">
          <MicIcon className="w-4 h-4" aria-hidden="true" />
          1 · THE REFERENCE VOICE.
        </p>
        <div className="flex flex-wrap gap-2">
          <label className="btn cursor-pointer">
            <UploadIcon className="w-4 h-4" aria-hidden="true" />
            <span>{working ? "PREPARING…" : "UPLOAD CLIP"}</span>
            <input
              ref={fileInputRef}
              type="file"
              accept=".wav,.mp3,.m4a,audio/wav,audio/mpeg,audio/mp4"
              className="sr-only"
              onChange={(e) => handleFile(e.target.files?.[0])}
            />
          </label>
          <button type="button" className="btn" onClick={toggleRecording} disabled={working}>
            {recording ? <StopIcon className="w-4 h-4" aria-hidden="true" /> : <MicIcon className="w-4 h-4" aria-hidden="true" />}
            <span>{recording ? `STOP — ${recSeconds.toFixed(0)}S` : "RECORD"}</span>
          </button>
        </div>
        {recording && (
          <div className="flex items-center gap-3" aria-live="polite">
            <span className="w-3 h-3 bg-alert border-2 border-ink flex-none animate-pulse" aria-hidden="true" />
            <p className="lbl-sm">
              RECORDING — {recSeconds.toFixed(0)} / {MAX_REFERENCE_SECONDS}S. AUTO-STOPS AT {MAX_REFERENCE_SECONDS}S.
            </p>
          </div>
        )}
        {ref && (
          <div className="bgrid sm:grid-cols-[1fr_150px]">
            <div className="cell px-4 py-3 flex flex-col gap-2">
              <p className="lbl-sm">{ref.fileName.toUpperCase()}</p>
              <p className="lbl-xs opacity-70">
                {ref.durationSec.toFixed(1)}S · {(ref.blob.size / 1024).toFixed(0)} KB · CONVERTED TO 16 KHZ MONO WAV
              </p>
            </div>
            <div className="cell px-4 py-3 flex items-center justify-center">
              <audio controls preload="metadata" src={ref.previewUrl} aria-label="Reference clip preview" className="w-full" />
            </div>
          </div>
        )}
        {inlineError && (
          <p className="lbl-sm counter-warn flex items-start gap-2" role="alert">
            <AlertIcon className="w-4 h-4 flex-none mt-0.5" aria-hidden="true" />
            {inlineError}
          </p>
        )}
        <p className="lbl-xs opacity-70">
          WAV / MP3 / M4A · UP TO 30 SECONDS (UP TO 20 WITH A TRANSCRIPT) · UP TO 10 MB. A CLEAN, SINGLE-SPEAKER CLIP
          OF 3–10 SECONDS CLONES BEST.
        </p>
      </div>

      {/* STEP 2 — MODE */}
      <div className="bgrid sm:grid-cols-2">
        <ModeCell
          active={mode === "controllable"}
          title="MODE A · CONTROLLABLE"
          desc="REFERENCE ONLY + OPTIONAL STYLE HINT."
          onClick={() => setMode("controllable")}
        />
        <ModeCell
          active={mode === "ultimate"}
          title="MODE B · ULTIMATE"
          desc="REFERENCE + ITS EXACT TRANSCRIPT. TRUEST LIKENESS."
          onClick={() => setMode("ultimate")}
        />
      </div>

      {/* MODE-SPECIFIC INPUTS */}
      <div className="bgrid sm:grid-cols-2">
        <div className="cell px-5 py-5 flex flex-col gap-3">
          <label htmlFor="clone-text" className="lbl flex items-center gap-2">
            <PlayIcon className="w-4 h-4" aria-hidden="true" />
            2 · THE NEW TEXT TO SPEAK.
          </label>
          <textarea
            id="clone-text"
            className="inp w-full min-h-[90px]"
            placeholder="What the cloned voice should say now."
            maxLength={MAX_TEXT + 200}
            value={targetText}
            onChange={(e) => setTargetText(e.target.value)}
          />
          <p className="lbl-xs opacity-70">
            {targetText.length} / {MAX_TEXT}
          </p>
        </div>
        <div className="cell px-5 py-5 flex flex-col gap-3">
          {mode === "ultimate" ? (
            <>
              <label htmlFor="clone-transcript" className="lbl flex items-center gap-2">
                <BookIcon className="w-4 h-4" aria-hidden="true" />
                3 · EXACT TRANSCRIPT OF THE CLIP.
              </label>
              <textarea
                id="clone-transcript"
                className="inp w-full min-h-[90px]"
                placeholder="Type exactly the words spoken in the reference clip — punctuation too."
                maxLength={MAX_TRANSCRIPT + 100}
                value={transcript}
                onChange={(e) => setTranscript(e.target.value)}
                aria-describedby="clone-transcript-hint"
              />
              <p id="clone-transcript-hint" className="lbl-xs opacity-70">
                REQUIRED IN ULTIMATE MODE. EVERY WORD MATTERS — THE MODEL CONTINUES FROM THE CLIP.
              </p>
            </>
          ) : (
            <>
              <label htmlFor="clone-style" className="lbl flex items-center gap-2">
                <WaveIcon className="w-4 h-4" aria-hidden="true" />
                3 · OPTIONAL STYLE HINT.
              </label>
              <textarea
                id="clone-style"
                className="inp w-full min-h-[90px]"
                placeholder="e.g. female, whisper, high pitch"
                maxLength={MAX_STYLE + 50}
                value={styleText}
                onChange={(e) => setStyleText(e.target.value)}
                aria-describedby="clone-style-hint"
              />
              <p id="clone-style-hint" className="lbl-xs opacity-70">
                SENT AS OMNIVOICE ATTRIBUTES ALONGSIDE THE CLIP — E.G. “FEMALE, WHISPER”. LEAVE EMPTY FOR A NEUTRAL
                CLONE.
              </p>
            </>
          )}
        </div>
      </div>

      {/* CONSENT */}
      <div className="cell bg-alert px-5 py-5 flex flex-col gap-3">
        <label className="flex items-start gap-3 cursor-pointer">
          <input
            type="checkbox"
            checked={consent}
            onChange={(e) => setConsent(e.target.checked)}
            className="w-5 h-5 flex-none mt-0.5"
          />
          <span className="lbl-sm">I OWN THIS VOICE OR HAVE PERMISSION TO USE IT.</span>
        </label>
        <p className="lbl-xs">
          NO GENERATION RUNS WITHOUT THIS CHECK. IMPERSONATION, FRAUD AND DISINFORMATION ARE FORBIDDEN.
        </p>
      </div>

      {transcriptRequired && (
        <div className="cell bg-signal px-5 py-4 flex items-center justify-between gap-4 flex-wrap">
          <p className="lbl-sm max-w-[26rem]">
            THIS ENGINE BUILD NEEDS THE TRANSCRIPT. SWITCH TO ULTIMATE MODE AND TYPE WHAT THE CLIP SAYS.
          </p>
          <button type="button" className="btn btn-solid" onClick={() => setMode("ultimate")}>
            <span>SWITCH TO ULTIMATE</span>
            <BookIcon className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* ACTION */}
      <div className="cell bg-signal px-5 py-5 flex flex-col gap-3">
        <button type="button" className="btn btn-solid" onClick={handleGenerate} disabled={disabled}>
          <span>{gen.running ? `CLONING — ${gen.elapsed.toFixed(0)}S` : "CLONE THE VOICE"}</span>
          <MicIcon className="w-4 h-4" />
        </button>
        <p className="lbl-xs opacity-80 flex items-center gap-2">
          {consent ? (
            <>
              <CheckIcon className="w-3 h-3 flex-none" aria-hidden="true" />
              {gen.running ? phaseFor(gen.elapsed) : "CONSENT GIVEN. READY WHEN YOU ARE."}
            </>
          ) : (
            "TICK THE CONSENT BOX TO ENABLE CLONING."
          )}
        </p>
      </div>

      {gen.running && (
        <div className="cell px-5 py-6 skeleton" aria-busy="true">
          <div className="flex flex-col gap-3">
            <span className="lbl-sm block h-3 w-40 skeleton" />
            <span className="lbl-sm block h-3 w-56 skeleton" />
          </div>
        </div>
      )}
      {!gen.running && clip && (
        <AudioResult
          clip={clip}
          mode={`clone-${mode}`}
          extra={[{ label: "MODE", value: mode === "ultimate" ? "ULTIMATE" : "CONTROL" }]}
        />
      )}
      {!gen.running && !clip && (
        <div className="cell px-5 py-8 flex items-center justify-center">
          <p className="lbl-sm opacity-60">NO CLONED VOICE YET. UPLOAD OR RECORD A CLIP. TICK CONSENT.</p>
        </div>
      )}
    </section>
  );
}

function ModeCell({
  active,
  title,
  desc,
  onClick,
}: {
  active: boolean;
  title: string;
  desc: string;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={active}
      onClick={onClick}
      className={`cell px-5 py-4 flex flex-col gap-2 text-left ${active ? "bg-signal" : "hover:bg-signal/40"}`}
    >
      <span className="lbl">{title}</span>
      <span className="lbl-xs opacity-80">{desc}</span>
    </button>
  );
}
