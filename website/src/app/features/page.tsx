import type { Metadata } from "next";
import Link from "next/link";
import { ArrowUpRight, Asterisk } from "@/components/icons";
import PageHead from "@/components/PageHead";
import Marquee from "@/components/Marquee";

export const metadata: Metadata = {
  title: "Features",
  description:
    "Chat that acts. 26 computer-use tools. Three modes. Nine providers. Local-first and light on low-end PCs.",
};

const FEATURES = [
  {
    title: "CHAT THAT ACTS",
    desc: "ASK IN PLAIN WORDS. HALLOAGEN PLANS, ASKS PERMISSION AND RUNS. EVERY STEP VISIBLE. PAUSE, RESUME OR STOP.",
    tags: "CHAT / TASKS",
  },
  {
    title: "26 COMPUTER-USE TOOLS",
    desc: "SCREEN, UI AUTOMATION, KEYBOARD AND MOUSE, FILES, APPS, BROWSER OPENING, CLIPBOARD. EVERY TOOL HAS A NAME AND A PERMISSION.",
    tags: "TOOLS / WINDOWS",
  },
  {
    title: "THREE MODES",
    desc: "OBSERVE LOOKS AND ANSWERS ONLY. ASSISTED ASKS BEFORE RISKY STEPS. AUTONOMOUS RUNS LOW-RISK FLOWS. DESTRUCTIVE ACTIONS ALWAYS ASK.",
    tags: "MODES / CONTROL",
  },
  {
    title: "NINE PROVIDERS",
    desc: "Z.AI (GLM), OPENAI, ANTHROPIC, GOOGLE GEMINI, DEEPSEEK, OPENROUTER, OLLAMA, LM STUDIO, ANY CUSTOM OPENAI-COMPATIBLE ENDPOINT.",
    tags: "MODELS / BYO KEY",
  },
  {
    title: "STREAMING AND TOOL CALLING",
    desc: "REPLIES STREAM TOKEN BY TOKEN. TOOL CALLS RUN THROUGH THE PLANNER. CONNECTION TEST BEFORE YOU COMMIT.",
    tags: "AI / PLUMBING",
  },
  {
    title: "VISION",
    desc: "ASSIGN A VISION MODEL TO READ SCREENSHOTS ON DEMAND. NOT CONTINUOUS. ONLY WHEN A TASK NEEDS EYES.",
    tags: "VISION / SCREEN",
  },
  {
    title: "VOICE, EXPERIMENTAL",
    desc: "OPTIONAL PUSH-TO-TALK INPUT. OPTIONAL OFFLINE TEXT-TO-SPEECH REPLIES. MICROPHONE OFF BY DEFAULT.",
    tags: "VOICE / OPT-IN",
  },
  {
    title: "FLOATING MINI ASSISTANT",
    desc: "A SMALL DRAGGABLE BOX WITH A MIC AND A STOP BUTTON. ALWAYS ON TOP WHEN YOU WANT IT. FULLY DISABLED WHEN YOU DON'T.",
    tags: "UI / WINDOW",
  },
  {
    title: "DARK AND LIGHT THEMES",
    desc: "TWO THEMES, SAME LANGUAGE. BLACK ON WHITE OR WHITE ON BLACK. YELLOW AND RED NEVER CHANGE.",
    tags: "UI / THEMES",
  },
  {
    title: "TASKS PAGE",
    desc: "LIVE STEPS AS NUMBERED ROWS. STATUS ON EACH STEP. FULL HISTORY OF EVERY TASK YOU RAN.",
    tags: "TASKS / HISTORY",
  },
  {
    title: "PERMISSIONS PAGE",
    desc: "MODES, PER-CATEGORY TOGGLES AND A FULL ACTIVITY LOG. SEE EVERY ACTION THE AGENT EVER TOOK.",
    tags: "SAFETY / LOG",
  },
  {
    title: "LIGHT ON LOW-END PCS",
    desc: "ABOUT 150 MB. NO BACKGROUND AI PROCESS. NO CONTINUOUS SCREEN CAPTURE. RUNS FINE ON 4 GB RAM.",
    tags: "PERFORMANCE",
  },
];

export default function FeaturesPage() {
  return (
    <>
      <PageHead
        index="(02) FEATURES"
        kicker="EVERYTHING THE APP DOES. NOTHING IT DOESN'T."
        title={<>FEATURES<br />THAT DO WORK.</>}
        note="V0.1.2 EARLY RELEASE"
      />

      <Marquee />

      <section className="bgrid sm:grid-cols-2 lg:grid-cols-3">
        {FEATURES.map((f, i) => (
          <div key={f.title} className={`cell px-5 py-6 flex flex-col gap-4 ${i === 0 ? "bg-signal" : ""}`}>
            <span className="dsp dsp-md">{String(i + 1).padStart(2, "0")}</span>
            <h2 className="dsp dsp-sm">{f.title}</h2>
            <p className="para flex-1">{f.desc}</p>
            <p className="lbl-xs opacity-70">TAGS: {f.tags}</p>
          </div>
        ))}

        {/* CTA cell */}
        <Link href="/app-ui" className="cell bg-alert text-ink px-5 py-6 flex flex-col gap-4 hover:bg-signal">
          <Asterisk className="w-10 h-10" />
          <h2 className="dsp dsp-sm">SEE THE APP UI</h2>
          <p className="para flex-1">SEVEN SCREENS. SAME BRUTALIST LANGUAGE. WPF XAML STYLES INCLUDED.</p>
          <span className="ulink lbl-sm">VIEW MOCKUPS <ArrowUpRight className="w-4 h-4" /></span>
        </Link>
      </section>
    </>
  );
}
