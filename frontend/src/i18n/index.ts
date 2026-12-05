import i18next from 'i18next'
import az from './locales/az.json'
import en from './locales/en.json'
import ru from './locales/ru.json'

export type Language = 'en' | 'az' | 'ru'

export const LANGUAGES: { code: Language; label: string; name: string; locale: string }[] = [
  { code: 'en', label: 'EN', name: 'English', locale: 'en-GB' },
  { code: 'az', label: 'AZ', name: 'Azərbaycan', locale: 'az' },
  { code: 'ru', label: 'RU', name: 'Русский', locale: 'ru' },
]

const KEY = 'lms.language'

function detect(): Language {
  try {
    const saved = localStorage.getItem(KEY)
    if (saved === 'en' || saved === 'az' || saved === 'ru') return saved
  } catch {
    /* fall through to the browser language */
  }
  const browser = navigator.language.slice(0, 2).toLowerCase()
  return browser === 'az' || browser === 'ru' ? browser : 'en'
}

export const language: Language = detect()
export const intlLocale = LANGUAGES.find((item) => item.code === language)!.locale

/**
 * English source text is the translation key, so untranslated text falls back to
 * English automatically. Initialised synchronously, before any module calls `t`.
 */
void i18next.init({
  lng: language,
  fallbackLng: 'en',
  keySeparator: false,
  nsSeparator: false,
  returnEmptyString: false,
  interpolation: { escapeValue: false },
  resources: { en: { translation: en }, az: { translation: az }, ru: { translation: ru } },
  initAsync: false,
  // In development, report text that has no translation in the active language.
  saveMissing: import.meta.env.DEV && language !== 'en',
  missingKeyHandler: (_languages, _namespace, key) => console.warn(`[i18n] missing ${language}: ${key}`),
})

document.documentElement.lang = language

export const t = i18next.t.bind(i18next)

/** Switching reloads the page so every module re-reads the language. */
export function setLanguage(next: Language) {
  try {
    localStorage.setItem(KEY, next)
  } catch {
    /* the choice lasts until reload only */
  }
  window.location.reload()
}
