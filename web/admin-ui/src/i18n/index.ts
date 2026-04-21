import i18n from "i18next";
import { initReactI18next } from "react-i18next";
import LanguageDetector from "i18next-browser-languagedetector";
import da from "./da.json";
import en from "./en.json";

export const SUPPORTED_LANGUAGES = ["da", "en"] as const;
export type Language = (typeof SUPPORTED_LANGUAGES)[number];

i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      da: { translation: da },
      en: { translation: en }
    },
    fallbackLng: "da",
    supportedLngs: SUPPORTED_LANGUAGES,
    // Default to Danish when no preference is set.
    load: "languageOnly",
    detection: {
      order: ["localStorage", "navigator", "htmlTag"],
      caches: ["localStorage"],
      lookupLocalStorage: "connecthub.lang"
    },
    interpolation: { escapeValue: false }
  });

// If detection picked something unsupported (first-time visit), force Danish.
if (!SUPPORTED_LANGUAGES.includes(i18n.language.split("-")[0] as Language)) {
  i18n.changeLanguage("da");
}

export default i18n;
