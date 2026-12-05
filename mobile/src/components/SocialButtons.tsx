import React from 'react';
import { StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Button } from './Button';
import { AppText } from './AppText';
import { spacing } from '@/theme';
import { errorMessage } from '@/utils/errors';
import { SocialAuthCancelled, SocialAuthNotConfigured, useSocialSignIn } from '@/hooks/useSocialSignIn';
import type { SocialProvider } from '@/api/types';
import { alert } from '@/utils/alert';

/** Navigates away from the auth screens after a successful sign-in/registration. */
export function leaveAuthFlow() {
  if (router.canDismiss()) router.dismissAll();
  else if (router.canGoBack()) router.back();
  else router.replace('/');
}

export function SocialButtons() {
  const { t } = useTranslation();
  const { signIn, busy } = useSocialSignIn();

  const run = async (provider: SocialProvider) => {
    try {
      await signIn(provider);
      leaveAuthFlow();
    } catch (e) {
      if (e instanceof SocialAuthCancelled) return;
      alert(
        t('errors.title'),
        e instanceof SocialAuthNotConfigured ? t('auth.socialNotConfigured') : errorMessage(e),
      );
    }
  };

  return (
    <View style={styles.wrapper}>
      <View style={styles.divider}>
        <View style={styles.line} />
        <AppText variant="caption" tone="secondary">
          {t('common.or')}
        </AppText>
        <View style={styles.line} />
      </View>
      <Button testID="google-button" title={t('auth.continueWithGoogle')} icon="logo-google" variant="outline" loading={busy} onPress={() => void run('Google')} />
      <Button testID="facebook-button" title={t('auth.continueWithFacebook')} icon="logo-facebook" variant="outline" loading={busy} onPress={() => void run('Facebook')} />
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: { gap: spacing.md, marginTop: spacing.sm },
  divider: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  line: { flex: 1, height: 1, backgroundColor: 'rgba(128,128,128,0.3)' },
});
