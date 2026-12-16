"use client";

import { ReactNode } from "react";
import { CheckIcon, MicIcon, StopIcon, ArrowUpRight } from "@/components/icons";

/* ================================================================== */
/* WPF app UI mockups. Same brutalist language as the site.           */
/* `dark` flips to: black background, white borders, same accents.   */

type DP = { dark: boolean };

const b = (dark: boolean, extra = "") =>
  `border-2 ${dark ? "border-paper bg-ink text-paper" : "border-ink bg-paper text-ink"} ${extra}`;
const bInk = (dark: boolean) => (dark ? "border-paper" : "border-ink");

function Chip({ dark, active, children }: DP & { active?: boolean; children: ReactNode }) {
  return (
    <span
      className={`lbl-xs px-1.5 py-1 border-2 ${bInk(dark)} ${
        active ? "bg-signal text-ink border-signal" : dark ? "bg-ink text-paper" : "bg-paper text-ink"
      }`}
    >
      {children}
    </span>
  );
}

function Lbl({ dark, children, dim }: DP & { children: ReactNode; dim?: boolean }) {
  return <p className={`lbl-xs ${dim ? (dark ? "text-paper/60" : "text-ink/60") : ""}`}>{children}</p>;
}

function Win({ dark, active, children }: DP & { active: string; children: ReactNode }) {
  return (
    <div className={`${b(dark)} mx-auto w-full max-w-[880px]`}>
      {/* title bar */}
      <div className={`flex items-center gap-2 border-b-2 px-2 py-1.5 ${bInk(dark)}`}>
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img src="/brand/logo-mark.png" alt="" className="w-5 h-5" />
        <span className="dsp text-sm">HALLOAGEN</span>
        <div className="ml-auto flex gap-1">
          {[0, 1, 2].map((i) => (
            <span key={i} className={`w-3.5 h-3.5 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`} />
          ))}
        </div>
      </div>
      <div className="grid grid-cols-[132px_1fr] sm:grid-cols-[170px_1fr]">
        {/* sidebar */}
        <div className={`border-r-2 ${bInk(dark)} p-1.5 flex flex-col gap-1`}>
          {["HOME", "TASKS", "MODELS", "PERMISSIONS", "SETTINGS"].map((n) => (
            <span
              key={n}
              className={`lbl-xs px-2 py-2 border-2 ${bInk(dark)} ${
                n === active ? "bg-signal text-ink border-signal" : dark ? "bg-ink text-paper" : "bg-paper"
              }`}
            >
              {n}
            </span>
          ))}
          <span className={`lbl-xs px-2 py-2 border-2 bg-alert text-ink border-ink mt-auto text-center font-bold`}>
            STOP
          </span>
        </div>
        {/* content */}
        <div className="p-3 space-y-3">{children}</div>
      </div>
      {/* status bar */}
      <div className={`border-t-2 px-2 py-1 flex items-center justify-between ${bInk(dark)}`}>
        <Lbl dark={dark}>MODE: ASSISTED</Lbl>
        <Lbl dark={dark}>PLANNER: GLM-4.6</Lbl>
        <Lbl dark={dark}>TASK: 1 RUNNING</Lbl>
      </div>
    </div>
  );
}

