import React, { useState } from 'react';
import { useAppNavigation } from '@/navigation/types';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { SocialButtons } from '@/components/SocialButtons';
import { leaveAuthFlow } from '@/navigation/types';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { spacing } from '@/theme';
import { errorMessage, fieldError } from '@/utils/errors';
import { isEmail, isStrongPassword } from '@/utils/validation';

export default function RegisterScreen() {
  const navigation = useAppNavigation();
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const setSession = useAuth((s) => s.setSession);
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ displayName?: string; email?: string; password?: string }>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: typeof errors = {};
    if (!displayName.trim()) next.displayName = t('auth.nameRequired');
    if (!isEmail(email)) next.email = t('auth.emailRequired');
    if (!isStrongPassword(password)) next.password = t('auth.passwordWeak');
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      const response = await authApi.register({
        email: email.trim(),
        password,
        displayName: displayName.trim(),
        preferredLanguage: language,
      });
      await setSession(response);
      leaveAuthFlow();
    } catch (e) {
      setErrors({
        displayName: fieldError(e, 'displayName'),
        email: fieldError(e, 'email'),
        password: fieldError(e, 'password'),
      });
      setFormError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
        <AppText variant="title">{t('auth.registerTitle')}</AppText>
        <AppText tone="secondary" style={styles.subtitle}>
          {t('auth.registerSubtitle')}
        </AppText>

        <TextField testID="register-name" label={t('auth.displayName')} value={displayName} onChangeText={setDisplayName} autoComplete="name" error={errors.displayName} />
        <TextField
          testID="register-email"
          label={t('auth.email')}
          value={email}
          onChangeText={setEmail}
          autoCapitalize="none"
          autoComplete="email"
          keyboardType="email-address"
          error={errors.email}
        />
        <TextField
          testID="register-password"
          label={t('auth.password')}
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          autoCapitalize="none"
          autoComplete="new-password"
          hint={t('auth.passwordHint')}
          error={errors.password}
        />
        {formError ? (
          <AppText tone="danger" style={styles.formError} testID="register-error">
            {formError}
          </AppText>
        ) : null}

        <Button testID="register-submit" title={t('auth.signUp')} onPress={() => void submit()} loading={busy} />
        <SocialButtons />

        <View style={styles.footer}>
          <AppText tone="secondary">{t('auth.haveAccount')}</AppText>
          <Button title={t('auth.signIn')} variant="ghost" onPress={() => navigation.replace('Login')} />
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
});
