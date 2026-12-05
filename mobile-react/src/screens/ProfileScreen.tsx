import React from 'react';
import { useAppNavigation } from '@/navigation/types';
import { Alert, ScrollView, StyleSheet, View } from 'react-native';
import { version } from '../../package.json';
import { Ionicons } from '@/components/Icon';
import { useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Avatar } from '@/components/Chips';
import { Card, Screen } from '@/components/Layout';
import { LanguageSelect, ThemeSelect } from '@/components/PreferenceSelects';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';

export default function ProfileScreen() {
  const navigation = useAppNavigation();
  const { t } = useTranslation();
  const user = useAuth((s) => s.user);
  const queryClient = useQueryClient();

  const signOut = () =>
    Alert.alert(t('auth.signOut'), t('auth.signOutConfirm'), [
      { text: t('common.cancel'), style: 'cancel' },
      {
        text: t('auth.signOut'),
        style: 'destructive',
        onPress: async () => {
          const { refreshToken, clear } = useAuth.getState();
          if (refreshToken) await authApi.logout(refreshToken).catch(() => undefined);
          await clear();
          queryClient.clear();
        },
      },
    ]);

  return (
    <Screen>
      <ScrollView contentContainerStyle={styles.content}>
        {user ? (
          <>
            <Card style={styles.identity}>
              <Avatar name={user.displayName} uri={user.avatarUrl} size={64} />
              <View style={styles.identityText}>
                <AppText variant="heading" numberOfLines={1} testID="profile-name">
                  {user.displayName}
                </AppText>
                <AppText tone="secondary" numberOfLines={1}>
                  {user.email}
                </AppText>
              </View>
            </Card>

            <Button title={t('profile.addBusiness')} icon="add-circle-outline" onPress={() => navigation.navigate('BusinessForm')} />
            <Button title={t('profile.myBusinesses')} icon="storefront-outline" variant="secondary" onPress={() => navigation.navigate('MyBusinesses')} />
            <Button title={t('profile.editProfile')} icon="create-outline" variant="outline" onPress={() => navigation.navigate('EditProfile')} />
          </>
        ) : (
          <Card style={styles.guest}>
            <Ionicons name="person-circle-outline" size={56} color="#8A94A8" />
            <AppText variant="heading">{t('profile.guestTitle')}</AppText>
            <AppText tone="secondary" style={styles.center}>
              {t('profile.guestSubtitle')}
            </AppText>
            <Button testID="profile-signin" title={t('auth.signIn')} onPress={() => navigation.navigate('Login')} style={styles.fullWidth} />
            <Button title={t('auth.signUp')} variant="outline" onPress={() => navigation.navigate('Register')} style={styles.fullWidth} />
          </Card>
        )}

        <AppText variant="heading" style={styles.section}>
          {t('profile.settings')}
        </AppText>
        <LanguageSelect label={t('profile.language')} />
        <ThemeSelect label={t('profile.theme')} />

        {user ? <Button testID="signout" title={t('auth.signOut')} icon="log-out-outline" variant="danger" onPress={signOut} /> : null}

        <AppText variant="caption" tone="secondary" style={styles.version}>
          {t('profile.version')} {version}
        </AppText>
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg, gap: spacing.md },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.lg },
  identityText: { flex: 1, gap: 2 },
  guest: { alignItems: 'center', gap: spacing.md },
  center: { textAlign: 'center' },
  fullWidth: { alignSelf: 'stretch' },
  section: { marginTop: spacing.lg },
  version: { textAlign: 'center', marginTop: spacing.lg },
});
