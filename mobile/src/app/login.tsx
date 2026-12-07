import React, { useState } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { LanguageSelect } from '@/components/PreferenceSelects';
import { goHomeAfterSignIn, leaveAuthFlow, SocialButtons } from '@/components/SocialButtons';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { errorMessage } from '@/utils/errors';

export default function LoginScreen() {
  const { t } = useTranslation();
  const setSession = useAuth((s) => s.setSession);
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ username?: string; password?: string }>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: typeof errors = {};
    if (!username.trim()) next.username = t('auth.loginIdRequired');
    if (!password) next.password = t('auth.passwordRequired');
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      await setSession(await authApi.login({ username: username.trim(), password }));
      goHomeAfterSignIn();
    } catch (e) {
      setFormError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
        <AppText variant="title">{t('auth.welcomeTitle')}</AppText>
        <AppText tone="secondary" style={styles.subtitle}>
          {t('auth.welcomeSubtitle')}
        </AppText>

        <TextField
          testID="login-username"
          label={t('auth.usernameOrEmail')}
          value={username}
          onChangeText={setUsername}
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="username"
          error={errors.username}
        />
        <TextField
          testID="login-password"
          label={t('auth.password')}
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          autoCapitalize="none"
          autoComplete="current-password"
          error={errors.password}
          onSubmitEditing={() => void submit()}
        />
        {formError ? (
          <AppText tone="danger" style={styles.formError} testID="login-error">
            {formError}
          </AppText>
        ) : null}

        <Button testID="login-submit" title={t('auth.signIn')} onPress={() => void submit()} loading={busy} />
        {/* <SocialButtons /> */}

        <View style={styles.footer}>
          <AppText tone="secondary">{t('auth.noAccount')}</AppText>
          <Button title={t('auth.signUp')} variant="ghost" onPress={() => router.replace('/register')} />
        </View>
        <Button title={t('auth.continueAsGuest')} variant="ghost" onPress={() => leaveAuthFlow()} />

        <View style={styles.language}>
          <LanguageSelect label={t('profile.language')} />
        </View>
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.xl, gap: spacing.xs },
  subtitle: { marginBottom: spacing.xl, marginTop: spacing.xs },
  formError: { marginBottom: spacing.md },
  footer: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', marginTop: spacing.lg },
  language: { marginTop: spacing.xl },
});
