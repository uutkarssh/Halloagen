import Link from "next/link";
import { ArrowUpRight, ArrowRight, Asterisk, Plus, Globe, SquareDot, CheckIcon } from "@/components/icons";
import Marquee from "@/components/Marquee";
import VoiceStudio from "@/components/voice/VoiceStudio";
import EngineStatusLive from "@/components/voice/EngineStatusLive";

export default function HomePage() {
  return (
    <>
      {/* 1 — HERO */}
      <section className="bgrid lg:grid-cols-[7fr_5fr]">
        <div className="cell px-5 py-8 sm:px-8 sm:py-10 flex flex-col justify-center gap-8">
          <h1 className="dsp dsp-xl">
            YOUR TEXT.<br />
            YOUR VOICE.<br />
            SPOKEN.
          </h1>

          <div className="flex items-center gap-3">
            <span className="w-4 h-4 bg-signal border-2 border-ink flex-none" />
            <p className="lbl">SPEAK IT. DESIGN IT. CLONE IT. DONE.</p>
          </div>

          <div>
            <Link href="#speak" className="btn">
              <span>OPEN THE STUDIO</span>
              <ArrowUpRight className="w-4 h-4" />
            </Link>
          </div>
        </div>

        <div className="bgrid grid-rows-[auto_1fr]">
          <div className="cell px-5 py-4 flex flex-col sm:flex-row sm:items-center gap-4 justify-between">
            <p className="para max-w-[24rem]">
              A VOICE TOOL POWERED BY VOICESTUDIO — OMNIVOICE ENGINE. 600+ LANGUAGES, VOICE DESIGN FROM PLAIN WORDS, TRUE-TO-LIFE CLONING.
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
            <EngineStatusLive />
          </div>
        </div>
      </section>

      {/* 2 — STRIP ROW */}
      <section className="bgrid lg:grid-cols-[110px_1fr_380px]">
        <div className="cell hidden lg:flex items-center justify-center py-3">
          <span className="vlabel">(2026)</span>
        </div>
        <div className="cell px-5 py-4 lg:py-5 flex items-center justify-between gap-4">
          <p className="lbl lg:dsp lg:dsp-sm">TEXT IN. WAV OUT. HISTORY STAYS IN YOUR BROWSER.</p>
          <ArrowRight className="w-14 h-9 sm:w-20 h-11 flex-none hidden sm:block" />
        </div>
        <div className="cell bg-signal px-5 py-4 lg:py-5 flex items-center justify-between gap-3">
          <p className="lbl lg:dsp lg:dsp-sm">600+ LANGUAGES · SPEAK · DESIGN · CLONE</p>
          <SquareDot className="w-4 h-4 flex-none" />
        </div>
      </section>

      <Marquee />

      {/* 3 — THE STUDIO */}
      <section className="bgrid">
        <div className="cell bg-ink text-paper px-5 py-4 flex items-center justify-between gap-4">
          <p className="dsp dsp-sm">THE STUDIO.</p>
          <p className="lbl-sm opacity-80">FOUR TOOLS. ONE BOX. NO KEYS SEEN BY YOUR BROWSER.</p>
        </div>
        <div className="cell p-0 sm:p-0">
          <VoiceStudio />
        </div>
      </section>

      {/* 4 — BOTTOM INFO BAND */}
      <section className="bgrid lg:grid-cols-[18fr_30fr_6fr_46fr]">
        <div className="cell bg-signal flex items-center justify-center px-4 py-10 lg:py-6">
          <Asterisk className="w-20 h-20 sm:w-24 sm:h-24" />
        </div>

        <div className="cell px-5 py-8 sm:px-8 flex flex-col justify-center gap-5">
          <h2 className="dsp dsp-md">BUILT TO BE HONEST.</h2>
          <p className="para max-w-[30rem]">
            NO FAKE BARS. THE ENGINE STATUS CARD SHOWS THE REAL MODEL, THE REAL CHIP, THE REAL SPEED. WHEN THE
            ENGINE SLEEPS, THE SITE SAYS SO — AND KEEPS CHECKING EVERY 20 SECONDS.
          </p>
          <Link href="/docs" className="btn self-start">
            <span>READ THE DOCS</span>
            <ArrowUpRight className="w-4 h-4" />
          </Link>
        </div>

        <div className="cell hidden lg:flex items-center justify-center">
          <span className="vlabel">HOW IT WORKS</span>
        </div>

        <div className="cell p-2 sm:p-3">
          <ul className="flex flex-col divide-y-2 divide-ink border-2 border-ink">
            {[
              ["01 · SPEAK", "TYPE TEXT. PICK A LANGUAGE. PRESS SPEAK IT. GET A WAV."],
              ["02 · DESIGN", "DESCRIBE A VOICE IN PLAIN WORDS. NO REFERENCE CLIP NEEDED."],
              ["03 · CLONE", "UPLOAD OR RECORD A CLIP. MODE A STEERS STYLE. MODE B IS TRUEST."],
              ["04 · HISTORY", "THE LAST 10 GENERATIONS, KEPT IN THIS BROWSER ONLY."],
            ].map(([t, d]) => (
              <li key={t} className="px-5 py-4 flex items-baseline gap-4">
                <span className="lbl flex items-center gap-2 flex-none">
                  <CheckIcon className="w-4 h-4" aria-hidden="true" />
                  {t}
                </span>
                <span className="lbl-xs opacity-80">{d}</span>
              </li>
            ))}
          </ul>
        </div>
      </section>
    </>
  );
}
