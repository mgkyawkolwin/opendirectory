import React, { useState } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { LocationFields } from '@/components/LocationFields';
import { leaveAuthFlow, SocialButtons } from '@/components/SocialButtons';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { spacing } from '@/theme';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail, isStrongPassword, isUsername } from '@/utils/validation';

interface Errors {
  displayName?: string;
  username?: string;
  password?: string;
  email?: string;
}

export default function RegisterScreen() {
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const setSession = useAuth((s) => s.setSession);

  // Required
  const [displayName, setDisplayName] = useState('');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  // Optional
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [address, setAddress] = useState('');
  const [state, setState] = useState('');
  const [city, setCity] = useState('');
  const [countryCode, setCountryCode] = useState('');

  const [errors, setErrors] = useState<Errors>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const next: Errors = {};
    if (!displayName.trim()) next.displayName = t('auth.nameRequired');
    if (!isUsername(username)) next.username = t('auth.usernameRequired');
    if (!isStrongPassword(password)) next.password = t('auth.passwordWeak');
    if (email.trim() && !isEmail(email)) next.email = t('auth.emailRequired');
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      const response = await authApi.register({
        username: username.trim(),
        password,
        displayName: displayName.trim(),
        email: blankToNull(email),
        phone: blankToNull(phone),
        address: blankToNull(address),
        state: blankToNull(state),
        city: blankToNull(city),
        countryCode: blankToNull(countryCode),
        preferredLanguage: language,
      });
      await setSession(response);
      leaveAuthFlow();
    } catch (e) {
      setErrors({
        displayName: fieldError(e, 'displayName'),
        username: fieldError(e, 'username'),
        password: fieldError(e, 'password'),
        email: fieldError(e, 'email'),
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
          testID="register-username"
          label={t('auth.username')}
          value={username}
          onChangeText={setUsername}
          autoCapitalize="none"
          autoCorrect={false}
          autoComplete="username-new"
          maxLength={30}
          hint={t('auth.usernameHint')}
          error={errors.username}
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

        <AppText variant="label" tone="secondary" style={styles.section}>
          {t('auth.optionalSection')}
        </AppText>
        <TextField
          testID="register-email"
          label={`${t('auth.email')} (${t('common.optional')})`}
          value={email}
          onChangeText={setEmail}
          autoCapitalize="none"
          autoComplete="email"
          keyboardType="email-address"
          error={errors.email}
        />
        <TextField testID="register-phone" label={`${t('auth.phone')} (${t('common.optional')})`} value={phone} onChangeText={setPhone} keyboardType="phone-pad" autoComplete="tel" maxLength={50} />
        <TextField testID="register-address" label={`${t('auth.address')} (${t('common.optional')})`} value={address} onChangeText={setAddress} autoComplete="street-address" maxLength={500} />
        <LocationFields
          testIDPrefix="register"
          countryCode={countryCode}
          state={state}
          city={city}
          onCountryChange={setCountryCode}
          onStateChange={setState}
          onCityChange={setCity}
        />

        {formError ? (
          <AppText tone="danger" style={styles.formError} testID="register-error">
            {formError}
          </AppText>
        ) : null}

        <Button testID="register-submit" title={t('auth.signUp')} onPress={() => void submit()} loading={busy} />
        {/* <SocialButtons /> */}

        <View style={styles.footer}>
          <AppText tone="secondary">{t('auth.haveAccount')}</AppText>
          <Button title={t('auth.signIn')} variant="ghost" onPress={() => router.replace('/login')} />
        </View>
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.xl, gap: spacing.xs },
  subtitle: { marginBottom: spacing.xl, marginTop: spacing.xs },
  section: { marginTop: spacing.sm, marginBottom: spacing.md },
  formError: { marginBottom: spacing.md },
  footer: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', marginTop: spacing.lg },
});
