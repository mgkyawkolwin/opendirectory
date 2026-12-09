import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, View } from 'react-native';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Card, Screen } from '@/components/Layout';
import { SelectField } from '@/components/SelectSheet';
import { TextField } from '@/components/TextField';
import { businessApi } from '@/api/endpoints';
import type { BusinessReportType } from '@/api/types';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { toast } from '@/utils/toast';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail } from '@/utils/validation';

export default function ReportBusinessScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id: string }>();
  const user = useAuth((s) => s.user);
  const [reportType, setReportType] = useState<BusinessReportType | ''>('');
  const [name, setName] = useState(user?.displayName ?? '');
  const [email, setEmail] = useState(user?.email ?? '');
  const [phone, setPhone] = useState(user?.phone ?? '');
  const [message, setMessage] = useState('');
  const [typeError, setTypeError] = useState<string>();
  const [emailError, setEmailError] = useState<string>();
  const [messageError, setMessageError] = useState<string>();
  const [error, setError] = useState<string>();
  const [submitting, setSubmitting] = useState(false);

  if (!user) {
    return (
      <Screen>
        <View style={styles.guest}>
          <AppText>{t('businessReport.signInRequired')}</AppText>
          <Button title={t('auth.signIn')} onPress={() => router.push('/login')} />
        </View>
      </Screen>
    );
  }

  const submit = async () => {
    setTypeError(undefined);
    setEmailError(undefined);
    setMessageError(undefined);
    setError(undefined);

    if (!reportType) {
      setTypeError(t('businessReport.typeRequired'));
      return;
    }
    if (email.trim() && !isEmail(email)) {
      setEmailError(t('auth.emailRequired'));
      return;
    }

    setSubmitting(true);
    try {
      await businessApi.reportBusiness(id, {
        reportType,
        name: blankToNull(name),
        email: blankToNull(email),
        phone: blankToNull(phone),
        message: blankToNull(message),
      });
      toast.success(t('businessReport.submitted'));
      router.back();
    } catch (e) {
      setTypeError(fieldError(e, 'reportType'));
      setEmailError(fieldError(e, 'email'));
      setMessageError(fieldError(e, 'message'));
      setError(errorMessage(e));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <Stack.Screen options={{ title: t('businessReport.title') }} />
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <Card>
            <AppText variant="heading">{t('businessReport.title')}</AppText>
            <AppText tone="secondary">{t('businessReport.intro')}</AppText>
          </Card>

          <SelectField
            testID="business-report-type"
            label={t('businessReport.reportType')}
            title={t('businessReport.reportType')}
            placeholder={t('businessReport.selectType')}
            value={reportType}
            onChange={(value) => setReportType(value as BusinessReportType)}
            error={typeError}
            options={[
              { value: 'FraudScamFake', label: t('businessReport.typeFraud') },
              { value: 'Duplicate', label: t('businessReport.typeDuplicate') },
            ]}
          />
          <TextField testID="business-report-name" label={t('businessReport.name')} value={name} onChangeText={setName} maxLength={100} />
          <TextField testID="business-report-email" label={t('businessReport.email')} value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" error={emailError} maxLength={256} />
          <TextField testID="business-report-phone" label={t('businessReport.phone')} value={phone} onChangeText={setPhone} keyboardType="phone-pad" maxLength={50} />
          <TextField testID="business-report-message" label={t('businessReport.message')} value={message} onChangeText={setMessage} multiline maxLength={2000} error={messageError} />
          {error ? <AppText tone="danger">{error}</AppText> : null}
          <Button testID="business-report-submit" title={t('businessReport.submit')} onPress={() => void submit()} loading={submitting} />
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl, gap: spacing.md },
  guest: { padding: spacing.lg, gap: spacing.md },
});
