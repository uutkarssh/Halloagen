import { ReactNode } from "react";
import { ArrowDown } from "@/components/icons";

/**
 * Standard opening band for subpages: an index cell on the left,
 * a giant statement cell on the right.
 */
export default function PageHead({
  index,
  kicker,
  title,
  note,
}: {
  index: string;
  kicker: string;
  title: ReactNode;
  note?: string;
}) {
  return (
    <div className="bgrid lg:grid-cols-[240px_1fr]">
      <div className="cell flex flex-col justify-between px-5 py-5">
        <p className="lbl">{index}</p>
        <div className="flex items-end justify-between gap-3 mt-6">
          <p className="lbl-sm max-w-[9rem]">{kicker}</p>
          <ArrowDown className="w-5 h-7 flex-none" />
        </div>
      </div>
      <div className="cell px-5 py-6 sm:px-8 sm:py-8 flex flex-col justify-center">
        <h1 className="dsp dsp-lg">{title}</h1>
        {note && <p className="lbl mt-5">{note}</p>}
      </div>
    </div>
  );
}
