import type { Metadata } from "next";
import { ArrowUpRight, Asterisk } from "@/components/icons";
import PageHead from "@/components/PageHead";
import { Accordion } from "@/components/Accordion";

export const metadata: Metadata = {
  title: "Models & API",
  description:
    "Bring your own model. Nine providers, step-by-step setup, where to get each key, and where it is stored.",
};

const STEPS = [
  { n: "01", t: "OPEN THE APP", d: "GO TO THE MODELS PAGE. NOTHING IS CONNECTED YET." },
  { n: "02", t: "ADD PROVIDER", d: "CLICK ADD PROVIDER. CHOOSE FROM THE NINE." },
  { n: "03", t: "PASTE YOUR KEY", d: "ONE KEY PER PROVIDER. PASTE IT IN." },
  { n: "04", t: "FETCH MODEL LIST", d: "CLICK FETCH MODEL LIST. THE LIST COMES FROM THE PROVIDER." },
  { n: "05", t: "TEST CONNECTION", d: "CLICK TEST CONNECTION. A CHEAP PING. PASS OR FAIL." },
  { n: "06", t: "ASSIGN ROLES", d: "SAVE. ASSIGN THE PLANNER ROLE. ADD THE VISION ROLE FOR SCREEN READING." },
];

type Provider = {
  num: string;
  name: string;
  key: string;
  url: string;
  model: string;
  tip: string;
  docs: string;
  docsName: string;
};

const PROVIDERS: Provider[] = [
  {
    num: "01",
    name: "Z.AI (GLM)",
    key: "Z.AI ACCOUNT. CREATE A KEY AT Z.AI UNDER API KEYS. EMAIL SIGN-UP, NO PHONE.",
    url: "https://api.z.ai/api/paas/v4",
    model: "GLM-4.6 (PLANNER) / GLM-4.6V FOR VISION",
    tip: "INTERNATIONAL PORTAL: Z.AI. MAINLAND CHINA PORTAL USES OPEN.BIGMODEL.CN/API/PAAS/V4 INSTEAD.",
    docs: "https://docs.z.ai",
    docsName: "DOCS.Z.AI",
  },
  {
    num: "02",
    name: "OPENAI",
    key: "PLATFORM.OPENAI.COM. CREATE A SECRET KEY UNDER API KEYS.",
    url: "https://api.openai.com/v1",
    model: "GPT-4O (PLANNER + VISION IN ONE)",
    tip: "PAY PER TOKEN. SET A SPENDING LIMIT IN YOUR OPENAI ACCOUNT BEFORE YOU START.",
    docs: "https://platform.openai.com/docs",
    docsName: "OPENAI DOCS",
  },
  {
    num: "03",
    name: "ANTHROPIC",
    key: "CONSOLE.ANTHROPIC.COM. CREATE A KEY UNDER API KEYS.",
    url: "https://api.anthropic.com/v1/",
    model: "CLAUDE-SONNET-4-5",
    tip: "ANTHROPIC ALSO OFFERS AN OPENAI-SDK COMPATIBILITY LAYER. ALWAYS CHECK THE CURRENT MODEL NAMES IN THE DOCS.",
    docs: "https://platform.claude.com/docs",
    docsName: "CLAUDE DOCS",
  },
  {
    num: "04",
    name: "GOOGLE GEMINI",
    key: "GOOGLE AI STUDIO. GET A FREE API KEY AT AISTUDIO.GOOGLE.COM.",
    url: "https://generativelanguage.googleapis.com/v1beta/openai/",
    model: "GEMINI-2.5-FLASH",
    tip: "THE OPENAI-COMPATIBLE ENDPOINT IS DOCUMENTED BY GOOGLE. FREE TIER EXISTS WITH RATE LIMITS.",
    docs: "https://aistudio.google.com/docs/openai",
    docsName: "GEMINI OPENAI COMPAT",
  },
  {
    num: "05",
    name: "DEEPSEEK",
    key: "PLATFORM.DEEPSEEK.COM. CREATE AN API KEY.",
    url: "https://api.deepseek.com",
    model: "DEEPSEEK-CHAT",
    tip: "OPENAI-COMPATIBLE BY DESIGN. CHEAP AND STABLE FOR LONG TASKS.",
    docs: "https://api-docs.deepseek.com",
    docsName: "DEEPSEEK DOCS",
  },
  {
    num: "06",
    name: "OPENROUTER",
    key: "OPENROUTER.AI. CREATE A KEY UNDER KEYS.",
    url: "https://openrouter.ai/api/v1",
    model: "PROVIDER/MODEL, E.G. Z-AI/GLM-4.6",
    tip: "ONE KEY, MANY MODELS. MODEL NAMES ARE PREFIXED WITH THE PROVIDER SLUG.",
    docs: "https://openrouter.ai/docs",
    docsName: "OPENROUTER DOCS",
  },
  {
    num: "07",
    name: "OLLAMA (LOCAL)",
    key: "NO KEY. TYPE ANY PLACEHOLDER, E.G. OLLAMA.",
    url: "http://localhost:11434/v1",
    model: "LLAMA3.2 OR QWEN2.5:7B",
    tip: "RUNS ON YOUR MACHINE. NO INTERNET NEEDED AFTER DOWNLOAD. VISION SUPPORT DEPENDS ON THE MODEL.",
    docs: "https://ollama.com",
    docsName: "OLLAMA.COM",
  },
  {
    num: "08",
    name: "LM STUDIO (LOCAL)",
    key: "NO KEY. TYPE ANY PLACEHOLDER, E.G. LMSTUDIO.",
    url: "http://localhost:1234/v1",
    model: "ANY MODEL YOU LOADED IN LM STUDIO",
    tip: "START THE LOCAL SERVER IN LM STUDIO FIRST. THEN FETCH THE MODEL LIST.",
    docs: "https://lmstudio.ai/docs",
    docsName: "LM STUDIO DOCS",
  },
  {
    num: "09",
    name: "CUSTOM",
    key: "WHATEVER YOUR ENDPOINT NEEDS.",
    url: "ANY OPENAI-COMPATIBLE BASE URL",
    model: "WHATEVER THE ENDPOINT SERVES",
    tip: "FOR SELF-HOSTED GATEWAYS AND PROXIES. TEST CONNECTION BEFORE YOU PLAN AROUND IT.",
    docs: "https://platform.openai.com/docs/api-reference",
    docsName: "OPENAI API SHAPE",
  },
];

