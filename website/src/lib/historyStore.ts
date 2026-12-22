"use client";

/**
 * History: the last 10 generations, kept only in THIS browser.
 * Text + settings go to localStorage; the audio blobs go to IndexedDB
 * (plain object URLs die on refresh, IndexedDB blobs survive).
 * No keys, no server round-trips, nothing uploaded.
 */

const LS_KEY = "halloagen.history.v1";
const DB_NAME = "halloagen-voice";
const STORE = "clips";
const MAX_ITEMS = 10;

export type HistoryMode = "tts" | "design" | "clone-controllable" | "clone-ultimate";

export type HistoryEntry = {
  id: string;
  createdAt: number;
  mode: HistoryMode;
  text: string;
  description?: string;
  styleText?: string;
  transcript?: string;
  language?: string;
  settings: { guidance: number; steps: number; seed: number | null };
  durationSec: number;
  genSeconds: number;
  fileName: string;
  /** Runtime object URL — regenerated on load, never persisted. */
  audioUrl?: string;
};

/* ---------------- IndexedDB (audio blobs) ---------------- */

function openDb(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const req = indexedDB.open(DB_NAME, 1);
    req.onupgradeneeded = () => {
      if (!req.result.objectStoreNames.contains(STORE)) req.result.createObjectStore(STORE, { keyPath: "id" });
    };
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error ?? new Error("IndexedDB failed"));
  });
}

async function idbPut(id: string, blob: Blob): Promise<void> {
  const db = await openDb();
  await new Promise<void>((resolve, reject) => {
    const tx = db.transaction(STORE, "readwrite");
    tx.objectStore(STORE).put({ id, blob });
    tx.oncomplete = () => resolve();
    tx.onerror = () => reject(tx.error ?? new Error("IndexedDB write failed"));
  });
  db.close();
}

async function idbGet(id: string): Promise<Blob | null> {
  const db = await openDb();
  const blob = await new Promise<Blob | null>((resolve, reject) => {
    const tx = db.transaction(STORE, "readonly");
    const r = tx.objectStore(STORE).get(id);
    r.onsuccess = () => resolve(r.result?.blob ?? null);
    r.onerror = () => reject(r.error ?? new Error("IndexedDB read failed"));
  });
  db.close();
  return blob;
}

async function idbDelete(ids: string[]): Promise<void> {
  if (!ids.length) return;
  const db = await openDb();
  await new Promise<void>((resolve) => {
    const tx = db.transaction(STORE, "readwrite");
    const store = tx.objectStore(STORE);
    ids.forEach((id) => store.delete(id));
    tx.oncomplete = () => resolve();
    tx.onerror = () => resolve();
  });
  db.close();
}

/* ---------------- Public API ---------------- */

let mem: HistoryEntry[] | null = null;

export function newId(): string {
  return `h_${Date.now().toString(36)}_${Math.random().toString(36).slice(2, 8)}`;
}

/** localStorage shape — the object URL never persists, the blob lives in IndexedDB. */
function toPersisted(list: HistoryEntry[]): Record<string, unknown>[] {
  return list.map((e) => ({
    id: e.id,
    createdAt: e.createdAt,
    mode: e.mode,
    text: e.text,
    description: e.description,
    styleText: e.styleText,
    transcript: e.transcript,
    language: e.language,
    settings: e.settings,
    durationSec: e.durationSec,
    genSeconds: e.genSeconds,
    fileName: e.fileName,
  }));
}

export async function loadHistory(): Promise<HistoryEntry[]> {
  let entries: HistoryEntry[] = [];
  try {
    entries = JSON.parse(localStorage.getItem(LS_KEY) || "[]") as HistoryEntry[];
    if (!Array.isArray(entries)) entries = [];
  } catch {
    entries = [];
  }
  // Migrate entries saved by the earlier engine-era build ({cfg, timesteps}).
  entries = entries.map((e) => {
    const s = e.settings as
      | { cfg?: number; timesteps?: number; guidance?: number; steps?: number; seed?: number | null }
      | undefined;
    if (s && (s.cfg !== undefined || s.timesteps !== undefined)) {
      e.settings = {
        guidance: typeof s.guidance === "number" ? s.guidance : typeof s.cfg === "number" ? s.cfg : 2,
        steps: typeof s.steps === "number" ? s.steps : typeof s.timesteps === "number" ? s.timesteps : 10,
        seed: typeof s.seed === "number" ? s.seed : null,
      };
    }
    return e;
  });
  // Hydrate audio blobs -> object URLs.
  const hydrated: HistoryEntry[] = [];
  for (const e of entries.slice(0, MAX_ITEMS)) {
    try {
      const blob = await idbGet(e.id);
      if (blob) e.audioUrl = URL.createObjectURL(blob);
    } catch {
      /* blob gone — entry still shows text/settings */
    }
    hydrated.push(e);
  }
  mem = hydrated;
  return hydrated;
}

export function historySnapshot(): HistoryEntry[] {
  return mem ?? [];
}

/** Add an entry (blob saved to IndexedDB) and trim to MAX_ITEMS. */
export async function pushHistory(entry: HistoryEntry, blob: Blob): Promise<HistoryEntry[]> {
  const list = historySnapshot();
  await idbPut(entry.id, blob);
  list.unshift(entry);
  const trimmed = list.slice(0, MAX_ITEMS);
  const evicted = list.slice(MAX_ITEMS);
  for (const e of evicted) {
    if (e.audioUrl) URL.revokeObjectURL(e.audioUrl);
  }
  await idbDelete(evicted.map((e) => e.id));
  localStorage.setItem(LS_KEY, JSON.stringify(toPersisted(trimmed)));
  mem = trimmed;
  return trimmed;
}

export async function removeHistoryEntry(id: string): Promise<HistoryEntry[]> {
  const list = historySnapshot().filter((e) => e.id !== id);
  const removed = historySnapshot().find((e) => e.id === id);
  if (removed?.audioUrl) URL.revokeObjectURL(removed.audioUrl);
  await idbDelete([id]);
  localStorage.setItem(LS_KEY, JSON.stringify(toPersisted(list)));
  mem = list;
  return list;
}

export async function clearHistory(): Promise<HistoryEntry[]> {
  const list = historySnapshot();
  list.forEach((e) => e.audioUrl && URL.revokeObjectURL(e.audioUrl));
  await idbDelete(list.map((e) => e.id));
  localStorage.removeItem(LS_KEY);
  mem = [];
  return [];
}

/** Best-effort eviction on version bumps; unused for now. */
export async function purgeHistory(): Promise<void> {
  await clearHistory();
}
