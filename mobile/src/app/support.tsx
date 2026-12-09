import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Card, Screen } from '@/components/Layout';
import { TextField } from '@/components/TextField';
import { useSubmitSupport } from '@/hooks/useSupport';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { toast } from '@/utils/toast';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail } from '@/utils/validation';

/** Contact form. Sign-in is required so the reply can be delivered as an in-app notification. */
export default function SupportScreen() {
  const { t } = useTranslation();
  const user = useAuth((s) => s.user);
  const submit = useSubmitSupport();

  const [title, setTitle] = useState('');
  const [name, setName] = useState(user?.displayName ?? '');
  const [phone, setPhone] = useState(user?.phone ?? '');
  const [email, setEmail] = useState(user?.email ?? '');
  const [message, setMessage] = useState('');
  const [error, setError] = useState<string>();
  const [titleMessage, setTitleMessage] = useState<string>();
  const [nameMessage, setNameMessage] = useState<string>();
  const [phoneMessage, setPhoneMessage] = useState<string>();
  const [emailMessage, setEmailMessage] = useState<string>();
  const [messageMessage, setMessageMessage] = useState<string>();

  if (!user) {
    return (
      <Screen>
        <View style={styles.guest}>
          <AppText>{t('support.signInRequired')}</AppText>
          <Button testID="support-signin" title={t('auth.signIn')} onPress={() => router.push('/login')} style={styles.fullWidth} />
        </View>
      </Screen>
    );
  }

  const send = async () => {
    setError(undefined);
    setTitleMessage(undefined);
    setNameMessage(undefined);
    setPhoneMessage(undefined);
    setEmailMessage(undefined);
    setMessageMessage(undefined);
    if (!name.trim()) {
      setNameMessage(t('support.nameRequired'));
      return;
    }
    if (!message.trim()) {
      setMessageMessage(t('support.messageRequired'));
      return;
    }
    if (email.trim() && !isEmail(email)) {
      setEmailMessage(t('auth.emailRequired'));
      return;
    }
    try {
      await submit.mutateAsync({
        title: blankToNull(title),
        name: name.trim(),
        phone: blankToNull(phone),
        email: blankToNull(email),
        message: message.trim(),
      });
      toast.success(t('support.sent'));
      router.back();
    } catch (e) {
      setTitleMessage(fieldError(e, 'title'));
      setNameMessage(fieldError(e, 'name'));
      setPhoneMessage(fieldError(e, 'phone'));
      setEmailMessage(fieldError(e, 'email'));
      setMessageMessage(fieldError(e, 'message'));
      setError(errorMessage(e));
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <Card style={styles.faq}>
            <AppText variant="heading">{t('support.faqTitle')}</AppText>
            <AppText variant="label" tone="primary" style={styles.faqQuestion}>
              {t('support.faqQ1')}
            </AppText>
            <AppText tone="secondary">{t('support.faqA1')}</AppText>
            <AppText variant="label" tone="primary" style={styles.faqQuestion}>
              {t('support.faqQ2')}
            </AppText>
            <AppText tone="secondary">{t('support.faqA2')}</AppText>
            <AppText variant="label" tone="primary" style={styles.faqQuestion}>
              {t('support.faqQ3')}
            </AppText>
            <AppText tone="secondary">{t('support.faqA3')}</AppText>
          </Card>
          <AppText tone="secondary" style={styles.intro}>
            {t('support.intro')}
          </AppText>
          <TextField testID="support-title" label={t('support.titleLabel')} value={title} onChangeText={setTitle} error={titleMessage} maxLength={200} />
          <TextField testID="support-name" label={t('support.nameLabel')} value={name} onChangeText={setName} error={nameMessage} maxLength={100} />
          <TextField testID="support-phone" label={t('support.phoneLabel')} value={phone} onChangeText={setPhone} keyboardType="phone-pad" error={phoneMessage} maxLength={50} />
          <TextField testID="support-email" label={t('support.emailLabel')} value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" error={emailMessage} maxLength={256} />
          <TextField
            testID="support-message"
            label={t('support.messageLabel')}
            value={message}
            onChangeText={setMessage}
            error={messageMessage}
            multiline
            maxLength={2000}
          />
          {error ? (
            <AppText tone="danger" style={styles.error}>
              {error}
            </AppText>
          ) : null}
          <Button testID="support-send" title={t('support.send')} onPress={() => void send()} loading={submit.isPending} />
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl },
  faq: { marginBottom: spacing.lg },
  faqQuestion: { marginTop: spacing.md },
  intro: { marginBottom: spacing.lg },
  error: { marginBottom: spacing.md },
  guest: { padding: spacing.lg, gap: spacing.md },
  fullWidth: { alignSelf: 'stretch' },
});
