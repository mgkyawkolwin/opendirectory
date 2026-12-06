import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet } from 'react-native';
import { router } from 'expo-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { userApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { ImageUploadField } from '@/components/ImageUploadField';
import { Screen } from '@/components/Layout';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { ME_SYNC_KEY } from '@/hooks/useHelpers';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { toast } from '@/utils/toast';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail } from '@/utils/validation';

interface Errors {
  front?: string;
  back?: string;
  phone?: string;
  email?: string;
}

/** Account verification: ID card front / back plus a phone number and / or email address. */
export default function VerifyScreen() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const setUser = useAuth((s) => s.setUser);

  const me = useQuery({ queryKey: ['me', 'verify'], queryFn: () => userApi.me(), gcTime: 0 });
  const [front, setFront] = useState('');
  const [back, setBack] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  // Contact details that are already on the account are pre-filled and only asked for when missing.
  const [initialized, setInitialized] = useState(false);
  if (me.data && !initialized) {
    setInitialized(true);
    setPhone(me.data.phone ?? '');
    setEmail(me.data.email ?? '');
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

  const status = me.data.verificationStatus ?? 'Unverified';
  if (status === 'Pending' || status === 'Verified') {
    return (
      <Screen edges={['left', 'right', 'bottom']}>
        <ScrollView contentContainerStyle={styles.content}>
          <AppText variant="heading">{t(`verify.status_${status}`)}</AppText>
          {status === 'Pending' ? <AppText tone="secondary">{t('verify.pendingNote')}</AppText> : null}
        </ScrollView>
      </Screen>
    );
  }

  const submit = async () => {
    const next: Errors = {};
    if (!front) next.front = t('verify.idRequired');
    if (!back) next.back = t('verify.idRequired');
    if (!phone.trim() && !email.trim()) next.phone = t('verify.contactRequired');
    if (email.trim() && !isEmail(email)) next.email = t('auth.emailRequired');
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      const updated = await userApi.submitVerification({
        idFrontImageUrl: front,
        idBackImageUrl: back,
        phone: blankToNull(phone),
        email: blankToNull(email),
      });
      setUser(updated);
      void queryClient.invalidateQueries({ queryKey: ME_SYNC_KEY });
      toast.success(t('verify.submitted'));
      router.back();
    } catch (e) {
      setErrors({ phone: fieldError(e, 'phone'), email: fieldError(e, 'email') });
      setFormError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <AppText tone="secondary" style={styles.intro}>
            {t('verify.intro')}
          </AppText>
          {status === 'Rejected' && me.data.verificationNote ? (
            <AppText tone="danger" style={styles.intro}>
              {t('verify.note')}: {me.data.verificationNote}
            </AppText>
          ) : null}

          <ImageUploadField testID="verify-front" label={t('verify.idFront')} kind="IdDocument" value={front} onChange={setFront} />
          {errors.front ? (
            <AppText tone="danger" variant="caption" style={styles.fieldError}>
              {errors.front}
            </AppText>
          ) : null}
          <ImageUploadField testID="verify-back" label={t('verify.idBack')} kind="IdDocument" value={back} onChange={setBack} />
          {errors.back ? (
            <AppText tone="danger" variant="caption" style={styles.fieldError}>
              {errors.back}
            </AppText>
          ) : null}

          <TextField
            testID="verify-phone"
            label={t('auth.phone')}
            value={phone}
            onChangeText={setPhone}
            keyboardType="phone-pad"
            maxLength={50}
            hint={t('verify.contactHint')}
            error={errors.phone}
          />
          <TextField
            testID="verify-email"
            label={t('auth.email')}
            value={email}
            onChangeText={setEmail}
            autoCapitalize="none"
            keyboardType="email-address"
            error={errors.email}
          />

          {formError ? (
            <AppText tone="danger" style={styles.formError} testID="verify-error">
              {formError}
            </AppText>
          ) : null}
          <Button testID="verify-submit" title={t('verify.submit')} icon="shield-checkmark-outline" onPress={() => void submit()} loading={busy} />
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl, gap: spacing.xs },
  intro: { marginBottom: spacing.md },
  fieldError: { marginTop: -spacing.md, marginBottom: spacing.md },
  formError: { marginBottom: spacing.md },
});
