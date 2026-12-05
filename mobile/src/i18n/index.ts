/* eslint-disable import/no-named-as-default-member */
import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import en from './en';
import my from './my';
import { usePreferences, Language } from '@/store/preferences';

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, my: { translation: my } },
  lng: usePreferences.getState().language,
  fallbackLng: 'en',
  interpolation: { escapeValue: false },
});

// Keep i18next in sync with the persisted language preference.
usePreferences.subscribe((state, prev) => {
  if (state.language !== prev.language) void i18n.changeLanguage(state.language);
});

/** Applies the persisted language once the preferences were loaded from storage. */
export function syncLanguage(language: Language) {
  if (i18n.language !== language) void i18n.changeLanguage(language);
}

/** Returns the Myanmar or English name depending on the active language. */
export function localizedName(item: { nameEn: string; nameMy: string }, language: Language): string {
  return language === 'my' && item.nameMy ? item.nameMy : item.nameEn;
}

export default i18n;
