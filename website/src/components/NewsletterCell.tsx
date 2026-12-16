"use client";

import { useState } from "react";

export default function NewsletterCell() {
  const [sent, setSent] = useState(false);

  return (
    <div className="cell px-5 py-5 flex flex-col justify-center gap-3">
      <p className="lbl">SUBSCRIBE FOR RELEASE NOTES</p>
      {sent ? (
        <p className="lbl-sm">STATIC DEMO. NOTHING WAS SENT. WATCH GITHUB INSTEAD.</p>
      ) : (
        <form
          className="flex flex-col sm:flex-row gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            setSent(true);
          }}
        >
          <label htmlFor="nl-email" className="sr-only">Email address</label>
          <input
            id="nl-email"
            type="email"
            required
            placeholder="ENTER YOUR EMAIL"
            className="winp flex-1 min-w-0"
          />
          <button type="submit" className="btn btn-solid justify-center">
            SUBSCRIBE
          </button>
        </form>
      )}
    </div>
  );
}
