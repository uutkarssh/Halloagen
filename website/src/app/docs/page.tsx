import type { Metadata } from "next";
import Link from "next/link";
import { ArrowUpRight, Asterisk } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "Docs",
  description:
    "Quick start, modes, permissions, providers, the tool list, voice, settings, data and privacy, and uninstall.",
};

const SECTIONS = [
  { id: "quick-start", label: "QUICK START" },
  { id: "modes", label: "MODES" },
  { id: "permissions", label: "PERMISSIONS" },
  { id: "providers", label: "PROVIDERS" },
  { id: "tools", label: "TOOLS LIST" },
  { id: "voice", label: "VOICE" },
  { id: "settings", label: "SETTINGS" },
  { id: "data", label: "DATA AND PRIVACY" },
  { id: "uninstall", label: "UNINSTALL" },
];

const TOOL_GROUPS: { group: string; tools: string[]; note: string }[] = [
  {
    group: "SCREEN AND WINDOWS",
    tools: ["CAPTURE_SCREEN", "CAPTURE_WINDOW", "LIST_WINDOWS", "FOCUS_WINDOW", "SET_WINDOW_STATE"],
    note: "SCREENSHOTS ARE ON DEMAND. NEVER CONTINUOUS.",
  },
  {
    group: "UI AUTOMATION",
    tools: ["UIA_FIND", "UIA_CLICK", "UIA_READ_TEXT", "UIA_SET_VALUE"],
    note: "CONTROLS BY NAME AND ROLE, NOT BY RAW COORDINATES.",
  },
  {
    group: "KEYBOARD AND MOUSE",
    tools: ["TYPE_TEXT", "PRESS_KEY", "HOTKEY", "CLICK"],
    note: "REAL INPUT EVENTS. EACH CALL PASSES THE PERMISSION GATE.",
  },
  {
    group: "FILES",
    tools: ["FILE_SEARCH", "FILE_READ", "FILE_WRITE", "FILE_CREATE", "FILE_COPY", "FILE_MOVE", "FILE_DELETE", "LIST_DIRECTORY", "OPEN_FILE"],
    note: "FILE_DELETE ALWAYS ASKS FOR APPROVAL. NO SILENT DELETES.",
  },
  {
    group: "APPS AND BROWSER",
    tools: ["LAUNCH_APP", "OPEN_URL"],
    note: "OPENING IS THE SCOPE. DEEP BROWSER CONTROL IS ON THE ROADMAP.",
  },
  {
    group: "CLIPBOARD",
    tools: ["CLIPBOARD_READ", "CLIPBOARD_WRITE"],
    note: "CLIPBOARD IS TEMPORARY MEMORY. TREATED LIKE ANY TOOL.",
  },
];

function H2({ id, children }: { id: string; children: string }) {
  return (
    <h2 id={id} className="dsp dsp-md scroll-mt-24">
      {children}
    </h2>
  );
}

