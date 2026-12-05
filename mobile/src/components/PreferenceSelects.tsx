import React, { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { SelectField, SelectOption } from '@/components/SelectSheet';
import { Language, ThemeMode, usePreferences } from '@/store/preferences';

/** Language drop-down (bottom sheet). */
export function LanguageSelect({ label }: { label?: string }) {
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const setLanguage = usePreferences((s) => s.setLanguage);
  const options = useMemo<SelectOption[]>(
    () => [
      { value: 'en', label: t('profile.languageEn') },
      { value: 'my', label: t('profile.languageMy') },
    ],
    [t],
  );
  return (
    <SelectField
      testID="language-select"
      label={label}
      title={t('profile.selectLanguage')}
      placeholder={t('profile.language')}
      options={options}
      value={language}
      onChange={(v) => setLanguage(v as Language)}
    />
  );
}

/** Appearance (system / light / dark) drop-down (bottom sheet). */
export function ThemeSelect({ label }: { label?: string }) {
  const { t } = useTranslation();
  const themeMode = usePreferences((s) => s.themeMode);
  const setThemeMode = usePreferences((s) => s.setThemeMode);
  const options = useMemo<SelectOption[]>(
    () => [
      { value: 'system', label: t('profile.themeSystem') },
      { value: 'light', label: t('profile.themeLight') },
      { value: 'dark', label: t('profile.themeDark') },
    ],
    [t],
  );
  return (
    <SelectField
      testID="theme-select"
      label={label}
      title={t('profile.selectTheme')}
      placeholder={t('profile.theme')}
      options={options}
      value={themeMode}
      onChange={(v) => setThemeMode(v as ThemeMode)}
    />
  );
}
