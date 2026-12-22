import type { Metadata } from "next";
import Link from "next/link";
import { ArrowUpRight, Asterisk } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "Docs",
  description:
    "How the Halloagen voice tool works: the four studio tools, engine settings, languages, cloning consent, privacy, limits and the VPS sleep behavior.",
};

const SECTIONS = [
  { id: "quick-start", label: "QUICK START" },
  { id: "studio", label: "THE STUDIO" },
  { id: "settings", label: "SETTINGS" },
  { id: "languages", label: "LANGUAGES" },
  { id: "cloning", label: "CLONING + CONSENT" },
  { id: "engine", label: "THE ENGINE" },
  { id: "sleep", label: "VPS SLEEP" },
  { id: "privacy", label: "PRIVACY" },
  { id: "limits", label: "LIMITS" },
  { id: "self-hosting", label: "SELF-HOSTING" },
];

export default function DocsPage() {
  return (
    <>
      <PageHead
        index="(02) DOCS"
        kicker="EVERYTHING THE STUDIO DOES — AND WHAT IT DOES NOT."
        title={<>THE<br />DOCS.</>}
        note="A VOICE TOOL, POWERED BY VOICESTUDIO (OMNIVOICE)."
      />

      <section className="bgrid lg:grid-cols-[240px_1fr]">
        {/* SIDE NAV */}
        <nav className="cell px-5 py-6 flex flex-col gap-1 lg:sticky top-6 self-start" aria-label="Docs sections">
          {SECTIONS.map((s, i) => (
            <a key={s.id} href={`#${s.id}`} className="lbl-sm px-2 py-2 hover:bg-signal">
              {String(i + 1).padStart(2, "0")} · {s.label}
            </a>
          ))}
        </nav>

        <div className="cell px-5 py-6 sm:px-8 sm:py-10 flex flex-col gap-12">
          <Block id="quick-start" title="QUICK START.">
            <P>
              OPEN THE STUDIO ON THE HOME PAGE. TYPE TEXT. PRESS SPEAK IT. AFTER A CPU-SLOW WAIT YOU GET A WAV —
              PLAY IT, DOWNLOAD IT, AND IT LANDS IN HISTORY ON THIS DEVICE.
            </P>
            <P>
              NO ACCOUNT. NO API KEY IN YOUR BROWSER. THE ENGINE RUNS ON THE SITE OWNER&apos;S HOST AND THIS
              WEBSITE&apos;S SERVER TALKS TO IT FOR YOU.
            </P>
          </Block>

          <Block id="studio" title="THE STUDIO.">
            <P>FOUR TOOLS, REACHED WITH THE TABS OR THE DEEP LINKS #SPEAK #DESIGN #CLONE #HISTORY.</P>
            <ul className="flex flex-col gap-3 para">
              <li>
                <b>SPEAK.</b> TEXT-TO-SPEECH. UP TO 1000 CHARACTERS, LANGUAGE SELECTOR, CHARACTER COUNTER, WAV
                OUTPUT. THE ENGINE AUTO-DETECTS THE LANGUAGE.
              </li>
              <li>
                <b>DESIGN.</b> DESCRIBE A VOICE WITH ATTRIBUTES — GENDER, AGE, PITCH, WHISPER, ACCENT — AND OMNIVOICE
                GENERATES IT, NO REFERENCE CLIP NEEDED. SIX ONE-TAP PRESETS INCLUDED.
              </li>
              <li>
                <b>CLONE.</b> UPLOAD OR RECORD UP TO 30 SECONDS OF A VOICE YOU OWN. MODE A (CONTROLLABLE) USES THE
                REFERENCE PLUS OPTIONAL ATTRIBUTE TAGS. MODE B (ULTIMATE) ADDS THE CLIP&apos;S EXACT TRANSCRIPT FOR
                THE TRUEST LIKENESS — KEEP THE CLIP UNDER 20 SECONDS IN THAT MODE.
              </li>
              <li>
                <b>HISTORY.</b> THE LAST 10 GENERATIONS — TEXT, SETTINGS AND AUDIO — KEPT IN THIS BROWSER ONLY,
                WITH PLAY AND DOWNLOAD.
              </li>
            </ul>
          </Block>

          <Block id="settings" title="SETTINGS.">
            <P>
              SEED, GUIDANCE VALUE AND INFERENCE STEPS LIVE IN THE SETTINGS PANEL AT THE BOTTOM OF THE STUDIO AND
              APPLY TO EVERY TAB.
            </P>
            <ul className="flex flex-col gap-3 para">
              <li><b>SEED.</b> SAME SEED + SAME TEXT = THE SAME VOICE. LEAVE ON RANDOM TO EXPLORE.</li>
              <li><b>GUIDANCE VALUE.</b> DEFAULT 2.0. HOW STRICTLY THE MODEL FOLLOWS THE TEXT. RANGE 1.0 – 3.0.</li>
              <li>
                <b>INFERENCE STEPS.</b> DEFAULT 10. LOWER IS FASTER ON CPU, HIGHER IS SMOOTHER. RANGE 1 – 30.
              </li>
            </ul>
          </Block>

          <Block id="languages" title="LANGUAGES.">
            <P>
              OMNIVOICE SPEAKS 600+ LANGUAGES — ENGLISH, HINDI, ARABIC, CHINESE, JAPANESE, SPANISH, FRENCH, GERMAN
              AND MORE — WITH NO LANGUAGE TAG NEEDED. THE SELECTOR IS A HINT FOR YOUR EARS; THE ENGINE AUTO-DETECTS
              THE TEXT.
            </P>
            <P>
              NOTE: THE DEPLOYED ENGINE RUNS OMNIVOICE THROUGH VOICESTUDIO (24 KHZ OUTPUT). THE ENGINE CARD IN THE
              HERO ALWAYS SHOWS WHICH MODEL IS ACTUALLY RUNNING — IF THE OWNER SWITCHES MODELS, THE CARD FOLLOWS.
            </P>
          </Block>

          <Block id="cloning" title="CLONING + CONSENT.">
            <P>
              CLONING REQUIRES A TICKED BOX: “I OWN THIS VOICE OR HAVE PERMISSION TO USE IT.” NO CONSENT, NO
              GENERATION — THE BUTTON STAYS OFF AND THE SERVER REJECTS THE REQUEST TOO.
            </P>
            <P>
              IMPERSONATION, FRAUD AND DISINFORMATION ARE FORBIDDEN. RECORD ONLY VOICES YOU HAVE THE RIGHT TO USE,
              AND SAY TRUE THINGS WITH THEM.
            </P>
            <P>
              MODE A (CONTROLLABLE) NEEDS AN ENGINE THAT SUPPORTS TRANSCRIPT-FREE CLONING. IF THE ENGINE
              REFUSES, THE STUDIO SAYS SO AND OFFERS TO SWITCH TO MODE B — THAT IS AN ENGINE CAPABILITY, NOT A
              BUG.
            </P>
          </Block>

          <Block id="engine" title="THE ENGINE.">
            <P>
              GENERATION RUNS ON THE OWNER&apos;S SELF-HOSTED VOICESTUDIO BACKEND WITH ITS DEFAULT OMNIVOICE ENGINE — A
              4-VCPU, 8 GB, CPU-ONLY HOST. CPU RENDERS ARE SLOW AND HONEST: A SHORT SENTENCE CAN TAKE TENS OF
              SECONDS; A PARAGRAPH CAN TAKE MINUTES. THE FIRST GENERATION AFTER A RESTART ALSO DOWNLOADS AND LOADS
              THE MODEL WEIGHTS (~2.4 GB), WHICH CAN OUTLAST THE SITE&apos;S WAIT — IF IT FAILS, RETRY A MINUTE LATER.
            </P>
            <P>
              LONG TEXTS CAN TAKE A COUPLE OF MINUTES. THE GENERATE BUTTON SHOWS AN HONEST ELAPSED CLOCK WHILE YOU
              WAIT. NOTHING IS FAKED.
            </P>
          </Block>

          <Block id="sleep" title="VPS SLEEP.">
            <P>
              THE ENGINE HOST AUTO-PAUSES AFTER 30 MINUTES OF IDLE, SO IT IS OFTEN ASLEEP. THE STUDIO CHECKS ITS
              STATUS AND, WHEN IT IS DOWN, SHOWS A BANNER: “VOICE ENGINE IS ASLEEP. ASK THE OWNER TO RESUME IT.”
              GENERATE BUTTONS TURN OFF.
            </P>
            <P>
              WHILE THE BANNER IS UP THE STUDIO RE-CHECKS EVERY 20 SECONDS AND ALSO HAS A RETRY BUTTON. THE
              MOMENT THE ENGINE ANSWERS, THE BANNER GOES AWAY AND THE BUTTONS COME BACK.
            </P>
          </Block>

          <Block id="privacy" title="PRIVACY.">
            <P>
              YOUR TEXT AND REFERENCE CLIPS GO TO THE SERVER ONLY TO BE FORWARDED TO THE ENGINE AND COME BACK AS
              AUDIO. NOTHING IS LOGGED OR STORED SERVER-SIDE. HISTORY, SETTINGS AND AUDIO LIVE IN YOUR BROWSER
              (LOCALSTORAGE + INDEXEDDB) — CLEAR THEM FROM THE HISTORY TAB ANY TIME.
            </P>
            <P>THE ENGINE&apos;S API KEY AND URL NEVER REACH THE BROWSER — THEY ARE SERVER-ENVIRONMENT ONLY.</P>
          </Block>

          <Block id="limits" title="LIMITS.">
            <ul className="flex flex-col gap-3 para">
              <li>TEXT: UP TO 1000 CHARACTERS PER GENERATION.</li>
              <li>REFERENCE CLIPS: WAV / MP3 / M4A, UP TO 30 SECONDS (UP TO 20 WITH A TRANSCRIPT), UP TO 10 MB.</li>
              <li>GENERATIONS: 10 PER MINUTE PER IP.</li>
              <li>HISTORY: THE LAST 10 GENERATIONS.</li>
              <li>ONE GENERATION AT A TIME — THE ENGINE IS SINGLE-SLOT.</li>
            </ul>
          </Block>

          <Block id="self-hosting" title="SELF-HOSTING.">
            <P>
              THE SITE IS A NEXT.JS APP WITH FOUR SERVER ROUTES (TTS, DESIGN, CLONE, HEALTH) THAT PROXY TO A
              VOICESTUDIO BACKEND. ALL ENGINE CALLS LIVE IN ONE FILE (SRC/SERVER/VOICEENGINE.TS), SO SWITCHING TO A
              GPU HOST OR A DIFFERENT ENGINE TOUCHES NOTHING ELSE.
            </P>
            <P>
              SET VOICESTUDIO_API_URL AND VOICESTUDIO_API_KEY (AND OPTIONALLY INSTABOX_API_KEY,
              INSTABOX_MACHINE_ID) IN .ENV — SEE .ENV.EXAMPLE. THEN: NPM INSTALL, NPM RUN BUILD, NPM START.
            </P>
          </Block>
        </div>
      </section>

      <section className="bgrid lg:grid-cols-[18fr_30fr_6fr_46fr]">
        <div className="cell bg-signal flex items-center justify-center px-4 py-10 lg:py-6">
          <Asterisk className="w-20 h-20 sm:w-24 sm:h-24" />
        </div>
        <div className="cell px-5 py-8 sm:px-8 flex flex-col justify-center gap-5">
          <h2 className="dsp dsp-md">STILL CURIOUS?</h2>
          <p className="para max-w-[30rem]">
            THE STUDIO IS OPEN RIGHT NOW. THE ENGINE MIGHT BE ASLEEP — THAT IS PART OF THE HONEST DESIGN.
          </p>
          <Link href="/#speak" className="btn self-start">
            <span>OPEN THE STUDIO</span>
            <ArrowUpRight className="w-4 h-4" />
          </Link>
        </div>
        <div className="cell hidden lg:flex items-center justify-center">
          <span className="vlabel">END OF DOCS</span>
        </div>
        <div className="cell px-5 py-8 flex flex-col justify-center gap-3">
          <p className="lbl-sm">SOURCE: GITHUB.COM/UUTKARSSH/HALLOAGEN</p>
          <p className="lbl-xs opacity-70">ENGINE: GITHUB.COM/DEBPALASH/VOICESTUDIO</p>
        </div>
      </section>
    </>
  );
}

function Block({ id, title, children }: { id: string; title: string; children: React.ReactNode }) {
  return (
    <div id={id} className="flex flex-col gap-4 scroll-mt-24">
      <h2 className="dsp dsp-md">{title}</h2>
      {children}
    </div>
  );
}

function P({ children }: { children: React.ReactNode }) {
  return <p className="para max-w-[46rem]">{children}</p>;
}
