"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import TabBar, { type TabId } from "./TabBar";
import EngineBanner from "./EngineBanner";
import SettingsPanel, { DEFAULT_SETTINGS } from "./SettingsPanel";
import SpeakTab from "./SpeakTab";
import DesignTab from "./DesignTab";
import CloneTab from "./CloneTab";
import HistoryTab from "./HistoryTab";
import Toasts, { type Toast } from "./Toasts";
import { fetchHealth, type EngineHealthView, type GenerateSettings, type GeneratedClip } from "@/lib/voiceApi";
import { loadHistory, pushHistory, removeHistoryEntry, clearHistory, newId, type HistoryEntry } from "@/lib/historyStore";

const SETTINGS_KEY = "halloagen.settings.v1";

function readStoredSettings(): GenerateSettings {
  if (typeof window === "undefined") return DEFAULT_SETTINGS;
  try {
    const raw = localStorage.getItem(SETTINGS_KEY);
    if (!raw) return DEFAULT_SETTINGS;
    const s = JSON.parse(raw) as { guidance?: number; steps?: number; seed?: number | null };
    const steps = s.steps;
    return {
      guidance: typeof s.guidance === "number" && s.guidance >= 1 && s.guidance <= 3 ? s.guidance : 2.0,
      steps: typeof steps === "number" && Number.isInteger(steps) && steps >= 1 && steps <= 30 ? steps : 10,
      seed: typeof s.seed === "number" && Number.isInteger(s.seed) ? s.seed : null,
    };
  } catch {
    return DEFAULT_SETTINGS;
  }
}

