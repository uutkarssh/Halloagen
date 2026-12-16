import { Asterisk } from "@/components/icons";

const WORDS = [
  "HALLOAGEN.",
  "YOUR PC. YOUR WORDS. DONE.",
  "NO CLOUD. NO TRACKING. YOUR KEYS.",
  "BUILT TO ACT.",
  "V0.1.0 EARLY RELEASE.",
];

function Row() {
  return (
    <div className="flex items-center gap-6 pr-6" aria-hidden="true">
      {WORDS.map((w, i) => (
        <span key={i} className="flex items-center gap-6">
          <span className="lbl whitespace-nowrap">{w}</span>
          <Asterisk className="w-4 h-4 flex-none" />
        </span>
      ))}
    </div>
  );
}

export default function Marquee() {
  return (
    <div className="marquee bg-signal py-2" role="presentation">
      <div className="marquee-track">
        <Row />
        <Row />
        <Row />
        <Row />
      </div>
    </div>
  );
}
