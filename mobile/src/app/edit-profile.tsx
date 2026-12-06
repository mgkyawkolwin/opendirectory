import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet } from 'react-native';
import { router } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { userApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { ImageUploadField } from '@/components/ImageUploadField';
import { Screen } from '@/components/Layout';
import { LocationFields } from '@/components/LocationFields';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { spacing } from '@/theme';
import { toast } from '@/utils/toast';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail } from '@/utils/validation';

export default function EditProfileScreen() {
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const setUser = useAuth((s) => s.setUser);

  // Always load the latest copy first: its rowVersion is the optimistic-concurrency token for the update.
  const me = useQuery({ queryKey: ['me'], queryFn: () => userApi.me(), gcTime: 0 });
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [address, setAddress] = useState('');
  const [state, setState] = useState('');
  const [city, setCity] = useState('');
  const [countryCode, setCountryCode] = useState('');
  const [avatar, setAvatar] = useState('');
  const [error, setError] = useState<string>();
  const [fieldMessage, setFieldMessage] = useState<string>();
  const [emailMessage, setEmailMessage] = useState<string>();
  const [busy, setBusy] = useState(false);

  const [initialized, setInitialized] = useState(false);
  if (me.data && !initialized) {
    setInitialized(true);
    setDisplayName(me.data.displayName);
    setEmail(me.data.email ?? '');
    setPhone(me.data.phone ?? '');
    setAddress(me.data.address ?? '');
    setState(me.data.state ?? '');
    setCity(me.data.city ?? '');
    setCountryCode(me.data.countryCode ?? '');
    setAvatar(me.data.avatarUrl ?? '');
  }

  if (me.isLoading) {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (me.isError || !me.data) {
    return (
      <Screen>
        <ErrorState message={errorMessage(me.error)} onRetry={() => void me.refetch()} />
      </Screen>
    );
  }

  const save = async () => {
    setError(undefined);
    setFieldMessage(undefined);
    setEmailMessage(undefined);
    if (!displayName.trim()) {
      setFieldMessage(t('auth.nameRequired'));
      return;
    }
    if (email.trim() && !isEmail(email)) {
      setEmailMessage(t('auth.emailRequired'));
      return;
    }
    setBusy(true);
    try {
      const updated = await userApi.update({
        displayName: displayName.trim(),
        avatarUrl: blankToNull(avatar),
        email: blankToNull(email),
        phone: blankToNull(phone),
        address: blankToNull(address),
        state: blankToNull(state),
        city: blankToNull(city),
        countryCode: blankToNull(countryCode),
        preferredLanguage: language,
        rowVersion: me.data.rowVersion,
      });
      setUser(updated);
      toast.success(t('profile.saved'));
      router.back();
    } catch (e) {
      setFieldMessage(fieldError(e, 'displayName'));
      setEmailMessage(fieldError(e, 'email'));
      setError(errorMessage(e));
      void me.refetch();
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <ImageUploadField testID="profile-avatar" label={`${t('auth.profilePhoto')} (${t('common.optional')})`} kind="Avatar" value={avatar} onChange={setAvatar} shape="round" />
          <TextField testID="profile-displayname" label={t('auth.displayName')} value={displayName} onChangeText={setDisplayName} error={fieldMessage} maxLength={100} />
          {me.data.username ? <TextField label={t('auth.username')} value={me.data.username} editable={false} /> : null}
          <TextField testID="profile-email" label={t('auth.email')} value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" error={emailMessage} />
          <TextField testID="profile-phone" label={t('auth.phone')} value={phone} onChangeText={setPhone} keyboardType="phone-pad" maxLength={50} />
          <TextField testID="profile-address" label={t('auth.address')} value={address} onChangeText={setAddress} maxLength={500} />
          <LocationFields
            testIDPrefix="profile"
            countryCode={countryCode}
            state={state}
            city={city}
            onCountryChange={setCountryCode}
            onStateChange={setState}
            onCityChange={setCity}
          />
          {error ? (
            <AppText tone="danger" style={styles.error}>
              {error}
            </AppText>
          ) : null}
          <Button testID="profile-save" title={t('common.save')} onPress={() => void save()} loading={busy} />
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl },
  error: { marginBottom: spacing.md },
});
