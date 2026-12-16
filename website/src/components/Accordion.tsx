import { ReactNode } from "react";
import { Plus } from "@/components/icons";

export function Accordion({
  items,
}: {
  items: { num: string; title: string; content: ReactNode }[];
}) {
  return (
    <div className="bgrid">
      {items.map((item) => (
        <details key={item.num} className="cell acc">
          <summary className="flex items-center gap-4 px-4 sm:px-5 py-4">
            <span className="lbl">{item.num}</span>
            <span className="dsp dsp-sm flex-1">{item.title}</span>
            <Plus className="acc-plus w-6 h-6" />
          </summary>
          <div className="px-4 sm:px-5 pb-5 pt-1 border-t-2 border-ink">
            <div className="pt-3">{item.content}</div>
          </div>
        </details>
      ))}
    </div>
  );
}

export function AccordionPara({ lines }: { lines: string[] }) {
  return (
    <div className="space-y-2">
      {lines.map((l, i) => <p key={i} className="para">{l}</p>)}
    </div>
  );
}