export default function DocsPage() {
  return (
    <>
      <PageHead
        index="(06) DOCS"
        kicker="EVERYTHING IN WRITING. SHORT, SQUARE, USEFUL."
        title={<>READ<br />THIS.</>}
        note="V0.1.2. EARLY RELEASE."
      />

      <div className="bgrid lg:grid-cols-[240px_1fr]">
        {/* SIDEBAR */}
        <nav className="cell" aria-label="Docs sections">
          <div className="bgrid sticky top-0">
            {SECTIONS.map((s, i) => (
              <a
                key={s.id}
                href={`#${s.id}`}
                className="cell flex items-center justify-between px-4 py-3 lbl-sm hover:bg-signal"
              >
                <span>{String(i + 1).padStart(2, "0")}</span>
                <span className="text-right">{s.label}</span>
              </a>
            ))}
          </div>
        </nav>

        {/* CONTENT */}
        <div className="cell px-5 py-8 sm:px-10 sm:py-10 flex flex-col gap-12">

          <section id="quick-start" className="flex flex-col gap-4 scroll-mt-24">
            <H2 id="quick-start-h">QUICK START</H2>
            <p className="para">FOUR MOVES FROM ZERO TO YOUR FIRST TASK.</p>
            <div className="bgrid sm:grid-cols-2">
              {[
                ["01", "INSTALL", "RUN THE INSTALLER. OPEN THE APP. NO ACCOUNT, NO WIZARD."],
                ["02", "ADD A MODEL", "MODELS PAGE. ADD PROVIDER. PASTE KEY. FETCH LIST. TEST. SAVE."],
                ["03", "PICK A MODE", "START IN ASSISTED. THE AGENT ASKS BEFORE RISKY STEPS."],
                ["04", "GIVE A TASK", "TYPE ONE SENTENCE. WATCH THE STEPS. STOP ANYTIME."],
              ].map(([n, t, d]) => (
                <div key={n} className="cell px-4 py-4 flex flex-col gap-2">
                  <span className="dsp dsp-sm">{n}</span>
                  <p className="lbl">{t}</p>
                  <p className="para">{d}</p>
                </div>
              ))}
            </div>
            <p className="lbl-sm">
              FULL PROVIDER DETAILS ON THE{" "}
              <Link href="/models-api" className="underline underline-offset-4 hover:bg-signal px-1">
                MODELS & API PAGE
              </Link>
              .
            </p>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="modes">
            <H2 id="modes-h">MODES</H2>
            <div className="bgrid sm:grid-cols-3">
              {[
                ["OBSERVE", "LOOKS AND ANSWERS. NO CLICKS. NO FILES. SAFEST.", false],
                ["ASSISTED", "RUNS STEPS AND ASKS BEFORE ANYTHING RISKY. DEFAULT.", true],
                ["AUTONOMOUS", "LOW-RISK FLOWS RUN ALONE. DESTRUCTIVE ACTIONS STILL ASK.", false],
              ].map(([t, d, hot]) => (
                <div key={t as string} className={`cell px-4 py-4 flex flex-col gap-2 ${hot ? "bg-signal" : ""}`}>
                  <p className="dsp dsp-sm">{t as string}</p>
                  <p className="para">{d as string}</p>
                </div>
              ))}
            </div>
            <p className="para">SWITCH MODES ANYTIME. THE CURRENT MODE SHOWS IN THE CHAT AND THE TASK STRIP.</p>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="permissions">
            <H2 id="permissions-h">PERMISSIONS</H2>
            <p className="para">FIVE CATEGORIES. EACH ONE HAS A TOGGLE: SCREEN, INPUT, FILES, BROWSER, APPS.</p>
            <div className="bgrid sm:grid-cols-2">
              {[
                ["PERMISSION GATE", "EVERY TOOL CALL CHECKS CATEGORY, MODE AND RISK BEFORE RUNNING."],
                ["ACTIVITY LOG", "WHEN ENABLED, EVERY ACTION LANDS IN THE LOG WITH A TIMESTAMP."],
                ["GLOBAL STOP", "STOP BUTTON AND CTRL+ALT+SHIFT+X KILL ANY RUNNING TASK."],
                ["AUTONOMOUS LIMITS", "DESTRUCTIVE TOOLS ARE EXCLUDED FROM AUTONOMOUS MODE ENTIRELY."],
              ].map(([t, d]) => (
                <div key={t} className="cell px-4 py-4">
                  <p className="lbl">{t}</p>
                  <p className="para mt-1">{d}</p>
                </div>
              ))}
            </div>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="providers">
            <H2 id="providers-h">PROVIDERS</H2>
            <p className="para">NINE: Z.AI (GLM), OPENAI, ANTHROPIC, GOOGLE GEMINI, DEEPSEEK, OPENROUTER, OLLAMA, LM STUDIO, CUSTOM.</p>
            <p className="para">THREE ROLES: PLANNER, VISION, VOICE. ONE MODEL CAN HOLD ALL THREE.</p>
            <p className="para">CONNECTION TEST RUNS ONE CHEAP REQUEST BEFORE YOU RELY ON IT.</p>
            <Link href="/models-api" className="btn self-start">
              <span>PROVIDER SETUP GUIDE</span>
              <ArrowUpRight className="w-4 h-4" />
            </Link>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="tools">
            <H2 id="tools-h">TOOLS LIST</H2>
            <p className="para">26 TOOLS. EVERY TOOL HAS A NAME, AN INPUT AND OUTPUT SCHEMA, AND A PERMISSION.</p>
            {TOOL_GROUPS.map((g) => (
              <div key={g.group} className="bgrid sm:grid-cols-[220px_1fr]">
                <div className="cell px-4 py-3 flex items-center">
                  <p className="lbl">{g.group}</p>
                </div>
                <div className="cell px-4 py-3 flex flex-col gap-2">
                  <p className="font-mono text-xs tracking-tight leading-relaxed">{g.tools.join("  ")}</p>
                  <p className="lbl-xs opacity-70">{g.note}</p>
                </div>
              </div>
            ))}
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="voice">
            <H2 id="voice-h">VOICE</H2>
            <p className="para">PUSH-TO-TALK INPUT. EXPERIMENTAL. OFFLINE TEXT-TO-SPEECH FOR REPLIES.</p>
            <p className="para">MICROPHONE IS OFF BY DEFAULT. THERE IS NO WAKE WORD YET. THE WAKE WORD IS ON THE ROADMAP.</p>
            <div className="cell bg-signal px-4 py-3 self-start">
              <p className="lbl">STATUS: EXPERIMENTAL</p>
            </div>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="settings">
            <H2 id="settings-h">SETTINGS</H2>
            <div className="bgrid sm:grid-cols-2">
              {[
                ["THEME", "DARK OR LIGHT. YELLOW AND RED STAY THE SAME."],
                ["STARTUP", "START WITH WINDOWS. OFF BY DEFAULT."],
                ["VOICE", "PUSH-TO-TALK AND TEXT-TO-SPEECH TOGGLES. BOTH OFF."],
                ["SCREENSHOT SIZE", "SMALLER SCREENSHOTS SAVE TOKENS ON VISION TASKS."],
                ["PRIVACY", "LOGS OFF BY DEFAULT. NOTHING LEAVES THE MACHINE."],
                ["DELETE-ALL DATA", "ONE BUTTON. GONE IS GONE."],
              ].map(([t, d]) => (
                <div key={t} className="cell px-4 py-4">
                  <p className="lbl">{t}</p>
                  <p className="para mt-1">{d}</p>
                </div>
              ))}
            </div>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="data">
            <H2 id="data-h">DATA AND PRIVACY</H2>
            <p className="para">ALL DATA LIVES IN %LOCALAPPDATA%\HALLOAGEN. CONVERSATIONS, TASKS AND SETTINGS IN SQLITE.</p>
            <p className="para">API KEYS LIVE IN WINDOWS CREDENTIAL MANAGER. NOT IN THE DATABASE. NOT IN LOGS.</p>
            <p className="para">THERE IS NO HALLOAGEN SERVER. THE ONLY NETWORK TRAFFIC IS YOUR MODEL PROVIDER.</p>
            <div className="cell bg-ink text-paper px-4 py-3 flex items-center gap-3 self-start">
              <Asterisk className="w-4 h-4 text-signal flex-none" />
              <p className="lbl">LOCAL-FIRST. CHECK IT YOURSELF. IT IS OPEN SOURCE.</p>
            </div>
          </section>

          <section className="flex flex-col gap-4 scroll-mt-24" id="uninstall">
            <H2 id="uninstall-h">UNINSTALL</H2>
            <div className="bgrid sm:grid-cols-2">
              {[
                ["01", "DELETE DATA", "SETTINGS. DELETE-ALL DATA. HISTORY, TASKS AND PREFERENCES GONE."],
                ["02", "REMOVE KEYS", "REMOVE HALLOAGEN ENTRIES IN WINDOWS CREDENTIAL MANAGER."],
                ["03", "UNINSTALL APP", "WINDOWS SETTINGS. APPS. HALLOAGEN. UNINSTALL."],
                ["04", "PORTABLE", "NO INSTALLER WAS USED. DELETE THE FOLDER. THAT IS IT."],
              ].map(([n, t, d]) => (
                <div key={n} className="cell px-4 py-4 flex gap-3">
                  <span className="dsp dsp-sm flex-none">{n}</span>
                  <div>
                    <p className="lbl">{t}</p>
                    <p className="para mt-1">{d}</p>
                  </div>
                </div>
              ))}
            </div>
          </section>
        </div>
      </div>
    </>
  );
}
