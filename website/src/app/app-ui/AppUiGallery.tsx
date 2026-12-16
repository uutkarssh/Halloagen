"use client";

import { useState } from "react";
import { StopIcon, ArrowUpRight } from "@/components/icons";
import {
  WpfHome,
  WpfTasks,
  WpfModels,
  WpfPermissions,
  WpfSettings,
  WpfApproval,
  WpfFloating,
} from "@/components/wpf-mockups";

const SCREENS = [
  { n: "01", name: "HOME", note: "BIG CHAT BOX. QUICK ACTIONS. MODE AND MODEL CHIPS. STOP IN REACH." },
  { n: "02", name: "TASKS", note: "LIVE STEPS AS NUMBERED ROWS. STATUS PER STEP. HISTORY BELOW." },
  { n: "03", name: "MODELS", note: "PROVIDER CELLS. ADD PROVIDER. FETCH. TEST. ASSIGN ROLES." },
  { n: "04", name: "PERMISSIONS", note: "MODES. CATEGORY TOGGLES. THE ACTIVITY LOG." },
  { n: "05", name: "SETTINGS", note: "THEME. STARTUP. VOICE. SCREENSHOT SIZE. PRIVACY. DELETE-ALL." },
  { n: "06", name: "APPROVAL DIALOG", note: "RED HEADER. THE ACTION IN PLAIN WORDS. ALLOW OR DENY." },
  { n: "07", name: "FLOATING MINI ASSISTANT", note: "SMALL BOX. MIC AND STOP. DRAG IT ANYWHERE." },
];

export default function AppUiGallery() {
  const [dark, setDark] = useState(false);
  const [stopBig, setStopBig] = useState(false);

  const screen = (n: string) => {
    switch (n) {
      case "01": return <WpfHome dark={dark} />;
      case "02": return <WpfTasks dark={dark} />;
      case "03": return <WpfModels dark={dark} />;
      case "04": return <WpfPermissions dark={dark} />;
      case "05": return <WpfSettings dark={dark} />;
      case "06": return <WpfApproval dark={dark} />;
      default: return <WpfFloating dark={dark} />;
    }
  };

  return (
    <>
      {/* THEME TOGGLE */}
      <section className="bgrid sm:grid-cols-[1fr_auto_auto]">
        <div className="cell px-5 py-4 flex items-center">
          <p className="lbl-sm">THE GIANT RED STOP BUTTON IS ALWAYS VISIBLE WHILE A TASK RUNS. SO IS THE HOTKEY.</p>
        </div>
        <button
          type="button"
          onClick={() => setDark(false)}
          className={`cell px-6 py-4 lbl ${!dark ? "bg-signal" : ""}`}
        >
          LIGHT THEME
        </button>
        <button
          type="button"
          onClick={() => setDark(true)}
          className={`cell bg-ink text-paper px-6 py-4 lbl ${dark ? "!bg-signal !text-ink" : ""}`}
        >
          DARK THEME
        </button>
      </section>

      {/* GALLERY */}
      <section className={`bgrid ${dark ? "bg-ink" : ""}`}>
        {SCREENS.map((s) => (
          <div key={s.n} className={`bgrid lg:grid-cols-[240px_1fr]`}>
            <div className={`cell px-5 py-6 flex flex-col justify-between gap-6 ${dark ? "bg-ink text-paper" : ""}`}>
              <div className="flex items-start justify-between gap-3">
                <span className="dsp dsp-md">{s.n}</span>
                {s.n === "06" && <StopIcon className="w-6 h-6" />}
              </div>
              <div className="flex flex-col gap-2">
                <h2 className="dsp dsp-sm">{s.name}</h2>
                <p className="para">{s.note}</p>
              </div>
            </div>
            <div className={`cell p-4 sm:p-8 flex items-start justify-center ${dark ? "bg-ink" : ""}`}>
              {screen(s.n)}
            </div>
          </div>
        ))}
      </section>

      {/* STOP DEMO + XAML */}
      <section className="bgrid lg:grid-cols-[42fr_58fr]">
        <button
          type="button"
          onClick={() => setStopBig((v) => !v)}
          className={`cell bg-alert px-5 py-8 flex flex-col items-start gap-4 text-ink text-left`}
        >
          <span className="dsp dsp-lg">STOP</span>
          <p className="lbl-sm">
            {stopBig
              ? "TASK KILLED. THAT IS THE WHOLE ANIMATION BUDGET OF THIS SITE."
              : "PUSH IT. NOTHING BREAKS. IT IS A DEMO."}
          </p>
        </button>
        <div className="cell px-5 py-8 flex flex-col justify-center gap-4">
          <h2 className="dsp dsp-md">WPF XAML STYLES.</h2>
          <p className="para max-w-[34rem]">
            THE SAME COLORS AND BORDERS AS A WPF RESOURCE DICTIONARY. COLORS, FONTS, BUTTONS, TWO THEMES.
          </p>
          <a href="/Halloagen-Styles.xaml" download className="btn self-start">
            <span>DOWNLOAD .XAML</span>
            <ArrowUpRight className="w-4 h-4" />
          </a>
        </div>
      </section>
    </>
  );
}
