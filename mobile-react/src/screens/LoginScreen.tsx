import React, { useState } from 'react';
import { useAppNavigation } from '@/navigation/types';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { LanguageSelect } from '@/components/PreferenceSelects';
import { SocialButtons } from '@/components/SocialButtons';
import { leaveAuthFlow } from '@/navigation/types';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { errorMessage } from '@/utils/errors';
import { isEmail } from '@/utils/validation';

export default function LoginScreen() {
  const navigation = useAppNavigation();
  const { t } = useTranslation();
  const setSession = useAuth((s) => s.setSession);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: typeof errors = {};
    if (!isEmail(email)) next.email = t('auth.emailRequired');
    if (!password) next.password = t('auth.passwordRequired');
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      await setSession(await authApi.login({ email: email.trim(), password }));
      leaveAuthFlow();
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
          testID="login-email"
          label={t('auth.email')}
          value={email}
          onChangeText={setEmail}
          autoCapitalize="none"
          autoComplete="email"
          keyboardType="email-address"
          error={errors.email}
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
        <SocialButtons />

        <View style={styles.footer}>
          <AppText tone="secondary">{t('auth.noAccount')}</AppText>
          <Button title={t('auth.signUp')} variant="ghost" onPress={() => navigation.replace('Register')} />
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
