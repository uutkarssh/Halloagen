import Link from "next/link";
import { ArrowUpRight, GithubIcon, XIcon, YouTubeIcon, InstagramIcon } from "@/components/icons";
import NewsletterCell from "@/components/NewsletterCell";

const GITHUB = "https://github.com/uutkarssh/Halloagen";

export default function SiteFooter() {
  return (
    <footer>
      {/* MAIN FOOTER ROW */}
      <div className="bgrid lg:grid-cols-[24fr_52fr_24fr]">
        <Link
          href="/download"
          className="cell bg-alert text-ink flex items-center justify-between px-5 py-6 hover:bg-signal"
        >
          <span className="dsp dsp-sm">READY TO TRY IT?</span>
          <ArrowUpRight className="w-6 h-6" />
        </Link>

        <NewsletterCell />

        <div className="cell px-5 py-5 flex flex-col gap-3">
          <p className="lbl">FOLLOW US</p>
          <ul className="grid grid-cols-2 gap-2 bg-ink">
            <li>
              <a href={GITHUB} target="_blank" rel="noopener noreferrer" className="cell flex items-center gap-2 px-3 py-2 lbl-sm hover:bg-signal">
                <GithubIcon className="w-4 h-4" /> GITHUB
              </a>
            </li>
            <li>
              <a href="https://x.com" target="_blank" rel="noopener noreferrer" title="No Halloagen account yet" className="cell flex items-center gap-2 px-3 py-2 lbl-sm hover:bg-signal">
                <XIcon className="w-3.5 h-3.5" /> X
              </a>
            </li>
            <li>
              <a href="https://www.youtube.com" target="_blank" rel="noopener noreferrer" title="No Halloagen channel yet" className="cell flex items-center gap-2 px-3 py-2 lbl-sm hover:bg-signal">
                <YouTubeIcon className="w-4 h-4" /> YOUTUBE
              </a>
            </li>
            <li>
              <a href="https://www.instagram.com" target="_blank" rel="noopener noreferrer" title="No Halloagen account yet" className="cell flex items-center gap-2 px-3 py-2 lbl-sm hover:bg-signal">
                <InstagramIcon className="w-4 h-4" /> INSTAGRAM
              </a>
            </li>
          </ul>
        </div>
      </div>

      {/* LEGAL ROW */}
      <div className="bgrid text-ink">
        <div className="cell px-4 py-3 flex flex-wrap items-center gap-x-5 gap-y-2">
          <p className="lbl-sm">&copy; 2026 HALLOAGEN.</p>
          <p className="lbl-sm">V0.1.2 EARLY RELEASE</p>
          <Link href="/changelog" className="lbl-sm underline underline-offset-4 hover:bg-signal px-1">CHANGELOG</Link>
          <Link href="/about" className="lbl-sm underline underline-offset-4 hover:bg-signal px-1">ABOUT</Link>
          <Link href="/contact" className="lbl-sm underline underline-offset-4 hover:bg-signal px-1">CONTACT</Link>
          <Link href="/app-ui" className="lbl-sm underline underline-offset-4 hover:bg-signal px-1">APP UI</Link>
          <a href={GITHUB} target="_blank" rel="noopener noreferrer" className="lbl-sm underline underline-offset-4 hover:bg-signal px-1">GITHUB &nearr;</a>
          <p className="lbl-sm ml-auto">MIT LICENSE. MADE FOR WINDOWS.</p>
        </div>
      </div>
    </footer>
  );
}
