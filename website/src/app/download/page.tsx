import type { Metadata } from "next";
import { ArrowUpRight, Asterisk, SquareDot } from "@/components/icons";
import PageHead from "@/components/PageHead";

export const metadata: Metadata = {
  title: "Download",
  description:
    "Halloagen v0.1.2 for Windows 10 64-bit and Windows 11. Installer, portable zip and SHA-256 checksums on GitHub.",
};

const RELEASES = "https://github.com/uutkarssh/Halloagen/releases/latest";

const FACTS = [
  ["VERSION", "V0.1.2 EARLY RELEASE"],
  ["OS", "WINDOWS 10 64-BIT / WINDOWS 11"],
  ["INSTALLER SIZE", "ABOUT 48 MB"],
  ["ADMIN RIGHTS", "NOT NEEDED"],
  [".NET INSTALL", "NOT NEEDED. SELF-CONTAINED."],
  ["PRICE", "FREE. MIT LICENSE."],
];

const INSTALL_STEPS = [
  { n: "01", t: "DOWNLOAD THE INSTALLER", d: "GET HALLOAGEN-SETUP-0.1.2-X64.EXE FROM THE RELEASES PAGE." },
  { n: "02", t: "RUN IT", d: "DOUBLE CLICK. NO ADMIN RIGHTS NEEDED." },
  { n: "03", t: "SMARTSCREEN MAY WARN", d: "THE APP IS NOT CODE-SIGNED YET. MORE INFO, THEN RUN ANYWAY." },
  { n: "04", t: "ADD A PROVIDER", d: "OPEN MODELS. ADD A PROVIDER. PASTE YOUR KEY. DONE." },
];

const REQUIREMENTS = [
  ["OS", "WINDOWS 10 64-BIT OR WINDOWS 11"],
  ["RAM", "4 GB MINIMUM"],
  ["DISK", "ABOUT 500 MB"],
  ["RUNTIME", "NONE. .NET IS BUNDLED."],
  ["NETWORK", "ONLY FOR CLOUD MODELS. OLLAMA WORKS OFFLINE."],
  ["SCREEN", "1280 X 720 MINIMUM"],
];

