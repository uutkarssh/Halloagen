"use client";

import { useState } from "react";
import { ArrowUpRight } from "@/components/icons";

export default function ContactForm() {
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState("");
  const [sent, setSent] = useState(false);

  if (sent) {
    return (
      <div className="bgrid">
        <div className="cell bg-signal px-5 py-10 flex flex-col gap-3">
          <p className="dsp dsp-md">GITHUB OPENED.</p>
          <p className="para">
            THIS SITE IS STATIC. THERE IS NO BACKEND. YOUR MESSAGE IS PRE-FILLED IN A GITHUB ISSUE. PRESS SUBMIT THERE.
          </p>
        </div>
      </div>
    );
  }

  return (
    <form
      className="bgrid"
      onSubmit={(e) => {
        e.preventDefault();
        const title = encodeURIComponent(`HALLOAGEN. — Message from ${name || "a visitor"}`);
        const body = encodeURIComponent(`${message}\n\n— ${name}\n${email}`);
        window.location.href = `https://github.com/uutkarssh/Halloagen/issues/new?title=${title}&body=${body}`;
        setSent(true);
      }}
    >
      <div className="cell px-5 py-4">
        <label htmlFor="cf-name" className="lbl block mb-2">NAME</label>
        <input
          id="cf-name"
          className="winp w-full"
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="YOUR NAME"
          required
        />
      </div>
      <div className="cell px-5 py-4">
        <label htmlFor="cf-email" className="lbl block mb-2">EMAIL</label>
        <input
          id="cf-email"
          type="email"
          className="winp w-full"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          placeholder="YOUR EMAIL"
          required
        />
      </div>
      <div className="cell px-5 py-4">
        <label htmlFor="cf-msg" className="lbl block mb-2">MESSAGE</label>
        <textarea
          id="cf-msg"
          className="winp w-full min-h-[140px] resize-y"
          style={{ textTransform: "none" }}
          value={message}
          onChange={(e) => setMessage(e.target.value)}
          placeholder="SAY IT IN PLAIN WORDS"
          required
        />
      </div>
      <div className="cell px-5 py-5 flex items-center justify-between gap-4 flex-wrap">
        <p className="lbl-xs opacity-70 max-w-[22rem]">
          STATIC FORM. IT OPENS A PRE-FILLED GITHUB ISSUE. NOTHING IS SENT BY THIS WEBSITE.
        </p>
        <button type="submit" className="btn btn-solid">
          <span>SEND MESSAGE</span>
          <ArrowUpRight className="w-4 h-4" />
        </button>
      </div>
    </form>
  );
}
