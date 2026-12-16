"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useState } from "react";
import { ArrowUpRight, MenuIcon, Close } from "@/components/icons";

const NAV = [
  { href: "/features", label: "FEATURES" },
  { href: "/how-it-works", label: "HOW IT WORKS" },
  { href: "/models-api", label: "MODELS & API" },
  { href: "/safety", label: "SAFETY" },
  { href: "/docs", label: "DOCS" },
];

const MENU_EXTRA = [
  { href: "/changelog", label: "CHANGELOG" },
  { href: "/about", label: "ABOUT" },
  { href: "/contact", label: "CONTACT" },
  { href: "/app-ui", label: "APP UI" },
];

export default function SiteHeader() {
  const pathname = usePathname();
  const [open, setOpen] = useState(false);

  useEffect(() => {
    document.body.style.overflow = open ? "hidden" : "";
    return () => { document.body.style.overflow = ""; };
  }, [open]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === "Escape") setOpen(false); };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  return (
    <header>
      <div className="bgrid lg:grid-cols-[200px_1fr_repeat(5,110px)_180px] grid-cols-[1fr_auto]">
        {/* LOGO */}
        <Link href="/" className="cell flex items-center justify-start px-4 py-3 gap-3" aria-label="Halloagen home">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/brand/logo-horizontal.png" alt="Halloagen logo" className="h-9 w-auto" />
        </Link>

        {/* TAGLINE */}
        <div className="cell hidden lg:flex items-center px-4 py-3">
          <p className="lbl-sm leading-snug">
            AI COMPUTER-USE<br />ASSISTANT FOR WINDOWS
          </p>
        </div>

        {/* DESKTOP NAV */}
        {NAV.map((item) => {
          const active = pathname === item.href;
          return (
            <Link
              key={item.href}
              href={item.href}
              className={`cell hidden lg:flex items-center justify-center px-2 py-3 lbl-sm text-center hover:bg-signal ${active ? "bg-signal" : ""}`}
            >
              {item.label}
            </Link>
          );
        })}

        {/* DOWNLOAD CTA */}
        <Link
          href="/download"
          className="cell bg-signal hidden lg:flex items-center justify-between px-4 py-3 lbl-sm hover:bg-alert"
        >
          <span>GET THE APP</span>
          <ArrowUpRight className="w-4 h-4" />
        </Link>

        {/* MOBILE MENU BUTTON */}
        <button
          type="button"
          onClick={() => setOpen(true)}
          className="cell lg:hidden flex items-center justify-center gap-2 px-5 py-3 lbl"
          aria-label="Open menu"
        >
          <MenuIcon className="w-6 h-6" />
          <span className="lbl-sm hidden sm:inline">MENU</span>
        </button>
      </div>

      {/* FULL-SCREEN MOBILE MENU */}
      {open && (
        <div className="fixed inset-0 z-50 bg-paper flex flex-col" role="dialog" aria-modal="true" aria-label="Site menu">
          <div className="border-b-2 border-ink">
            <div className="bgrid grid-cols-[1fr_auto]">
              <div className="cell flex items-center px-4 py-4">
                {/* eslint-disable-next-line @next/next/no-img-element */}
                <img src="/brand/logo-horizontal.png" alt="Halloagen logo" className="h-9 w-auto" />
              </div>
              <button
                type="button"
                onClick={() => setOpen(false)}
                className="cell flex items-center justify-center px-6"
                aria-label="Close menu"
              >
                <Close className="w-7 h-7" />
              </button>
            </div>
          </div>

          <nav className="flex-1 overflow-auto p-4 sm:p-6" aria-label="Site navigation">
            <div className="bgrid">
              <Link href="/" onClick={() => setOpen(false)} className="cell flex items-baseline gap-4 px-4 py-4 border-b-2 border-ink">
                <span className="lbl">01</span>
                <span className="dsp dsp-md">HOME</span>
              </Link>
              {NAV.map((item, i) => (
                <Link
                  key={item.href}
                  href={item.href}
                  onClick={() => setOpen(false)}
                  className="cell flex items-baseline gap-4 px-4 py-4"
                >
                  <span className="lbl">{String(i + 2).padStart(2, "0")}</span>
                  <span className="dsp dsp-md">{item.label}</span>
                </Link>
              ))}
              <Link href="/download" onClick={() => setOpen(false)} className="cell bg-signal flex items-baseline gap-4 px-4 py-4">
                <span className="lbl">07</span>
                <span className="dsp dsp-md">DOWNLOAD</span>
                <ArrowUpRight className="w-6 h-6 self-center" />
              </Link>
              {MENU_EXTRA.map((item, i) => (
                <Link
                  key={item.href}
                  href={item.href}
                  onClick={() => setOpen(false)}
                  className="cell flex items-baseline gap-4 px-4 py-3"
                >
                  <span className="lbl">{String(i + 8).padStart(2, "0")}</span>
                  <span className="dsp dsp-sm">{item.label}</span>
                </Link>
              ))}
            </div>
          </nav>

          <div className="p-4 sm:p-6 border-t-2 border-ink">
            <p className="lbl-sm">NO CLOUD. NO TRACKING. YOUR KEYS.</p>
          </div>
        </div>
      )}
    </header>
  );
}