export default function DownloadPage() {
  return (
    <>
      {/* YELLOW HERO */}
      <section className="bgrid lg:grid-cols-[62fr_38fr]">
        <div className="cell bg-signal px-5 py-8 sm:px-10 sm:py-10 flex flex-col justify-center gap-6">
          <h1 className="dsp dsp-lg">
            GET<br />HALLOAGEN.
          </h1>
          <p className="para max-w-[28rem]">V0.1.2 EARLY RELEASE. FREE. OPEN SOURCE. MIT LICENSE. NO ACCOUNT.</p>
        </div>
        <div className="cell px-5 py-8 sm:px-8 flex flex-col justify-center gap-4">
          <p className="lbl">ALL FILES LIVE ON GITHUB</p>
          <p className="para">INSTALLER, PORTABLE ZIP AND SHA256SUMS.TXT. SAME PAGE. ALWAYS LATEST.</p>
          <p className="para">IF A RELEASE IS MISSING, THE CI BUILD HAS NOT FINISHED YET. WATCH THE REPO.</p>
        </div>
      </section>

      {/* DOWNLOAD BUTTONS */}
      <section className="bgrid lg:grid-cols-3">
        <a href={RELEASES} target="_blank" rel="noopener noreferrer" className="cellflip">
          <span className="cell block h-full px-5 py-7 flex flex-col justify-between gap-4 min-h-[150px]">
            <span className="dsp dsp-md">INSTALLER (.EXE)</span>
            <span className="lbl-sm flex items-center justify-between w-full">
              <span>SETUP. START MENU ENTRY. ABOUT 48 MB.</span>
              <ArrowUpRight className="w-5 h-5 flex-none" />
            </span>
          </span>
        </a>
        <a href={RELEASES} target="_blank" rel="noopener noreferrer" className="cellflip">
          <span className="cell block h-full px-5 py-7 flex flex-col justify-between gap-4 min-h-[150px]">
            <span className="dsp dsp-md">PORTABLE (.ZIP)</span>
            <span className="lbl-sm flex items-center justify-between w-full">
              <span>NO INSTALL. UNZIP AND RUN.</span>
              <ArrowUpRight className="w-5 h-5 flex-none" />
            </span>
          </span>
        </a>
        <a href={RELEASES} target="_blank" rel="noopener noreferrer" className="cellflip">
          <span className="cell block h-full px-5 py-7 flex flex-col justify-between gap-4 min-h-[150px]">
            <span className="dsp dsp-md">VERIFY SHA-256</span>
            <span className="lbl-sm flex items-center justify-between w-full">
              <span>SHA256SUMS.TXT. EVERY FILE, EVERY RELEASE.</span>
              <ArrowUpRight className="w-5 h-5 flex-none" />
            </span>
          </span>
        </a>
      </section>

      {/* FACTS STRIP */}
      <section className="bgrid sm:grid-cols-2 lg:grid-cols-3">
        {FACTS.map(([k, v]) => (
          <div key={k} className="cell px-5 py-4 flex items-center justify-between gap-4">
            <p className="lbl-xs opacity-60">{k}</p>
            <p className="lbl-sm text-right">{v}</p>
          </div>
        ))}
      </section>

      {/* INSTALL STEPS + SMARTSCREEN NOTE */}
      <section className="bgrid lg:grid-cols-[58fr_42fr]">
        <div className="cell px-5 py-6 sm:px-8">
          <p className="lbl mb-4">INSTALL IN FOUR STEPS</p>
          <div className="bgrid">
            {INSTALL_STEPS.map((s) => (
              <div key={s.n} className="cell px-4 py-4 flex items-start gap-4">
                <span className="dsp dsp-sm flex-none">{s.n}</span>
                <div>
                  <p className="lbl">{s.t}</p>
                  <p className="para mt-1">{s.d}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
        <div className="cell bg-ink text-paper px-5 py-6 sm:px-8 flex flex-col justify-center gap-5">
          <Asterisk className="w-10 h-10 text-signal" />
          <p className="dsp dsp-sm">SMARTSCREEN WARNING.</p>
          <p className="para">
            "WINDOWS PROTECTED YOUR PC" MAY APPEAR. THE APP IS NOT CODE-SIGNED YET. CLICK MORE INFO, THEN RUN ANYWAY. CODE SIGNING IS ON THE ROADMAP.
          </p>
        </div>
      </section>

      {/* REQUIREMENTS TABLE */}
      <section className="bgrid lg:grid-cols-[240px_1fr]">
        <div className="cell px-5 py-6 flex flex-col justify-between gap-6">
          <h2 className="dsp dsp-md">SYSTEM<br />NEEDS.</h2>
          <p className="lbl-sm max-w-[9rem]">RUNS ON MODEST PCS.</p>
        </div>
        <div className="bgrid sm:grid-cols-2">
          {REQUIREMENTS.map(([k, v]) => (
            <div key={k} className="cell px-5 py-4 flex items-center justify-between gap-4">
              <p className="lbl-xs opacity-60">{k}</p>
              <p className="lbl-sm text-right">{v}</p>
            </div>
          ))}
        </div>
      </section>

      {/* COMING SOON + CHECKSUMS NOTE */}
      <section className="bgrid lg:grid-cols-[42fr_58fr]">
        <div className="cell px-5 py-7 flex items-center justify-between gap-4">
          <div>
            <p className="dsp dsp-sm">ANDROID.</p>
            <p className="para mt-1">COMING SOON. NOT TODAY. NO FAKE LINK.</p>
          </div>
          <SquareDot className="w-5 h-5 flex-none" />
        </div>
        <div className="cell px-5 py-7 flex flex-col justify-center gap-2">
          <p className="lbl">CHECKSUMS</p>
          <p className="para">EVERY RELEASE SHIPS SHA256SUMS.TXT. VERIFY BEFORE YOU RUN. POWERSHELL: GET-FILEHASH.</p>
        </div>
      </section>
    </>
  );
}