function Toggle({ dark, on, label }: DP & { on: boolean; label: string }) {
  return (
    <span className={`flex items-center gap-2 border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
      <span className={`w-4 h-4 border-2 ${bInk(dark)} flex items-center justify-center ${on ? "bg-signal" : ""}`}>
        {on && <CheckIcon className="w-3 h-3 text-ink" />}
      </span>
      <Lbl dark={dark}>{label}</Lbl>
    </span>
  );
}

/* ------------------------------ HOME ------------------------------- */

export function WpfHome({ dark }: DP) {
  return (
    <Win dark={dark} active="HOME">
      <div className="flex flex-wrap gap-1.5">
        <Chip dark={dark}>OBSERVE</Chip>
        <Chip dark={dark} active>ASSISTED</Chip>
        <Chip dark={dark}>AUTONOMOUS</Chip>
        <span className={`ml-auto lbl-xs px-1.5 py-1 border-2 ${bInk(dark)} ${dark ? "bg-paper text-ink" : "bg-ink text-paper"}`}>
          GLM-4.6 / VISION: GLM-4.6V
        </span>
      </div>

      <div className={`border-2 p-3 space-y-3 ${bInk(dark)}`}>
        <div className={`border-2 p-2 ${bInk(dark)}`}>
          <Lbl dark={dark} dim>YOU</Lbl>
          <p className="para mt-1">
            "OPEN MY DOWNLOADS FOLDER, FIND THE PDF WITH MY SCHOOL TIMETABLE, SUMMARIZE IT AND SAVE THE SUMMARY."
          </p>
        </div>
        <div className={`border-2 p-2 ${bInk(dark)}`}>
          <Lbl dark={dark} dim>HALLOAGEN</Lbl>
          <p className="para mt-1">
            PLANNED 4 STEPS. STEP 2 OF 4 RUNNING. TIMETABLE.PDF FOUND. SUMMARY DRAFT READY. SAVE AS SUMMARY.TXT ON APPROVAL.
          </p>
        </div>
      </div>

      <p className="lbl-xs">QUICK ACTIONS</p>
      <div className={`grid grid-cols-2 gap-2 ${dark ? "bg-paper/20" : "bg-ink"} p-[2px]`}>
        {["CLEAN MY DESKTOP", "SORT MY DOWNLOADS", "FIND LARGE FILES", "READ THIS SCREEN"].map((q) => (
          <span key={q} className={`lbl-xs px-2 py-2 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            {q}
          </span>
        ))}
      </div>

      <div className="flex gap-2">
        <div className={`flex-1 border-2 px-2 py-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          <Lbl dark={dark} dim>TYPE OR SPEAK YOUR TASK</Lbl>
        </div>
        <span className={`w-9 h-9 border-2 flex items-center justify-center ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          <MicIcon className="w-4 h-4" />
        </span>
        <span className={`w-14 h-9 border-2 flex items-center justify-center lbl-xs font-bold ${dark ? "bg-paper text-ink border-paper" : "bg-ink text-paper border-ink"}`}>
          SEND
        </span>
      </div>

      <div className="flex items-center gap-2">
        <span className={`lbl-xs flex-1 border-2 px-2 py-1.5 truncate ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          STEP 2 OF 4: FIND TIMETABLE.PDF
        </span>
        <span className="lbl-xs px-2 py-1.5 border-2 border-ink bg-alert text-ink font-bold flex items-center gap-1.5">
          <StopIcon className="w-3.5 h-3.5" /> STOP
        </span>
      </div>
    </Win>
  );
}

/* ------------------------------ TASKS ------------------------------ */

export function WpfTasks({ dark }: DP) {
  const steps = [
    { n: "01", t: "OPEN DOWNLOADS FOLDER", s: "DONE" },
    { n: "02", t: "FIND TIMETABLE.PDF", s: "DONE" },
    { n: "03", t: "READ PDF AND SUMMARIZE", s: "RUNNING" },
    { n: "04", t: "SAVE SUMMARY.TXT", s: "QUEUED" },
  ];
  return (
    <Win dark={dark} active="TASKS">
      <p className="lbl-xs">CURRENT TASK. 2 OF 4 STEPS DONE.</p>
      <div className={`grid gap-[2px] ${dark ? "bg-paper/30" : "bg-ink"}`}>
        {steps.map((st) => (
          <div key={st.n} className={`flex items-center gap-2 border-2 px-2 py-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <span className="dsp dsp-sm">{st.n}</span>
            <span className="lbl-xs flex-1 truncate">{st.t}</span>
            <span
              className={`lbl-xs px-1.5 py-0.5 border-2 ${bInk(dark)} ${
                st.s === "DONE" ? "bg-signal text-ink border-signal" : st.s === "RUNNING" ? "bg-alert text-ink border-ink" : dark ? "bg-ink" : "bg-paper"
              }`}
            >
              {st.s}
            </span>
          </div>
        ))}
      </div>
      <div className="flex flex-wrap gap-2">
        {["PAUSE", "RESUME", "CANCEL"].map((c) => (
          <span key={c} className={`lbl-xs px-3 py-1.5 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            {c}
          </span>
        ))}
        <span className="lbl-xs ml-auto px-4 py-1.5 border-2 border-ink bg-alert text-ink font-bold flex items-center gap-1.5">
          <StopIcon className="w-3.5 h-3.5" /> STOP ALL
        </span>
      </div>
      <p className="lbl-xs pt-1">HISTORY</p>
      <div className={`grid gap-[2px] ${dark ? "bg-paper/30" : "bg-ink"}`}>
        {[
          ["01", "SORT DOWNLOADS BY TYPE", "DONE"],
          ["02", "FIND LARGE FILES OVER 1 GB", "DONE"],
          ["03", "CLEAN DESKTOP SCREENSHOTS", "STOPPED BY USER"],
        ].map(([n, t, s]) => (
          <div key={n} className={`flex items-center gap-2 border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <span className="lbl-xs">{n}</span>
            <span className="lbl-xs flex-1 truncate">{t}</span>
            <span className="lbl-xs opacity-60">{s}</span>
          </div>
        ))}
      </div>
    </Win>
  );
}

