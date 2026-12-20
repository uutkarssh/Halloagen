import Link from "next/link";
import { ArrowUpRight } from "@/components/icons";

export default function NotFound() {
  return (
    <section className="bgrid lg:grid-cols-[58fr_42fr]">
      <div className="cell px-5 py-12 sm:px-10 sm:py-16 flex flex-col justify-center gap-6">
        <h1 className="dsp dsp-xl">404</h1>
        <p className="dsp dsp-md">PAGE NOT FOUND.</p>
        <p className="para max-w-[26rem]">
          THE PAGE DOES NOT EXIST. THE VOICE STUDIO DOES. ONE OF THEM CAN SPEAK.
        </p>
      </div>
      <div className="cell flex flex-col justify-center gap-4 p-5">
        <Link href="/" className="btn">
          <span>BACK TO THE STUDIO</span>
          <ArrowUpRight className="w-4 h-4" />
        </Link>
        <Link href="/docs" className="btn btn-solid">
          <span>READ THE DOCS</span>
          <ArrowUpRight className="w-4 h-4" />
        </Link>
      </div>
    </section>
  );
}
