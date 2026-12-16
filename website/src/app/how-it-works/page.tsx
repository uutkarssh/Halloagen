import type { Metadata } from "next";
import Link from "next/link";
import { ArrowRight, ArrowUpRight } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "How It Works",
  description:
    "You ask. It plans. It asks permission when needed. It acts with Windows tools. It reports the result.",
};

const STEPS = [
  {
    n: "01",
    title: "YOU ASK",
    desc: "TYPE OR SPEAK ONE SENTENCE. PLAIN WORDS. NO SCRIPTS, NO MACROS, NO CODE.",
  },
  {
    n: "02",
    title: "IT PLANS",
    desc: "THE PLANNER MODEL BREAKS YOUR REQUEST INTO STEPS AND PICKS THE TOOLS IT NEEDS.",
  },
  {
    n: "03",
    title: "IT ASKS PERMISSION",
    desc: "RISKY STEPS STOP FOR YOUR APPROVAL. IN AUTONOMOUS MODE, LOW-RISK STEPS RUN ON. DESTRUCTIVE ACTIONS ALWAYS ASK.",
    highlight: true,
  },
  {
    n: "04",
    title: "IT ACTS WITH WINDOWS TOOLS",
    desc: "UI AUTOMATION, KEYBOARD, MOUSE, FILES, APPS. EACH TOOL CALL IS VALIDATED, LOGGED AND STOPPABLE.",
  },
  {
    n: "05",
    title: "IT REPORTS THE RESULT",
    desc: "A SHORT SUMMARY OF WHAT HAPPENED. THE FULL STEP LOG STAYS IN TASKS HISTORY.",
  },
];

const FLOW = ["CHAT", "PLANNER MODEL", "SAFETY GATE", "TOOLS", "WINDOWS"];

const EXAMPLES = [
  "OPEN MY DOWNLOADS FOLDER, FIND THE PDF WITH MY SCHOOL TIMETABLE, SUMMARIZE IT AND SAVE THE SUMMARY.",
  "SORT MY DOWNLOADS BY FILE TYPE AND MOVE ALL ZIP FILES INTO ONE FOLDER.",
  "OPEN MY BROWSER, GO TO MY TASKS PAGE AND READ TODAY'S LIST TO ME.",
];

export default function HowItWorksPage() {
  return (
    <>
      <PageHead
        index="(03) HOW IT WORKS"
        kicker="FIVE STEPS. NO MAGIC. NO HIDDEN PROMPTS."
        title={<>FIVE STEPS.<br />NO MAGIC.</>}
        note="EVERY STEP VISIBLE. EVERY ACTION LOGGED."
      />

      {/* TIMELINE */}
      <section className="bgrid">
        {STEPS.map((s) => (
          <div key={s.n} className="bgrid lg:grid-cols-[220px_1fr]">
            <div className={`cell flex items-center px-5 py-6 lg:py-8 ${s.highlight ? "bg-signal" : ""}`}>
              <span className="dsp dsp-num">{s.n}</span>
            </div>
            <div className="cell px-5 py-6 lg:px-8 lg:py-8 flex flex-col justify-center gap-3">
              <h2 className="dsp dsp-sm">{s.title}</h2>
              <p className="para max-w-[46rem]">{s.desc}</p>
            </div>
          </div>
        ))}
      </section>

      {/* DIAGRAM */}
      <section className="bgrid">
        <div className="cell px-5 py-6 flex flex-col gap-5">
          <p className="lbl">THE PIPELINE</p>
          <div className="bgrid grid-cols-1 lg:grid-cols-[1fr_auto_1fr_auto_1fr_auto_1fr_auto_1fr]">
            {FLOW.map((box, i) => (
              <FlowEntries key={box} box={box} i={i} last={i === FLOW.length - 1} />
            ))}
          </div>
        </div>
      </section>

      {/* EXAMPLE PROMPTS */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <h2 className="dsp dsp-md">TRY<br />THESE.</h2>
          <p className="lbl-sm max-w-[9rem]">COPY. PASTE. WATCH IT RUN.</p>
        </div>
        <div className="bgrid">
          {EXAMPLES.map((e, i) => (
            <div key={i} className="cell px-5 py-5 flex items-start gap-4">
              <span className="w-3.5 h-3.5 bg-signal border-2 border-ink flex-none mt-1" />
              <p className="para">"{e}"</p>
            </div>
          ))}
        </div>
      </section>

      {/* CTA */}
      <section className="bgrid lg:grid-cols-[1fr_280px]">
        <div className="cell bg-signal px-5 py-8 sm:px-8 flex flex-col justify-center gap-4">
          <h2 className="dsp dsp-md">READY TO TRY IT?</h2>
          <p className="para max-w-[30rem]">THE APP IS FREE AND OPEN SOURCE. ONE INSTALLER. NO ACCOUNT.</p>
        </div>
        <Link href="/download" className="cell bg-ink text-paper px-5 py-8 flex items-center justify-between hover:bg-alert hover:text-ink">
          <span className="dsp dsp-sm">GET THE APP</span>
          <ArrowUpRight className="w-8 h-8" />
        </Link>
      </section>
    </>
  );
}

function FlowEntries({ box, i, last }: { box: string; i: number; last: boolean }) {
  return (
    <>
      <div className={`cell flex items-center justify-center px-3 py-4 text-center ${i === 2 ? "bg-signal" : ""}`}>
        <span className="lbl">{box}</span>
      </div>
      {!last && (
        <div className="hidden lg:flex items-center justify-center bg-paper w-12">
          <ArrowRight className="w-6 h-4" />
        </div>
      )}
    </>
  );
}
