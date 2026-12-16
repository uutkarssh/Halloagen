import Link from "next/link";
import { ArrowUpRight, ArrowRight, ArrowDown, Asterisk, Globe, Plus, SquareDot } from "@/components/icons";
import { Accordion, AccordionPara } from "@/components/Accordion";
import Marquee from "@/components/Marquee";
import { HeroMockup, ChatMockup, VisionMockup, FilesMockup } from "@/components/app-mockups";

export default function HomePage() {
  return (
    <>
      {/* 1 — HERO */}
      <section className="bgrid lg:grid-cols-[7fr_5fr]">
        <div className="cell px-5 py-8 sm:px-8 sm:py-10 flex flex-col justify-center gap-8">
          <h1 className="dsp dsp-xl">
            YOUR PC.<br />
            YOUR WORDS.<br />
            DONE.
          </h1>

          <div className="flex items-center gap-3">
            <span className="w-4 h-4 bg-signal border-2 border-ink flex-none" />
            <p className="lbl">CHAT. CLICK. TYPE. FILES. DONE.</p>
          </div>

          <div>
            <Link href="/download" className="btn">
              <span>DOWNLOAD FOR WINDOWS</span>
              <ArrowUpRight className="w-4 h-4" />
            </Link>
          </div>
        </div>

        <div className="bgrid grid-rows-[auto_1fr]">
          <div className="cell px-5 py-4 flex flex-col sm:flex-row sm:items-center gap-4 justify-between">
            <p className="para max-w-[24rem]">
              AN AI ASSISTANT THAT USES YOUR WINDOWS PC FOR YOU. BRING YOUR OWN MODEL AND KEY.
            </p>
            <div className="flex gap-2 flex-none">
              <span className="w-11 h-11 border-2 border-ink bg-paper flex items-center justify-center">
                <Plus className="w-6 h-6" />
              </span>
              <span className="w-11 h-11 bg-alert flex items-center justify-center">
                <Globe className="w-6 h-6 text-ink" />
              </span>
            </div>
          </div>
          <div className="cell p-4 sm:p-5">
            <HeroMockup />
          </div>
        </div>
      </section>

      {/* 2 — STRIP ROW */}
      <section className="bgrid lg:grid-cols-[110px_1fr_380px]">
        <div className="cell hidden lg:flex items-center justify-center py-3">
          <span className="vlabel">(2026)</span>
        </div>
        <div className="cell px-5 py-4 lg:py-5 flex items-center justify-between gap-4">
          <p className="lbl lg:dsp lg:dsp-sm">NO CLOUD. NO TRACKING. YOUR KEYS.</p>
          <ArrowRight className="w-14 h-9 sm:w-20 h-11 flex-none hidden sm:block" />
        </div>
        <div className="cell bg-signal px-5 py-4 lg:py-5 flex items-center justify-between gap-3">
          <p className="lbl lg:dsp lg:dsp-sm">AVAILABLE FOR WINDOWS 10 / 11</p>
          <SquareDot className="w-4 h-4 flex-none" />
        </div>
      </section>

      <Marquee />

      {/* 3 — WHAT IT DOES */}
      <section className="bgrid lg:grid-cols-[24fr_76fr]">
        <aside className="cell px-5 py-8 flex flex-col justify-between gap-8">
          <h2 className="dsp dsp-md">WHAT<br />IT<br />DOES</h2>
          <div className="flex items-end justify-between gap-4">
            <p className="lbl-sm max-w-[8rem]">THREE JOBS. DONE WELL.</p>
            <ArrowDown className="w-5 h-7 flex-none" />
          </div>
          <Link href="/features" className="ulink lbl-sm underline underline-offset-4">
            SEE ALL FEATURES <ArrowUpRight className="w-4 h-4" />
          </Link>
        </aside>

        <div className="bgrid">
          {/* 01 */}
          <div className="bgrid lg:grid-cols-[24fr_30fr_46fr]">
            <div className="cell flex items-center px-5 py-6">
              <span className="dsp dsp-num">01</span>
            </div>
            <div className="cell px-5 py-6 lg:py-8 flex flex-col justify-center gap-3">
              <h3 className="dsp dsp-sm">CHAT THAT ACTS</h3>
              <p className="para">ASK IN PLAIN WORDS. WATCH EVERY STEP. PAUSE, RESUME OR STOP.</p>
              <p className="lbl-xs opacity-70">TAGS: CHAT / MULTI-STEP TASKS</p>
            </div>
            <div className="cell p-4 sm:p-5">
              <ChatMockup />
            </div>
          </div>

          {/* 02 — RED ROW */}
          <div className="bgrid lg:grid-cols-[24fr_30fr_46fr]">
            <div className="cell bg-alert flex items-center px-5 py-6">
              <span className="dsp dsp-num">02</span>
            </div>
            <div className="cell bg-alert px-5 py-6 lg:py-8 flex flex-col justify-center gap-3">
              <h3 className="dsp dsp-sm">SEES YOUR SCREEN</h3>
              <p className="para">UI AUTOMATION READS CONTROLS BY NAME. VISION READS PIXELS ON DEMAND.</p>
              <p className="lbl-xs opacity-80">TAGS: UI AUTOMATION / VISION MODEL</p>
            </div>
            <div className="cell bg-alert p-4 sm:p-5">
              <VisionMockup />
            </div>
          </div>

          {/* 03 */}
          <div className="bgrid lg:grid-cols-[24fr_30fr_46fr]">
            <div className="cell flex items-center px-5 py-6">
              <span className="dsp dsp-num">03</span>
            </div>
            <div className="cell px-5 py-6 lg:py-8 flex flex-col justify-center gap-3">
              <h3 className="dsp dsp-sm">WORKS WITH FILES AND APPS</h3>
              <p className="para">SEARCH, READ, CREATE AND MOVE FILES. LAUNCH APPS. OPEN SITES.</p>
              <p className="lbl-xs opacity-70">TAGS: FILES / APPS / BROWSER</p>
            </div>
            <div className="cell p-4 sm:p-5">
              <FilesMockup />
            </div>
          </div>
        </div>
      </section>

      {/* 4 — SPLIT BLOCK */}
      <section className="bgrid lg:grid-cols-[18fr_30fr_6fr_46fr]">
        <div className="cell bg-signal flex items-center justify-center px-4 py-10 lg:py-6">
          <Asterisk className="w-20 h-20 sm:w-24 sm:h-24" />
        </div>

        <div className="cell px-5 py-8 sm:px-8 flex flex-col justify-center gap-5">
          <h2 className="dsp dsp-md">BUILT TO ACT.</h2>
          <p className="para max-w-[30rem]">
            NO CLOUD. NO TRACKING. YOUR KEYS STAY IN WINDOWS CREDENTIAL MANAGER. THE APP RUNS LOCAL. THE MODEL DOES THE THINKING.
          </p>
          <Link href="/docs" className="btn self-start">
            <span>READ THE DOCS</span>
            <ArrowUpRight className="w-4 h-4" />
          </Link>
        </div>

        <div className="cell hidden lg:flex items-center justify-center">
          <span className="vlabel">FEATURES</span>
        </div>

        <div className="cell p-2 sm:p-3">
          <Accordion
            items={[
              {
                num: "01",
                title: "MODELS",
                content: <AccordionPara lines={["NINE PROVIDERS. ONE KEY EACH.", "Z.AI (GLM), OPENAI, ANTHROPIC, GEMINI, DEEPSEEK, OPENROUTER, OLLAMA, LM STUDIO, OR ANY CUSTOM OPENAI-COMPATIBLE ENDPOINT."]} />,
              },
              {
                num: "02",
                title: "MODES",
                content: <AccordionPara lines={["OBSERVE LOOKS AND ANSWERS ONLY.", "ASSISTED ASKS BEFORE RISKY STEPS.", "AUTONOMOUS RUNS LOW-RISK FLOWS. DESTRUCTIVE ACTIONS ALWAYS ASK."]} />,
              },
              {
                num: "03",
                title: "SAFETY",
                content: <AccordionPara lines={["EVERY TOOL CALL PASSES A PERMISSION GATE.", "ONE STOP BUTTON. ONE HOTKEY: CTRL+ALT+SHIFT+X.", "TEXT FOUND IN FILES AND WEB PAGES IS TREATED AS UNTRUSTED DATA."]} />,
              },
              {
                num: "04",
                title: "VOICE",
                content: <AccordionPara lines={["PUSH-TO-TALK AND OFFLINE TEXT-TO-SPEECH. BOTH OPTIONAL.", "MICROPHONE OFF BY DEFAULT. EXPERIMENTAL."]} />,
              },
            ]}
          />
        </div>
      </section>
    </>
  );
}
