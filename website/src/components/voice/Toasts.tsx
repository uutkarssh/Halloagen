"use client";

import { useEffect } from "react";
import { AlertIcon, Close } from "@/components/icons";

export type Toast = {
  id: number;
  message: string;
  tone: "error" | "info";
};

export default function Toasts({
  toasts,
  dismiss,
}: {
  toasts: Toast[];
  dismiss: (id: number) => void;
}) {
  useEffect(() => {
    // Nothing to auto-do: the parent decides lifetimes.
  }, [toasts]);

  return (
    <div
      className="fixed bottom-4 right-4 z-40 flex flex-col gap-3"
      role="status"
      aria-live="polite"
      aria-label="Notifications"
    >
      {toasts.map((t) => (
        <div key={t.id} className="toast" style={t.tone === "error" ? { background: "var(--color-alert)", color: "var(--color-ink)" } : undefined}>
          {t.tone === "error" && <AlertIcon className="w-5 h-5 flex-none mt-0.5" />}
          <p className="lbl-sm normal-case tracking-normal flex-1 py-0.5">{t.message}</p>
          <button
            type="button"
            onClick={() => dismiss(t.id)}
            aria-label="Dismiss notification"
            className="p-1 hover:bg-ink hover:text-paper"
          >
            <Close className="w-4 h-4" />
          </button>
        </div>
      ))}
    </div>
  );
}
