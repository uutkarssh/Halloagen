import type { Metadata } from "next";
import Link from "next/link";
import { ArrowUpRight, StopIcon, Asterisk, CheckIcon } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "Safety & Privacy",
  description:
    "A permission gate on every tool call. Approval dialogs for destructive actions. One stop button and one hotkey. All data local.",
};

const GUARANTEES = [
  {
    title: "PERMISSION GATE",
    desc: "EVERY TOOL CALL PASSES A GATE. SCREEN, INPUT, FILES, BROWSER, APPS. EACH CATEGORY HAS ITS OWN TOGGLE.",
    tag: "GATE / TOGGLES",
  },
  {
    title: "APPROVAL DIALOGS",
    desc: "DESTRUCTIVE ACTIONS STOP AND ASK. THE DIALOG SHOWS THE ACTION IN PLAIN WORDS. ALLOW OR DENY. NOTHING ELSE PROCEEDS.",
    tag: "APPROVAL / ALLOW / DENY",
  },
  {
    title: "UNTRUSTED TEXT",
    desc: "TEXT FOUND IN FILES, WEB PAGES AND SCREENSHOTS IS DATA, NOT INSTRUCTIONS. IT CAN NEVER OVERRIDE YOUR REQUEST OR SAFETY RULES.",
    tag: "INJECTION / DEFENSE",
  },
  {
    title: "MICROPHONE OFF",
    desc: "VOICE IS OPT-IN. THE MIC IS OFF BY DEFAULT. PUSH-TO-TALK ONLY. NO WAKE WORD, NO ALWAYS-ON LISTENING.",
    tag: "VOICE / DEFAULT OFF",
  },
  {
    title: "LOGS OFF",
    desc: "ACTIVITY LOGS EXIST BUT START DISABLED. TURN THEM ON WHEN YOU WANT AUDIT TRAILS. THEY STAY ON DISK.",
    tag: "LOGS / DEFAULT OFF",
  },
  {
    title: "ALL DATA LOCAL",
    desc: "CONVERSATIONS AND SETTINGS LIVE IN %LOCALAPPDATA%\\HALLOAGEN. NOTHING IS UPLOADED. THERE IS NO HALLOAGEN CLOUD.",
    tag: "STORAGE / LOCAL",
  },
  {
    title: "DELETE-ALL CONTROLS",
    desc: "SETTINGS HAS DELETE-ALL. ONE CLICK WIPES HISTORY, TASKS AND PREFERENCES. KEYS YOU REMOVE YOURSELF IN CREDENTIAL MANAGER.",
    tag: "DATA / CONTROL",
  },
  {
    title: "NO INVENTED SAFETY",
    desc: "THIS IS V0.1.2. EARLY RELEASE. SUPERVISE IT LIKE ANY TOOL THAT MOVES YOUR MOUSE. IT ASKS BEFORE IT ACTS.",
    tag: "HONESTY",
  },
];

const MODES = [
  { n: "01", name: "OBSERVE", desc: "LOOKS AND ANSWERS ONLY. NO CLICKS. NO FILES." },
  { n: "02", name: "ASSISTED", desc: "RUNS STEPS. ASKS BEFORE ANYTHING RISKY." },
  { n: "03", name: "AUTONOMOUS", desc: "LOW-RISK FLOWS ONLY. DESTRUCTIVE ACTIONS STILL ASK." },
];

export default function SafetyPage() {
  return (
    <>
      <PageHead
        index="(05) SAFETY"
        kicker="POWER IS USELESS WITHOUT A KILL SWITCH."
        title={<>POWER.<br />WITH A KILL<br />SWITCH.</>}
        note="SUPERVISED AUTOMATION. NOTHING HIDDEN."
      />

      {/* EMERGENCY STOP */}
      <section className="bgrid lg:grid-cols-[58fr_42fr]">
        <div className="cell bg-alert flex items-center gap-6 px-5 sm:px-8 py-8">
          <span className="bg-ink text-paper border-2 border-ink w-24 h-24 sm:w-32 sm:h-32 flex items-center justify-center">
            <StopIcon className="w-12 h-12 sm:w-16 sm:h-16" />
          </span>
          <div className="flex flex-col gap-2">
            <p className="dsp dsp-md">STOP.</p>
            <p className="para">ONE CLICK. ANY TASK. EVERY TIME. ALWAYS VISIBLE WHILE A TASK RUNS.</p>
          </div>
        </div>
        <div className="cell bg-ink text-paper px-5 sm:px-8 py-8 flex flex-col justify-center gap-3">
          <p className="lbl">EMERGENCY HOTKEY</p>
          <p className="dsp dsp-md">CTRL + ALT + SHIFT + X</p>
          <p className="para">WORKS EVEN WHEN THE WINDOW IS BURIED. KILLS THE TASK IN ONE STROKE.</p>
        </div>
      </section>

      {/* MODES STRIP */}
      <section className="bgrid sm:grid-cols-3">
        {MODES.map((m, i) => (
          <div key={m.n} className={`cell px-5 py-5 flex items-center gap-4 ${i === 1 ? "bg-signal" : ""}`}>
            <span className="dsp dsp-md">{m.n}</span>
            <div>
              <p className="dsp dsp-sm">{m.name}</p>
              <p className="para">{m.desc}</p>
            </div>
          </div>
        ))}
      </section>

      {/* GUARANTEES GRID */}
      <section className="bgrid sm:grid-cols-2 lg:grid-cols-4">
        {GUARANTEES.map((g) => (
          <div key={g.title} className="cell px-5 py-6 flex flex-col gap-4">
            <CheckIcon className="w-5 h-5" />
            <h2 className="dsp dsp-sm">{g.title}</h2>
            <p className="para flex-1">{g.desc}</p>
            <p className="lbl-xs opacity-70">{g.tag}</p>
          </div>
        ))}
      </section>

      {/* CTA */}
      <section className="bgrid lg:grid-cols-[1fr_280px]">
        <div className="cell bg-signal px-5 py-8 sm:px-8 flex flex-col justify-center gap-4">
          <h2 className="dsp dsp-md">READ THE FINE PRINT.</h2>
          <p className="para max-w-[30rem]">DATA PATHS, PERMISSIONS AND UNINSTALL, IN FULL. NO ASTERISKS EXCEPT THESE.</p>
          <Asterisk className="w-8 h-8" />
        </div>
        <Link href="/docs" className="cell bg-ink text-paper px-5 py-8 flex items-center justify-between hover:bg-alert hover:text-ink">
          <span className="dsp dsp-sm">OPEN DOCS</span>
          <ArrowUpRight className="w-8 h-8" />
        </Link>
      </section>
    </>
  );
}
