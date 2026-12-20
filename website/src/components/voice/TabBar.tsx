"use client";

import type { ReactNode } from "react";
import { PlayIcon, MicIcon, WaveIcon, ClockIcon } from "@/components/icons";

export type TabId = "speak" | "design" | "clone" | "history";

const TABS: { id: TabId; label: string; icon: ReactNode }[] = [
  { id: "speak", label: "SPEAK", icon: <PlayIcon className="w-4 h-4" /> },
  { id: "design", label: "DESIGN", icon: <WaveIcon className="w-4 h-4" /> },
  { id: "clone", label: "CLONE", icon: <MicIcon className="w-4 h-4" /> },
  { id: "history", label: "HISTORY", icon: <ClockIcon className="w-4 h-4" /> },
];

export default function TabBar({
  active,
  onChange,
  historyCount,
}: {
  active: TabId;
  onChange: (id: TabId) => void;
  historyCount: number;
}) {
  return (
    <nav className="bgrid grid-cols-4" role="tablist" aria-label="Voice tool sections">
      {TABS.map((t) => {
        const isActive = active === t.id;
        return (
          <button
            key={t.id}
            type="button"
            role="tab"
            id={`tab-${t.id}`}
            aria-selected={isActive}
            aria-controls={`panel-${t.id}`}
            tabIndex={isActive ? 0 : -1}
            onClick={() => onChange(t.id)}
            className={`cell flex items-center justify-center gap-2 px-2 py-4 lbl-sm text-center ${
              isActive ? "bg-signal" : "hover:bg-signal/40"
            }`}
          >
            {t.icon}
            <span>{t.label}</span>
            {t.id === "history" && historyCount > 0 && (
              <span className="lbl-xs opacity-70">{historyCount}</span>
            )}
          </button>
        );
      })}
    </nav>
  );
}
