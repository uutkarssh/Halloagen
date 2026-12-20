"use client";

/**
 * Browser-side audio helpers for the clone tab.
 *
 * The engine works best with 16 kHz mono WAV reference clips, so — exactly
 * like the engine's own studio client — every upload/recording is decoded
 * with the Web Audio API and re-encoded as 16 kHz mono PCM16 WAV before it
 * leaves the browser. No server-side transcoding dependency needed.
 */

export const REFERENCE_SAMPLE_RATE = 16000;

let audioCtx: AudioContext | null = null;
function ctx(): AudioContext {
  if (!audioCtx) audioCtx = new (window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext)();
  return audioCtx;
}

export async function decodeAudio(blob: Blob): Promise<AudioBuffer> {
  const raw = await blob.arrayBuffer();
  return await ctx().decodeAudioData(raw);
}

/** Encode mono Float32 samples as a 16-bit PCM WAV blob. */
export function encodeWavMono(samples: Float32Array, sampleRate: number): Blob {
  const bytesPerSample = 2;
  const dataSize = samples.length * bytesPerSample;
  const buffer = new ArrayBuffer(44 + dataSize);
  const view = new DataView(buffer);
  const writeStr = (off: number, s: string) => {
    for (let i = 0; i < s.length; i++) view.setUint8(off + i, s.charCodeAt(i));
  };
  writeStr(0, "RIFF");
  view.setUint32(4, 36 + dataSize, true);
  writeStr(8, "WAVE");
  writeStr(12, "fmt ");
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true); // PCM
  view.setUint16(22, 1, true); // mono
  view.setUint32(24, sampleRate, true);
  view.setUint32(28, sampleRate * bytesPerSample, true);
  view.setUint16(32, bytesPerSample, true);
  view.setUint16(34, 16, true);
  writeStr(36, "data");
  view.setUint32(40, dataSize, true);
  let off = 44;
  for (let i = 0; i < samples.length; i++, off += 2) {
    const s = Math.max(-1, Math.min(1, samples[i]));
    view.setInt16(off, s < 0 ? s * 0x8000 : s * 0x7fff, true);
  }
  return new Blob([buffer], { type: "audio/wav" });
}

/** Downmix any AudioBuffer to mono Float32 at the target rate (nearest). */
function downmix(buffer: AudioBuffer, targetRate: number): Float32Array {
  const chs = buffer.numberOfChannels;
  const ratio = buffer.sampleRate / targetRate;
  const outLen = Math.floor(buffer.length / ratio);
  const out = new Float32Array(outLen);
  const chans: Float32Array[] = [];
  for (let c = 0; c < chs; c++) chans.push(buffer.getChannelData(c));
  for (let i = 0; i < outLen; i++) {
    const src = Math.min(buffer.length - 1, Math.floor(i * ratio));
    let sum = 0;
    for (let c = 0; c < chs; c++) sum += chans[c][src];
    out[i] = sum / chs;
  }
  return out;
}

export type PreparedReference = {
  blob: Blob;
  durationSec: number;
};

/** Convert an uploaded/recorded clip to 16 kHz mono WAV. */
export async function prepareReference(source: Blob): Promise<PreparedReference> {
  const buffer = await decodeAudio(source);
  const mono = downmix(buffer, REFERENCE_SAMPLE_RATE);
  return {
    blob: encodeWavMono(mono, REFERENCE_SAMPLE_RATE),
    durationSec: buffer.duration,
  };
}

/* ------------------------------------------------------------------ */
/* Microphone recording                                                */
/* ------------------------------------------------------------------ */

export const MAX_REFERENCE_SECONDS = 30;
export const MAX_REFERENCE_BYTES = 10 * 1024 * 1024;

export type RecorderHandle = {
  stop: () => Promise<Blob>;
  cancel: () => void;
};

export function pickRecorderMime(): string | undefined {
  if (typeof MediaRecorder === "undefined") return undefined;
  for (const mime of ["audio/webm;codecs=opus", "audio/webm", "audio/mp4", "audio/ogg;codecs=opus"]) {
    if (MediaRecorder.isTypeSupported(mime)) return mime;
  }
  return undefined;
}

export function micAvailable(): boolean {
  return typeof navigator !== "undefined" && !!navigator.mediaDevices?.getUserMedia && typeof MediaRecorder !== "undefined";
}

/** Start recording; auto-stops at MAX_REFERENCE_SECONDS. onTick fires ~4x/s. */
export async function startRecording(
  onTick: (elapsed: number) => void,
  onAutoStop: () => void,
): Promise<RecorderHandle> {
  const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
  const mime = pickRecorderMime();
  const rec = new MediaRecorder(stream, mime ? { mimeType: mime } : undefined);
  const chunks: Blob[] = [];
  rec.ondataavailable = (e) => {
    if (e.data.size > 0) chunks.push(e.data);
  };
  const started = Date.now();
  const tick = window.setInterval(() => {
    const elapsed = (Date.now() - started) / 1000;
    onTick(Math.min(elapsed, MAX_REFERENCE_SECONDS));
    if (elapsed >= MAX_REFERENCE_SECONDS) {
      window.clearInterval(tick);
      if (rec.state === "recording") rec.stop();
      onAutoStop();
    }
  }, 250);
  const cleanup = () => {
    window.clearInterval(tick);
    stream.getTracks().forEach((t) => t.stop());
  };
  const done = new Promise<Blob>((resolve) => {
    rec.onstop = () => {
      cleanup();
      resolve(new Blob(chunks, { type: rec.mimeType || "audio/webm" }));
    };
  });
  rec.start(250);
  return {
    stop: async () => {
      if (rec.state === "recording") rec.stop();
      return done;
    },
    cancel: () => {
      if (rec.state !== "inactive") rec.stop();
      cleanup();
    },
  };
}