export default function VoiceStudio() {
  const [tab, setTab] = useState<TabId>("speak");
  const [health, setHealth] = useState<EngineHealthView | null>(null);
  const [retrying, setRetrying] = useState(false);
  const [settings, setSettings] = useState<GenerateSettings>(DEFAULT_SETTINGS);
  const [history, setHistory] = useState<HistoryEntry[]>([]);
  const [toasts, setToasts] = useState<Toast[]>([]);
  const toastId = useRef(1);

  /* ---------- health polling ---------- */

  const refreshHealth = useCallback(async () => {
    setRetrying(true);
    try {
      const h = await fetchHealth();
      setHealth(h);
    } catch {
      setHealth((prev) =>
        prev
          ? { ...prev, ok: false, state: "unreachable", detail: "The health endpoint did not answer." }
          : {
              ok: false,
              state: "unreachable",
              detail: "The health endpoint did not answer.",
              engine: null,
              checkedAt: Date.now(),
            },
      );
    } finally {
      setTimeout(() => setRetrying(false), 400);
    }
  }, []);

  useEffect(() => {
    let alive = true;
    void (async () => {
      const stored = readStoredSettings();
      const historyList = await loadHistory();
      if (!alive) return;
      setSettings(stored);
      setHistory(historyList);
      await refreshHealth();
    })();
    return () => {
      alive = false;
    };
  }, [refreshHealth]);

  // Re-check every 20 s while the banner is visible; every 60 s when healthy.
  useEffect(() => {
    const gap = health === null || health.ok ? 60_000 : 20_000;
    const t = window.setInterval(() => void refreshHealth(), gap);
    return () => window.clearInterval(t);
  }, [health, refreshHealth]);

  /* ---------- settings persistence ---------- */

  const updateSettings = useCallback((s: GenerateSettings) => {
    setSettings(s);
    try {
      localStorage.setItem(SETTINGS_KEY, JSON.stringify(s));
    } catch {
      /* private mode — settings stay for this session */
    }
  }, []);

  /* ---------- toasts ---------- */

  const pushToast = useCallback((message: string, tone: Toast["tone"] = "error") => {
    const id = toastId.current++;
    setToasts((ts) => [...ts, { id, message, tone }]);
    window.setTimeout(() => setToasts((ts) => ts.filter((t) => t.id !== id)), 7000);
  }, []);

  const dismissToast = useCallback((id: number) => {
    setToasts((ts) => ts.filter((t) => t.id !== id));
  }, []);

  /* ---------- history ---------- */

  const addClip = useCallback(
    async (clip: GeneratedClip, meta: Record<string, unknown>) => {
      const entry: HistoryEntry = {
        id: newId(),
        createdAt: Date.now(),
        mode: (meta.mode as HistoryEntry["mode"]) || "tts",
        text: (meta.text as string) || "",
        description: meta.description as string | undefined,
        styleText: meta.styleText as string | undefined,
        transcript: meta.transcript as string | undefined,
        language: meta.language as string | undefined,
        settings: {
          guidance: settings.guidance,
          steps: settings.steps,
          seed: clip.seed,
        },
        durationSec: clip.durationSec,
        genSeconds: clip.genSeconds,
        fileName: `halloagen-${meta.mode || "tts"}-${new Date().toISOString().slice(0, 19).replace(/[:T-]/g, "")}.wav`,
        audioUrl: URL.createObjectURL(clip.blob),
      };
      try {
        const list = await pushHistory(entry, clip.blob);
        setHistory(list);
      } catch {
        pushToast("Could not save this clip to browser history.", "info");
      }
    },
    [settings, pushToast],
  );

  const removeFromHistory = useCallback(async (id: string) => {
    setHistory(await removeHistoryEntry(id));
  }, []);

  const clearAllHistory = useCallback(async () => {
    setHistory(await clearHistory());
    pushToast("History cleared.", "info");
  }, [pushToast]);

  /* ---------- tabs + deep links (#speak #design #clone #history) ---------- */

  const changeTab = useCallback((id: TabId) => {
    setTab(id);
    if (typeof window !== "undefined") {
      window.history.replaceState(null, "", `#${id}`);
    }
  }, []);

  useEffect(() => {
    const apply = () => {
      const h = window.location.hash.replace("#", "");
      if (h === "speak" || h === "design" || h === "clone" || h === "history") setTab(h);
    };
    apply();
    window.addEventListener("hashchange", apply);
    return () => window.removeEventListener("hashchange", apply);
  }, []);

  /* ---------- render ---------- */

  const engineReady = health?.state === "ready";

  return (
    <section className="bgrid" aria-label="Halloagen voice studio">
      {health && !engineReady && (
        <EngineBanner health={health} onRetry={() => void refreshHealth()} retrying={retrying} />
      )}

      <TabBar active={tab} onChange={changeTab} historyCount={history.length} />

      <div className="cell px-4 py-3 flex items-center justify-between gap-4 flex-wrap">
        <p className="lbl-xs opacity-70">
          {health?.engine
            ? `ENGINE: ${health.engine.modelLabel.toUpperCase()} · ${health.engine.device.toUpperCase()}`
            : "ENGINE STATUS PENDING"}
        </p>
        <p className="lbl-xs opacity-70">
          SETTINGS: SEED {settings.seed ?? "RANDOM"} · GUIDANCE {settings.guidance.toFixed(1)} · STEPS {settings.steps}
        </p>
      </div>

      {tab === "speak" && (
        <SpeakTab health={health} settings={settings} onClip={addClip} onError={(m) => pushToast(m)} />
      )}
      {tab === "design" && (
        <DesignTab health={health} settings={settings} onClip={addClip} onError={(m) => pushToast(m)} />
      )}
      {tab === "clone" && (
        <CloneTab health={health} settings={settings} onClip={addClip} onError={(m) => pushToast(m)} />
      )}
      {tab === "history" && (
        <HistoryTab entries={history} onRemove={removeFromHistory} onClear={clearAllHistory} />
      )}

      <SettingsPanel settings={settings} onChange={updateSettings} />

      <div className="cell px-5 py-4 flex items-center justify-between gap-4 flex-wrap">
        <p className="lbl-xs opacity-70">
          AUDIO IS GENERATED ON THE OWNER&apos;S VOICESTUDIO ENGINE AND SENT BACK AS WAV. TEXT LEAVES THIS PAGE ONLY FOR
          GENERATION.
        </p>
        <p className="lbl-xs opacity-70">RATE LIMIT: 10 GENERATIONS / MINUTE / IP.</p>
      </div>

      <Toasts toasts={toasts} dismiss={dismissToast} />
    </section>
  );
}