/* ------------------------------ MODELS ----------------------------- */

export function WpfModels({ dark }: DP) {
  return (
    <Win dark={dark} active="MODELS">
      <div className={`grid gap-[2px] sm:grid-cols-2 ${dark ? "bg-paper/30" : "bg-ink"}`}>
        {[
          ["Z.AI (GLM)", "CONNECTED", "PLANNER + VISION", true],
          ["OPENAI", "NOT SET", "—", false],
          ["OLLAMA (LOCAL)", "RUNNING", "NOT ASSIGNED", true],
        ].map(([n, st, role, ok]) => (
          <div key={n as string} className={`flex items-center gap-2 border-2 px-2 py-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <span className={`w-3 h-3 border-2 ${bInk(dark)} ${ok ? "bg-signal" : ""}`} />
            <div className="flex-1">
              <Lbl dark={dark}>{n as string}</Lbl>
              <Lbl dark={dark} dim>{st as string}</Lbl>
            </div>
            <span className={`lbl-xs px-1 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>{role as string}</span>
          </div>
        ))}
      </div>

      <p className="lbl-xs">ADD PROVIDER</p>
      <div className={`border-2 p-2 space-y-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
        <div className={`border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          <Lbl dark={dark} dim>PROVIDER: Z.AI (GLM)</Lbl>
        </div>
        <div className={`border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          <Lbl dark={dark} dim>API KEY: •••••••••••• (CREDENTIAL MANAGER)</Lbl>
        </div>
        <div className={`border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          <Lbl dark={dark} dim>BASE URL: HTTPS://API.Z.AI/API/PAAS/V4</Lbl>
        </div>
        <div className="flex flex-wrap gap-2">
          <span className={`lbl-xs px-2 py-1.5 border-2 ${bInk(dark)} ${dark ? "bg-paper text-ink" : "bg-ink text-paper"} ${dark ? "border-paper" : "border-ink"}`}>
            FETCH MODELS
          </span>
          <span className="lbl-xs px-2 py-1.5 border-2 border-ink bg-signal text-ink">TEST CONNECTION</span>
          <span className={`lbl-xs px-2 py-1.5 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            SAVE PROVIDER
          </span>
        </div>
      </div>

      <p className="lbl-xs">ROLES</p>
      <div className="flex flex-wrap gap-2">
        <span className={`lbl-xs px-2 py-1.5 border-2 border-signal bg-signal text-ink`}>
          PLANNER: GLM-4.6
        </span>
        <span className={`lbl-xs px-2 py-1.5 border-2 border-signal bg-signal text-ink`}>
          VISION: GLM-4.6V
        </span>
        <span className={`lbl-xs px-2 py-1.5 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
          VOICE: NOT SET
        </span>
      </div>
    </Win>
  );
}

/* --------------------------- PERMISSIONS --------------------------- */

export function WpfPermissions({ dark }: DP) {
  return (
    <Win dark={dark} active="PERMISSIONS">
      <p className="lbl-xs">MODE</p>
      <div className="flex flex-wrap gap-2">
        <Chip dark={dark}>OBSERVE</Chip>
        <Chip dark={dark} active>ASSISTED</Chip>
        <Chip dark={dark}>AUTONOMOUS</Chip>
      </div>
      <p className="lbl-xs">CATEGORIES</p>
      <div className="grid grid-cols-2 sm:grid-cols-3 gap-2">
        <Toggle dark={dark} on label="SCREEN" />
        <Toggle dark={dark} on label="INPUT" />
        <Toggle dark={dark} on label="FILES" />
        <Toggle dark={dark} on label="BROWSER" />
        <Toggle dark={dark} on label="APPS" />
        <Toggle dark={dark} on={false} label="AUTONOMOUS EXTRA" />
      </div>
      <p className="lbl-xs">ACTIVITY LOG</p>
      <div className={`grid gap-[2px] ${dark ? "bg-paper/30" : "bg-ink"}`}>
        {[
          ["12:41", "UIA_CLICK 'TIMETABLE.PDF'", "ALLOWED"],
          ["12:41", "FILE_READ TIMETABLE.PDF", "ALLOWED"],
          ["12:42", "FILE_WRITE SUMMARY.TXT", "PENDING APPROVAL"],
          ["12:42", "UIA_SET_VALUE SEARCH BOX", "ALLOWED"],
        ].map(([t, a, r]) => (
          <div key={t + a} className={`flex items-center gap-2 border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <span className="lbl-xs opacity-60">{t}</span>
            <span className="lbl-xs flex-1 truncate">{a}</span>
            <span
              className={`lbl-xs px-1 border-2 ${bInk(dark)} ${r === "PENDING APPROVAL" ? "bg-alert text-ink border-ink" : dark ? "bg-ink" : "bg-paper"}`}
            >
              {r}
            </span>
          </div>
        ))}
      </div>
    </Win>
  );
}

/* ----------------------------- SETTINGS ---------------------------- */

export function WpfSettings({ dark }: DP) {
  return (
    <Win dark={dark} active="SETTINGS">
      <div className={`grid gap-[2px] sm:grid-cols-2 ${dark ? "bg-paper/30" : "bg-ink"}`}>
        {[
          ["THEME", dark ? "DARK" : "LIGHT"],
          ["START WITH WINDOWS", "OFF"],
          ["PUSH-TO-TALK VOICE", "OFF"],
          ["TEXT-TO-SPEECH REPLIES", "OFF"],
          ["SCREENSHOT SIZE", "1024 PX"],
          ["ACTIVITY LOG", "OFF"],
        ].map(([k, v]) => (
          <div key={k} className={`flex items-center justify-between gap-2 border-2 px-2 py-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <Lbl dark={dark}>{k}</Lbl>
            <span className={`lbl-xs px-1.5 py-0.5 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>{v}</span>
          </div>
        ))}
      </div>
      <div className="flex flex-wrap gap-2 items-center">
        <span className={`lbl-xs px-2 py-1.5 border-2 border-ink bg-alert text-ink font-bold`}>
          DELETE ALL DATA
        </span>
        <Lbl dark={dark} dim>HISTORY, TASKS, PREFERENCES. GONE IS GONE. KEYS ARE REMOVED IN CREDENTIAL MANAGER.</Lbl>
      </div>
    </Win>
  );
}

/* -------------------------- APPROVAL DIALOG ----------------------- */

export function WpfApproval({ dark }: DP) {
  return (
    <div className={`${b(dark)} mx-auto w-full max-w-[560px]`}>
      <div className="border-b-2 border-ink bg-alert text-ink px-4 py-2.5 flex items-center justify-between">
        <span className="dsp text-base">APPROVAL NEEDED</span>
        <StopIcon className="w-4 h-4" />
      </div>
      <div className="p-4 space-y-4">
        <p className="para">
          HALLOAGEN WANTS TO <span className="font-bold">OVERWRITE</span> THE FILE:
        </p>
        <div className={`border-2 px-3 py-2 font-mono text-xs ${bInk(dark)}`}>
          C:\USERS\ME\DOWNLOADS\SUMMARY.TXT
        </div>
        <p className="para">
          THIS REPLACES THE EXISTING FILE. THE OLD CONTENT IS LOST. THIS CANNOT BE UNDONE.
        </p>
        <div className="flex gap-2">
          <span className="lbl-xs px-4 py-2 border-2 border-ink bg-ink text-paper font-bold">ALLOW</span>
          <span className={`lbl-xs px-4 py-2 border-2 font-bold ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            DENY
          </span>
          <span className={`lbl-xs px-4 py-2 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"} ml-auto`}>
            ALWAYS ASK
          </span>
        </div>
      </div>
      <div className={`border-t-2 px-3 py-1.5 flex items-center justify-between ${bInk(dark)}`}>
        <Lbl dark={dark} dim>TASK: SAVE SUMMARY. STEP 4 OF 4.</Lbl>
        <Lbl dark={dark} dim>MODE: ASSISTED</Lbl>
      </div>
    </div>
  );
}

/* -------------------------- FLOATING MINI ------------------------- */

export function WpfFloating({ dark }: DP) {
  return (
    <div className="flex flex-col items-center gap-3">
      <div className={`${b(dark)} w-[300px]`}>
        <div className={`flex items-center justify-between border-b-2 px-2 py-1.5 ${bInk(dark)}`}>
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/brand/logo-mark.png" alt="" className="w-4 h-4" />
          <Lbl dark={dark} dim>MINI ASSISTANT</Lbl>
          <div className="flex gap-1">
            {[0, 1].map((i) => (
              <span key={i} className={`w-3 h-3 border-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`} />
            ))}
          </div>
        </div>
        <div className="p-2 space-y-2">
          <div className={`border-2 px-2 py-1.5 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
            <Lbl dark={dark} dim>DRAG ME ANYWHERE. ALWAYS ON TOP.</Lbl>
          </div>
          <div className="flex gap-2">
            <span className={`w-10 h-10 border-2 flex items-center justify-center ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
              <MicIcon className="w-5 h-5" />
            </span>
            <span className={`flex-1 border-2 px-2 py-2 ${bInk(dark)} ${dark ? "bg-ink" : "bg-paper"}`}>
              <Lbl dark={dark} dim>TYPE A TASK</Lbl>
            </span>
          </div>
          <div className="flex items-center gap-2">
            <span className="lbl-xs flex-1 border-2 border-ink bg-signal text-ink px-2 py-1.5">
              TASK RUNNING
            </span>
            <span className="w-11 h-9 border-2 border-ink bg-alert text-ink flex items-center justify-center">
              <StopIcon className="w-4 h-4" />
            </span>
          </div>
        </div>
      </div>
      <p className="lbl-xs opacity-70 flex items-center gap-1.5">
        SMALL BOX. MIC AND STOP. NOTHING ELSE. <ArrowUpRight className="w-3 h-3" />
      </p>
    </div>
  );
}