const TROUBLE = [
  {
    num: "01",
    title: "INVALID KEY",
    content: <p className="para">COPY THE KEY AGAIN. NO SPACES, NO NEWLINES. IF IT STILL FAILS, THE KEY WAS REVOKED. MAKE A NEW ONE.</p>,
  },
  {
    num: "02",
    title: "NO MODELS LISTED",
    content: <p className="para">CHECK THE BASE URL. CHECK YOUR NETWORK. CHECK THAT THE KEY HAS MODEL-LIST PERMISSIONS.</p>,
  },
  {
    num: "03",
    title: "VISION NOT WORKING",
    content: <p className="para">THE VISION ROLE NEEDS A VISION-CAPABLE MODEL. ASSIGN ONE. WITHOUT IT, SCREEN READING IS OFF.</p>,
  },
  {
    num: "04",
    title: "LOCAL MODEL NOT REACHABLE",
    content: <p className="para">IS OLLAMA OR LM STUDIO RUNNING? IS THE PORT RIGHT? LOCALHOST ONLY, NO REMOTE. FIREWALLS CAN BLOCK LOOPBACK TOO.</p>,
  },
];

function ProviderBody(p: Provider) {
  return (
    <div className="bgrid sm:grid-cols-[132px_1fr]">
      <div className="cell hidden sm:block" />
      <div className="cell">
        <div className="bgrid sm:grid-cols-2">
          <Field label="WHERE TO GET THE KEY" value={p.key} />
          <Field label="BASE URL" value={p.url} mono />
          <Field label="EXAMPLE MODEL" value={p.model} />
          <Field label="TIP" value={p.tip} />
        </div>
        <p className="lbl-xs px-4 py-3 border-t-2 border-ink flex items-center gap-2">
          <Asterisk className="w-3.5 h-3.5 flex-none" />
          URLs AND MODEL NAMES CHANGE. CHECK THE PROVIDER'S DOCS.
        </p>
        <p className="lbl-xs px-4 py-3 border-t-2 border-ink">
          <a href={p.docs} target="_blank" rel="noopener noreferrer" className="ulink underline underline-offset-4">
            {p.docsName} <ArrowUpRight className="w-3.5 h-3.5" />
          </a>
        </p>
      </div>
    </div>
  );
}

function Field({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="cell px-4 py-3">
      <p className="lbl-xs opacity-60 mb-1.5">{label}</p>
      <p className={`lbl-sm ${mono ? "font-mono tracking-normal normal-case" : ""}`}>{value}</p>
    </div>
  );
}

export default function ModelsApiPage() {
  return (
    <>
      <PageHead
        index="(04) MODELS & API"
        kicker="NO BUILT-IN MODEL. NO MIDDLEMAN. YOUR ACCOUNT, YOUR BILL."
        title={<>BRING YOUR<br />OWN MODEL.</>}
        note="NINE PROVIDERS. SAME SIX STEPS."
      />

      {/* SIX STEPS */}
      <section className="bgrid sm:grid-cols-2 lg:grid-cols-3">
        {STEPS.map((s) => (
          <div key={s.n} className={`cell px-5 py-5 flex flex-col gap-3 ${s.n === "06" ? "bg-signal" : ""}`}>
            <span className="dsp dsp-md">{s.n}</span>
            <h2 className="lbl">{s.t}</h2>
            <p className="para flex-1">{s.d}</p>
          </div>
        ))}
      </section>

      {/* PROVIDER ACCORDIONS */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <h2 className="dsp dsp-md">THE<br />NINE.</h2>
          <p className="lbl-sm max-w-[9rem]">KEY. URL. MODEL. TIP.</p>
        </div>
        <div className="cell p-2 sm:p-3">
          <Accordion
            items={PROVIDERS.map((p) => ({
              num: p.num,
              title: p.name,
              content: <ProviderBody {...p} />,
            }))}
          />
        </div>
      </section>

      {/* KEYS ARE SAFE */}
      <section className="bgrid lg:grid-cols-[18fr_82fr]">
        <div className="cell bg-signal flex items-center justify-center py-8">
          <Asterisk className="w-16 h-16" />
        </div>
        <div className="cell px-5 py-6 sm:px-8 flex flex-col justify-center gap-3">
          <h2 className="dsp dsp-md">KEYS ARE SAFE.</h2>
          <p className="para max-w-[46rem]">
            KEYS LIVE IN WINDOWS CREDENTIAL MANAGER. NEVER IN THE DATABASE. NEVER IN LOGS. NEVER SENT TO ANY HALLOAGEN SERVER. THERE IS NO HALLOAGEN SERVER.
          </p>
        </div>
      </section>

      {/* TROUBLESHOOTING */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <h2 className="dsp dsp-md">STUCK?</h2>
          <p className="lbl-sm max-w-[9rem]">FOUR COMMON FAILURES.</p>
        </div>
        <div className="cell p-2 sm:p-3">
          <Accordion items={TROUBLE} />
        </div>
      </section>
    </>
  );
}
