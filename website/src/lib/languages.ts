/**
 * The language picker's hint list. OmniVoice is a many-language model
 * (600+ languages, zero-shot) and auto-detects the language of the text, so
 * the selector is a hint for the user rather than a hard switch — the
 * entries below are just the most common choices.
 */
export const LANGUAGES: { code: string; name: string }[] = [
  { code: "auto", name: "AUTO-DETECT (RECOMMENDED)" },
  { code: "en", name: "ENGLISH" },
  { code: "hi", name: "HINDI" },
  { code: "ar", name: "ARABIC" },
  { code: "zh", name: "CHINESE" },
  { code: "ja", name: "JAPANESE" },
  { code: "es", name: "SPANISH" },
  { code: "fr", name: "FRENCH" },
  { code: "de", name: "GERMAN" },
  { code: "ru", name: "RUSSIAN" },
  { code: "pt", name: "PORTUGUESE" },
  { code: "it", name: "ITALIAN" },
  { code: "ko", name: "KOREAN" },
  { code: "id", name: "INDONESIAN" },
  { code: "ms", name: "MALAY" },
  { code: "th", name: "THAI" },
  { code: "vi", name: "VIETNAMESE" },
  { code: "tl", name: "TAGALOG" },
  { code: "tr", name: "TURKISH" },
  { code: "he", name: "HEBREW" },
  { code: "nl", name: "DUTCH" },
  { code: "da", name: "DANISH" },
  { code: "no", name: "NORWEGIAN" },
  { code: "sv", name: "SWEDISH" },
  { code: "fi", name: "FINNISH" },
  { code: "pl", name: "POLISH" },
  { code: "el", name: "GREEK" },
  { code: "sw", name: "SWAHILI" },
  { code: "my", name: "BURMESE" },
  { code: "km", name: "KHMER" },
  { code: "lo", name: "LAO" },
];

export function languageName(code: string): string {
  return LANGUAGES.find((l) => l.code === code)?.name || "AUTO";
}
