import type { Metadata } from "next";
import Link from "next/link";
import { ArrowUpRight, GithubIcon } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "About",
  description: "Halloagen is built by Sarthak. Open source, MIT license, browser-local history.",
};

const GITHUB = "https://github.com/uutkarssh/Halloagen";

export default function AboutPage() {
  return (
    <>
      <PageHead
        index="(03) ABOUT"
        kicker="ONE DEVELOPER. ONE TOOL. NO COMPANY IN THE MIDDLE."
        title={<>BUILT BY<br />SARTHAK.</>}
        note="OPEN SOURCE. MIT LICENSE."
      />

      <section className="bgrid lg:grid-cols-[34fr_38fr_28fr]">
        {/* STORY */}
        <div className="cell px-5 py-6 sm:px-8 sm:py-8 flex flex-col gap-4">
          <h2 className="dsp dsp-sm">THE STORY.</h2>
          <p className="para">
            HALLOAGEN STARTED AS A WINDOWS ASSISTANT THAT ACTS ON YOUR PC. IN 2026 IT GREW A SECOND FACE: A VOICE
            STUDIO YOU USE FROM ANY PHONE.
          </p>
          <p className="para">
            THE VOICE TOOL RUNS ON VOICESTUDIO — AN OPEN-SOURCE, SELF-HOSTABLE VOICE STUDIO — WITH ITS DEFAULT
            OMNIVOICE ENGINE, ON A SMALL SELF-HOSTED BOX. SPEAK, DESIGN AND CLONE, WITH AN ENGINE CARD THAT TELLS
            THE TRUTH ABOUT WHAT IS RUNNING.
          </p>
          <p className="para">NO SUBSCRIPTION. NO TELEMETRY. HISTORY THAT NEVER LEAVES YOUR BROWSER. THE CODE IS PUBLIC.</p>
        </div>

        {/* DARK LOGO TILE */}
        <div className="cell bg-ink flex items-center justify-center px-5 py-10">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/brand/logo-dark.png" alt="Halloagen dark logo" className="w-full max-w-[300px] h-auto" />
        </div>

        {/* GITHUB */}
        <a href={GITHUB} target="_blank" rel="noopener noreferrer" className="cell bg-signal px-5 py-6 flex flex-col justify-between gap-6 hover:bg-alert">
          <GithubIcon className="w-10 h-10" />
          <div>
            <h2 className="dsp dsp-sm">THE CODE.</h2>
            <p className="para mt-2">EVERY LINE, EVERY RELEASE, EVERY ISSUE. PUBLIC.</p>
            <p className="lbl-sm mt-3 flex items-center gap-2">
              GITHUB.COM/UUTKARSSH/HALLOAGEN <ArrowUpRight className="w-4 h-4" />
            </p>
          </div>
        </a>
      </section>

      <section className="bgrid sm:grid-cols-3">
        {[
          ["LICENSE", "MIT. USE IT, CHANGE IT, SHIP IT."],
          ["CONTRIBUTIONS", "ISSUES AND PULL REQUESTS ARE OPEN. READ THE DOCS FIRST."],
          ["THE ENGINE", "VOICESTUDIO (AGPL-3.0) + OMNIVOICE WEIGHTS (CC-BY-NC, NON-COMMERCIAL). SEE THE DOCS."],
        ].map(([t, d], i) => (
          <Link key={t} href={i === 1 ? "/docs" : "/#speak"} className="cell px-5 py-6 flex flex-col gap-3 hover:bg-signal">
            <p className="dsp dsp-sm">{t}</p>
            <p className="para flex-1">{d}</p>
            <ArrowUpRight className="w-5 h-5" />
          </Link>
        ))}
      </section>
    </>
  );
}
