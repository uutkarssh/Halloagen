"use client";

import { GearIcon, RefreshIcon } from "@/components/icons";
import type { GenerateSettings } from "@/lib/voiceApi";

export const DEFAULT_SETTINGS: GenerateSettings = { guidance: 2.0, steps: 10, seed: null };

/**
 * Engine settings: seed, guidance scale and inference steps (num_step).
 * A native <details> accordion — keyboard friendly, zero JS state.
 */
export default function SettingsPanel({
  settings,
  onChange,
}: {
  settings: GenerateSettings;
  onChange: (s: GenerateSettings) => void;
}) {
  const seedLocked = settings.seed !== null;
  return (
    <details className="acc bgrid" aria-label="Engine settings">
      <summary className="cell flex items-center justify-between gap-3 px-5 py-4 cursor-pointer select-none">
        <span className="lbl-sm flex items-center gap-3">
          <GearIcon className="w-5 h-5" aria-hidden="true" />
          ENGINE SETTINGS.
        </span>
        <span className="lbl-xs opacity-70 hidden sm:inline">
          SEED {settings.seed ?? "RANDOM"} · GUIDANCE {settings.guidance.toFixed(1)} · STEPS {settings.steps}
        </span>
        <span className="acc-plus lbl-sm">[+]</span>
      </summary>

      <div className="bgrid sm:grid-cols-3">
        {/* SEED */}
        <div className="cell px-5 py-5 flex flex-col gap-3">
          <label htmlFor="set-seed" className="lbl">SEED</label>
          <div className="flex gap-2">
            <button
              type="button"
              className="chip"
              aria-pressed={!seedLocked}
              onClick={() => onChange({ ...settings, seed: null })}
            >
              RANDOM
            </button>
            <input
              id="set-seed"
              type="number"
              inputMode="numeric"
              min={0}
              max={2147483647}
              step={1}
              className="winp flex-1 min-w-0"
              placeholder="FIXED"
              aria-describedby="set-seed-hint"
              value={seedLocked ? String(settings.seed) : ""}
              onChange={(e) => {
                const v = e.target.value.trim();
                if (v === "") {
                  onChange({ ...settings, seed: null });
                  return;
                }
                const n = Number(v);
                if (Number.isInteger(n) && n >= 0 && n <= 2147483647) onChange({ ...settings, seed: n });
              }}
            />
          </div>
          <p id="set-seed-hint" className="lbl-xs opacity-70">SAME SEED + SAME TEXT = SAME VOICE.</p>
        </div>

        {/* GUIDANCE */}
        <div className="cell px-5 py-5 flex flex-col gap-3">
          <label htmlFor="set-cfg" className="lbl">GUIDANCE VALUE</label>
          <input
            id="set-cfg"
            type="number"
            inputMode="decimal"
            min={1}
            max={3}
            step={0.1}
            className="winp"
            aria-describedby="set-cfg-hint"
            value={settings.guidance}
            onChange={(e) => {
              const n = Number(e.target.value);
              if (Number.isFinite(n) && n >= 1 && n <= 3) onChange({ ...settings, guidance: Math.round(n * 10) / 10 });
            }}
          />
          <p id="set-cfg-hint" className="lbl-xs opacity-70">
            HOW STRICTLY THE MODEL FOLLOWS THE TEXT. DEFAULT 2.0.
          </p>
        </div>

        {/* STEPS */}
        <div className="cell px-5 py-5 flex flex-col gap-3">
          <label htmlFor="set-steps" className="lbl">INFERENCE STEPS</label>
          <input
            id="set-steps"
            type="number"
            inputMode="numeric"
            min={1}
            max={30}
            step={1}
            className="winp"
            aria-describedby="set-steps-hint"
            value={settings.steps}
            onChange={(e) => {
              const n = Number(e.target.value);
              if (Number.isInteger(n) && n >= 1 && n <= 30) onChange({ ...settings, steps: n });
            }}
          />
          <p id="set-steps-hint" className="lbl-xs opacity-70">
            LOWER IS FASTER ON CPU. DEFAULT 10. HIGHER IS SMOOTHER.
          </p>
        </div>
      </div>

      <div className="cell px-5 py-4 flex items-center justify-between gap-4 flex-wrap">
        <p className="lbl-xs opacity-70 max-w-[24rem]">
          SETTINGS APPLY TO EVERY TAB AND ARE SAVED FOR THIS BROWSER ONLY.
        </p>
        <button type="button" className="btn" onClick={() => onChange(DEFAULT_SETTINGS)}>
          <span>RESTORE DEFAULTS</span>
          <RefreshIcon className="w-4 h-4" />
        </button>
      </div>
    </details>
  );
}
