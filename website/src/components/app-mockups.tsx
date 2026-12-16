import { CheckIcon, MicIcon, StopIcon, Asterisk, ArrowUpRight } from "@/components/icons";

/* ------------------------------------------------------------------ */
/* Shared window chrome for the WPF app mockups (light theme look).    */

function TitleBar() {
  return (
    <div className="flex items-center gap-2 border-b-2 border-ink px-2 py-1.5">
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/brand/logo-mark.png" alt="" className="w-5 h-5" />
      <span className="dsp text-sm tracking-wide">HALLOAGEN</span>
      <div className="ml-auto flex gap-1">
        {[0, 1, 2].map((i) => (
          <span key={i} className="w-3.5 h-3.5 border-2 border-ink bg-paper" />
        ))}
      </div>
    </div>
  );
}

function Chip({ active, children, dark }: { active?: boolean; children: React.ReactNode; dark?: boolean }) {
  return (
    <span
      className={`lbl-xs px-1.5 py-1 border-2 ${
        dark ? "border-paper" : "border-ink"
      } ${active ? (dark ? "bg-signal text-ink border-signal" : "bg-signal") : dark ? "bg-ink text-paper" : "bg-paper"}`}
    >
      {children}
    </span>
  );
}

function StepRow({ n, label, state }: { n: string; label: string; state: "DONE" | "RUNNING" | "QUEUED" }) {
  const box =
    state === "DONE" ? "bg-ink text-paper" : state === "RUNNING" ? "bg-signal text-ink" : "bg-paper text-ink";
  return (
    <div className="flex items-center gap-2">
      <span className={`w-4 h-4 border-2 border-ink flex items-center justify-center ${box}`}>
        {state === "DONE" && <CheckIcon className="w-3 h-3" />}
      </span>
      <span className="lbl-xs flex-1 truncate">
        {n} {label}
      </span>
      <span className={`lbl-xs px-1 border-2 border-ink ${state === "RUNNING" ? "bg-signal" : "bg-paper"}`}>
        {state}
      </span>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* HERO mockup: the app HOME screen (chat) as the big "screenshot".    */

export function HeroMockup() {
  return (
    <div className="border-2 border-ink bg-paper h-full flex flex-col">
      <TitleBar />
      <div className="p-3 space-y-3 flex-1 flex flex-col justify-center">
        {/* mode + model chips */}
        <div className="flex flex-wrap gap-1.5">
          <Chip>OBSERVE</Chip>
          <Chip active>ASSISTED</Chip>
          <Chip>AUTONOMOUS</Chip>
          <span className="ml-auto lbl-xs px-1.5 py-1 border-2 border-ink bg-ink text-paper">
            GLM-4.6
          </span>
        </div>

        {/* user message */}
        <div className="border-2 border-ink p-2">
          <p className="lbl-xs">
            OPEN MY DOWNLOADS FOLDER, FIND THE PDF WITH MY SCHOOL TIMETABLE, SUMMARIZE IT AND SAVE THE SUMMARY.
          </p>
        </div>

        {/* plan */}
        <div className="border-2 border-ink p-2 space-y-1.5">
          <p className="lbl-xs mb-1">TASK RUNNING. 2 OF 4 STEPS DONE.</p>
          <StepRow n="01" label="OPEN DOWNLOADS FOLDER" state="DONE" />
          <StepRow n="02" label="FIND TIMETABLE.PDF" state="DONE" />
          <StepRow n="03" label="READ PDF. SUMMARIZE." state="RUNNING" />
          <StepRow n="04" label="SAVE SUMMARY.TXT" state="QUEUED" />
        </div>

        {/* input row */}
        <div className="flex gap-2 mt-auto">
          <div className="flex-1 border-2 border-ink px-2 py-2">
            <p className="lbl-xs opacity-60">TYPE OR SPEAK YOUR TASK</p>
          </div>
          <span className="w-8 h-8 border-2 border-ink bg-paper flex items-center justify-center">
            <MicIcon className="w-4 h-4" />
          </span>
          <span className="w-12 h-8 border-2 border-ink bg-ink text-paper flex items-center justify-center lbl-xs">
            SEND
          </span>
        </div>

        {/* status bar + STOP */}
        <div className="flex items-center gap-2">
          <span className="lbl-xs flex-1 border-2 border-ink px-1.5 py-1 bg-paper truncate">
            AUTOMATION IS ACTIVE
          </span>
          <span className="flex items-center gap-1.5 bg-alert text-ink border-2 border-ink px-2 py-1">
            <StopIcon className="w-3.5 h-3.5" />
            <span className="lbl-xs font-bold">STOP</span>
          </span>
        </div>
      </div>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* WHAT IT DOES 01: chat that acts.                                    */

export function ChatMockup() {
  return (
    <div className="border-2 border-ink bg-paper">
      <TitleBar />
      <div className="p-3 space-y-2.5">
        <div className="flex gap-1.5 flex-wrap">
          <Chip>OBSERVE</Chip>
          <Chip active>ASSISTED</Chip>
          <Chip>AUTONOMOUS</Chip>
        </div>
        <div className="border-2 border-ink p-2">
          <p className="lbl-xs">"CLEAN MY DESKTOP. MOVE ALL SCREENSHOTS INTO ONE FOLDER."</p>
        </div>
        <div className="border-2 border-ink p-2 space-y-1.5">
          <StepRow n="01" label="LIST DESKTOP FILES" state="DONE" />
          <StepRow n="02" label="MOVE 14 SCREENSHOTS" state="RUNNING" />
          <StepRow n="03" label="REPORT RESULT" state="QUEUED" />
        </div>
        <div className="flex gap-2 items-center">
          <span className="lbl-xs flex-1 border-2 border-ink px-1.5 py-1">PAUSE / RESUME</span>
          <span className="bg-alert text-ink border-2 border-ink px-2 py-1 lbl-xs font-bold">STOP</span>
        </div>
      </div>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* WHAT IT DOES 02: sees your screen (UIA + vision).                   */

export function VisionMockup() {
  return (
    <div className="border-2 border-ink bg-paper">
      <TitleBar />
      <div className="p-3 space-y-2.5">
        {/* fake screen */}
        <div className="border-2 border-ink bg-ink p-2 space-y-2">
          <div className="flex gap-2">
            <span className="w-1/3 h-4 border-2 border-paper" />
            <span className="w-1/3 h-4 border-2 border-paper" />
            <span className="w-1/4 h-4 border-2 border-signal bg-signal/20" />
          </div>
          <div className="flex gap-2">
            <span className="w-1/2 h-8 border-2 border-paper" />
            <span className="w-1/3 h-8 border-2 border-signal bg-signal/20" />
          </div>
          <div className="flex gap-2">
            <span className="w-1/4 h-5 border-2 border-paper" />
            <span className="w-1/3 h-5 border-2 border-paper" />
          </div>
        </div>
        <p className="lbl-xs flex items-center gap-1.5">
          <Asterisk className="w-3 h-3 flex-none" />
          ON-DEMAND SCREENSHOT. UI AUTOMATION FINDS THE CONTROL.
        </p>
        <div className="border-2 border-ink p-2 space-y-1">
          <p className="lbl-xs">UIA: "OPEN TIMETABLE.PDF" BUTTON FOUND.</p>
          <p className="lbl-xs">VISION MODEL READS THE SCREEN WHEN ASKED.</p>
        </div>
      </div>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* WHAT IT DOES 03: files and apps.                                    */

export function FilesMockup() {
  return (
    <div className="border-2 border-ink bg-paper">
      <TitleBar />
      <div className="p-3 space-y-2.5">
        <p className="lbl-xs">C:\USERS\ME\DOWNLOADS</p>
        <div className="border-2 border-ink divide-y-2 divide-ink">
          <FileRow name="TIMETABLE.PDF" tag="READ" />
          <FileRow name="SUMMARY.TXT" tag="NEW" yellow />
          <FileRow name="HOMEWORK.DOCX" tag="" />
          <FileRow name="NOTES.MD" tag="" />
        </div>
        <div className="flex gap-2">
          <span className="lbl-xs flex-1 border-2 border-ink px-1.5 py-1">3 FILES READ. 1 CREATED.</span>
          <span className="w-7 h-7 border-2 border-ink bg-ink text-paper flex items-center justify-center">
            <ArrowUpRight className="w-3.5 h-3.5" />
          </span>
        </div>
      </div>
    </div>
  );
}

function FileRow({ name, tag, yellow }: { name: string; tag: string; yellow?: boolean }) {
  return (
    <div className="flex items-center gap-2 px-1.5 py-1">
      <span className="w-3 h-3 border-2 border-ink bg-paper" />
      <span className="lbl-xs flex-1 truncate">{name}</span>
      {tag && (
        <span className={`lbl-xs px-1 border-2 border-ink ${yellow ? "bg-signal" : "bg-paper"}`}>{tag}</span>
      )}
    </div>
  );
}
