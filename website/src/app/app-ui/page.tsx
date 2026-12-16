import type { Metadata } from "next";
import PageHead from "@/components/PageHead";
import AppUiGallery from "./AppUiGallery";

export const metadata: Metadata = {
  title: "App UI",
  description:
    "The WPF app design in the same brutalist language: seven screens, light and dark, plus the XAML style dictionary.",
};

export default function AppUiPage() {
  return (
    <>
      <PageHead
        index="(10) APP UI"
        kicker="THE WPF APP. SAME LANGUAGE. TWO THEMES. ONE STOP BUTTON."
        title={<>THE APP.<br />SAME<br />LANGUAGE.</>}
        note="MOCKUPS. THE REAL APP IS WPF."
      />

      <AppUiGallery />
    </>
  );
}
