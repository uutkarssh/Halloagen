import type { Metadata } from "next";
import { Asterisk } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "Changelog + Roadmap",
  description: "Halloagen v0.1.2 brand icon, the v0.1.1 startup fix, and the v0.1.0 first public release. What shipped and what comes next.",
};

const FIXES_012 = [
  "THE REAL BRAND MARK IS NOW THE APP ICON",
  "YELLOW SQUARE, BLACK ASTERISK — EVERY WINDOWS SIZE, 16 TO 256 PX",
  "EXE, TASKBAR, INSTALLER AND SHORTCUTS ALL MATCH THE BRAND",
];

const FIXES_011 = [
  "RE-LAUNCHING THE APP NOW BRINGS ITS WINDOW TO THE FRONT",
  "STARTUP CAN NO LONGER LEAVE AN INVISIBLE BACKGROUND INSTANCE",
  "45-SECOND STARTUP WATCHDOG INSTEAD OF A SILENT GHOST",
  "THE FLOATING-ASSISTANT TOGGLE NOW ACTUALLY WORKS",
  "THE ‘ALREADY RUNNING’ DIALOG SAYS HOW TO RECOVER",
];

const SHIPPED = [
  "CHAT THAT PLANS AND ACTS, WITH LIVE STEPS",
  "26 COMPUTER-USE TOOLS: SCREEN, UIA, INPUT, FILES, APPS, BROWSER, CLIPBOARD",
  "THREE MODES: OBSERVE, ASSISTED, AUTONOMOUS",
  "NINE PROVIDERS: Z.AI, OPENAI, ANTHROPIC, GEMINI, DEEPSEEK, OPENROUTER, OLLAMA, LM STUDIO, CUSTOM",
  "PLANNER AND VISION ROLES, STREAMING, CONNECTION TEST",
  "PERMISSION GATE, APPROVAL DIALOGS, GLOBAL STOP, EMERGENCY HOTKEY",
  "EXPERIMENTAL PUSH-TO-TALK VOICE AND OFFLINE TTS",
  "FLOATING MINI ASSISTANT, DARK AND LIGHT THEMES",
  "TASKS HISTORY AND ACTIVITY LOG",
];

const ROADMAP: { title: string; desc: string; state: "NEXT" | "LATER" }[] = [
  { title: "PDF AND OFFICE READING", desc: "READ PDF, DOCX AND XLSX CONTENT DIRECTLY IN TASKS.", state: "NEXT" },
  { title: "RECYCLE-BIN DELETE", desc: "FILE_DELETE MOVES TO THE RECYCLE BIN FIRST. OPTIONS AFTER.", state: "NEXT" },
  { title: "DEEP BROWSER AUTOMATION", desc: "TABS, FORMS AND NAVIGATION BEYOND OPENING A URL.", state: "NEXT" },
  { title: "CONTEXT COMPRESSION", desc: "LONG TASKS STAY WITHIN THE CONTEXT WINDOW. SMART TRIMMING.", state: "NEXT" },
  { title: "CODE SIGNING", desc: "A SIGNED INSTALLER. SMARTSCREEN STOPS WARNING.", state: "NEXT" },
  { title: "WAKE WORD", desc: "SAY THE NAME, THE ASSISTANT LISTENS. OPT-IN, LOCAL.", state: "LATER" },
  { title: "MCP SUPPORT", desc: "MODEL CONTEXT PROTOCOL TOOLS BESIDE THE BUILT-IN 26.", state: "LATER" },
];

export default function ChangelogPage() {
  return (
    <>
      <PageHead
        index="(07) CHANGELOG"
        kicker="SHIPPED, THEN SHIPPING. NO MYSTERY DATES."
        title={<>V0.1.2.<br />THE REAL<br />LOGO.</>}
        note="OPEN SOURCE. MIT LICENSE."
      />

      {/* 0.1.2 — THE REAL BRAND ICON */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <span className="lbl-sm self-start px-2 py-1 border-2 border-ink bg-signal">V0.1.2 — DEC 16</span>
          <h2 className="dsp dsp-md">THE<br />ICON.</h2>
          <Asterisk className="w-10 h-10" />
        </div>
        <div className="cell p-2 sm:p-3">
          <div className="bgrid sm:grid-cols-2">
            {FIXES_012.map((s) => (
              <div key={s} className="cell px-4 py-4 flex items-center gap-3">
                <span className="w-3 h-3 border-2 border-ink bg-paper flex-none" />
                <p className="para">{s}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* 0.1.1 — STARTUP RELIABILITY FIX */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <span className="lbl-sm self-start px-2 py-1 border-2 border-ink bg-paper">V0.1.1 — DEC 16</span>
          <h2 className="dsp dsp-md">THE<br />FIX.</h2>
          <Asterisk className="w-10 h-10" />
        </div>
        <div className="cell p-2 sm:p-3">
          <div className="bgrid sm:grid-cols-2">
            {FIXES_011.map((s) => (
              <div key={s} className="cell px-4 py-4 flex items-center gap-3">
                <span className="w-3 h-3 border-2 border-ink bg-paper flex-none" />
                <p className="para">{s}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* WHAT SHIPPED */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <span className="lbl-sm self-start px-2 py-1 border-2 border-ink bg-paper">V0.1.0</span>
          <h2 className="dsp dsp-md">IN THE<br />BOX.</h2>
          <Asterisk className="w-10 h-10" />
        </div>
        <div className="cell p-2 sm:p-3">
          <div className="bgrid sm:grid-cols-2">
            {SHIPPED.map((s, i) => (
              <div key={s} className={`cell px-4 py-4 flex items-center gap-3 ${i === 0 ? "bg-signal" : ""}`}>
                <span className="w-3 h-3 border-2 border-ink bg-paper flex-none" />
                <p className="para">{s}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* ROADMAP */}
      <section className="bgrid">
        <div className="cell px-5 py-6 flex flex-col gap-2">
          <h2 className="dsp dsp-md">ROADMAP.</h2>
          <p className="para max-w-[46rem]">NEXT MEANS NEXT RELEASE CYCLE. LATER MEANS AFTER. NO DATES PROMISED. NO DATES MISSED.</p>
        </div>
      </section>

      <section className="bgrid sm:grid-cols-2 lg:grid-cols-3">
        {ROADMAP.map((r) => (
          <div key={r.title} className="cell px-5 py-6 flex flex-col gap-4">
            <span className={`lbl-sm self-start px-2 py-1 border-2 border-ink ${r.state === "NEXT" ? "bg-signal" : "bg-paper"}`}>
              {r.state}
            </span>
            <h3 className="dsp dsp-sm">{r.title}</h3>
            <p className="para flex-1">{r.desc}</p>
          </div>
        ))}
      </section>
    </>
  );
}
