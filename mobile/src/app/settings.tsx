import React from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { Screen } from '@/components/Layout';
import { LanguageSelect, ThemeSelect } from '@/components/PreferenceSelects';
import { spacing } from '@/theme';
import appConfig from '../../app.json';

export default function SettingsScreen() {
  const { t } = useTranslation();
  const appVersion = appConfig.expo.version;

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content}>
        <LanguageSelect label={t('profile.language')} />
        <ThemeSelect label={t('settings.darkMode')} />

        <AppText testID="app-version" variant="caption" tone="secondary" style={styles.version}>
          {t('profile.version')} {appVersion}
        </AppText>
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg },
  version: { textAlign: 'center', marginTop: spacing.lg },
});
