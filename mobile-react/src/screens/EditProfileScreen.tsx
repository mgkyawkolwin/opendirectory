import React, { useState } from 'react';
import { useAppNavigation } from '@/navigation/types';
import { Alert, ScrollView, StyleSheet } from 'react-native';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { userApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Screen } from '@/components/Layout';
import { LanguageSelect } from '@/components/PreferenceSelects';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { spacing } from '@/theme';
import { errorMessage, fieldError } from '@/utils/errors';

export default function EditProfileScreen() {
  const navigation = useAppNavigation();
  const { t } = useTranslation();
  const language = usePreferences((s) => s.language);
  const setUser = useAuth((s) => s.setUser);

  // Always load the latest copy first: its rowVersion is the optimistic-concurrency token for the update.
  const me = useQuery({ queryKey: ['me'], queryFn: () => userApi.me(), gcTime: 0 });
  const [displayName, setDisplayName] = useState('');
  const [error, setError] = useState<string>();
  const [fieldMessage, setFieldMessage] = useState<string>();
  const [busy, setBusy] = useState(false);

  const [initialized, setInitialized] = useState(false);
  if (me.data && !initialized) {
    setInitialized(true);
    setDisplayName(me.data.displayName);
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
    if (!displayName.trim()) {
      setFieldMessage(t('auth.nameRequired'));
      return;
    }
    setBusy(true);
    try {
      const updated = await userApi.update({
        displayName: displayName.trim(),
        avatarUrl: me.data.avatarUrl,
        preferredLanguage: language,
        rowVersion: me.data.rowVersion,
      });
      setUser(updated);
      Alert.alert(t('profile.saved'));
      navigation.goBack();
    } catch (e) {
      setFieldMessage(fieldError(e, 'displayName'));
      setError(errorMessage(e));
      void me.refetch();
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
        <TextField testID="profile-displayname" label={t('auth.displayName')} value={displayName} onChangeText={setDisplayName} error={fieldMessage} maxLength={100} />
        <TextField label={t('auth.email')} value={me.data.email} editable={false} />
        <LanguageSelect label={t('profile.language')} />
        {error ? (
          <AppText tone="danger" style={styles.error}>
            {error}
          </AppText>
        ) : null}
        <Button testID="profile-save" title={t('common.save')} onPress={() => void save()} loading={busy} />
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg },
  error: { marginBottom: spacing.md },
});
