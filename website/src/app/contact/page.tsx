import type { Metadata } from "next";
import PageHead from "@/components/PageHead";
import ContactForm from "./ContactForm";

export const metadata: Metadata = {
  title: "Contact",
  description: "Talk to Halloagen. Bug reports, questions and ideas.",
};

export default function ContactPage() {
  return (
    <>
      <PageHead
        index="(09) CONTACT"
        kicker="BUGS. QUESTIONS. IDEAS. ALL WELCOME."
        title={<>SAY<br />IT.</>}
        note="NO TICKETING SYSTEM. NO PHONE MENU."
      />

      <section className="bgrid lg:grid-cols-[38fr_62fr]">
        <div className="cell px-5 py-6 sm:px-8 flex flex-col gap-4 justify-center">
          <h2 className="dsp dsp-sm">BEFORE YOU WRITE.</h2>
          <p className="para">BUG REPORTS AND FEATURE IDEAS BELONG ON GITHUB ISSUES. THEY GET ANSWERED FASTER.</p>
          <p className="para">EVERYTHING ELSE. USE THE FORM.</p>
          <a
            href="https://github.com/uutkarssh/Halloagen/issues"
            target="_blank"
            rel="noopener noreferrer"
            className="btn self-start"
          >
            <span>GITHUB ISSUES</span>
          </a>
        </div>
        <div className="cell p-2 sm:p-3">
          <ContactForm />
        </div>
      </section>
    </>
  );
}
