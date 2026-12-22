import type { Metadata } from "next";
import { Anton, Archivo } from "next/font/google";
import "./globals.css";
import SiteHeader from "@/components/SiteHeader";
import SiteFooter from "@/components/SiteFooter";

const anton = Anton({
  weight: "400",
  subsets: ["latin"],
  variable: "--font-anton",
  display: "swap",
});

const archivo = Archivo({
  subsets: ["latin"],
  weight: ["400", "500", "600", "700"],
  variable: "--font-archivo",
  display: "swap",
});

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL || "http://localhost:3000";

export const metadata: Metadata = {
  metadataBase: new URL(SITE_URL),
  title: {
    default: "HALLOAGEN. — AI Voice Studio: TTS, Voice Design & Cloning",
    template: "%s — HALLOAGEN.",
  },
  description:
    "Text to speech in 600+ languages, voice design from plain words and true-to-life voice cloning — powered by VoiceStudio (OmniVoice). History stays in your browser.",
  applicationName: "HALLOAGEN.",
  openGraph: {
    type: "website",
    siteName: "HALLOAGEN.",
    title: "HALLOAGEN. — AI Voice Studio: TTS, Voice Design & Cloning",
    description:
      "Text to speech, voice design and voice cloning, powered by VoiceStudio (OmniVoice). History stays in your browser.",
    images: [{ url: "/og.png", width: 1200, height: 630, alt: "HALLOAGEN." }],
  },
  twitter: {
    card: "summary_large_image",
    title: "HALLOAGEN. — AI Voice Studio: TTS, Voice Design & Cloning",
    description:
      "Text to speech, voice design and voice cloning, powered by VoiceStudio (OmniVoice).",
    images: ["/og.png"],
  },
  icons: { icon: "/icon.svg" },
};

export default function RootLayout({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="en" className={`${anton.variable} ${archivo.variable}`}>
      <body>
        <a href="#main" className="skip-link lbl">SKIP TO CONTENT</a>
        <div className="frame">
          <SiteHeader />
          <main id="main" className="flex-1">{children}</main>
          <SiteFooter />
        </div>
      </body>
    </html>
  );
}
