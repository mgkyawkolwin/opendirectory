import React, { useCallback } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { router, useFocusEffect } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { authApi } from '@/api/endpoints';
import type { VerificationStatus } from '@/api/types';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Avatar, Badge } from '@/components/Chips';
import { Card, Screen } from '@/components/Layout';
import { ME_SYNC_KEY } from '@/hooks/useHelpers';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { alert } from '@/utils/alert';
import { verificationTone } from '@/utils/status';

export default function ProfileScreen() {
  const { t } = useTranslation();
  const user = useAuth((s) => s.user);
  const queryClient = useQueryClient();

  // Pick up a verification decision (or any other change) as soon as the tab is shown again.
  useFocusEffect(
    useCallback(() => {
      if (useAuth.getState().user) void queryClient.invalidateQueries({ queryKey: ME_SYNC_KEY });
    }, [queryClient]),
  );

  const signOut = () =>
    alert(t('auth.signOut'), t('auth.signOutConfirm'), [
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

  const status: VerificationStatus = user?.verificationStatus ?? 'Unverified';
  const canVerify = status === 'Unverified' || status === 'Rejected';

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
                {user.username ? (
                  <AppText tone="secondary" numberOfLines={1} testID="profile-username">
                    @{user.username}
                  </AppText>
                ) : null}
                {user.email ? (
                  <AppText tone="secondary" numberOfLines={1}>
                    {user.email}
                  </AppText>
                ) : null}
              </View>
            </Card>

            <Card style={styles.verification}>
              <View style={styles.verificationHeader}>
                <AppText variant="label">{t('profile.verifyTitle')}</AppText>
                <Badge label={t(`verify.status_${status}`)} tone={verificationTone[status]} />
              </View>
              {status === 'Pending' ? (
                <AppText tone="secondary" variant="caption">
                  {t('verify.pendingNote')}
                </AppText>
              ) : null}
              {status === 'Rejected' && user.verificationNote ? (
                <AppText tone="danger" variant="caption">
                  {t('verify.note')}: {user.verificationNote}
                </AppText>
              ) : null}
              {canVerify ? (
                <Button
                  testID="verify-account"
                  title={status === 'Rejected' ? t('verify.again') : t('verify.button')}
                  icon="shield-checkmark-outline"
                  variant="secondary"
                  onPress={() => router.push('/verify')}
                />
              ) : null}
            </Card>

            <Button title={t('profile.addBusiness')} icon="add-circle-outline" onPress={() => router.push('/business/form')} />
            <Button title={t('profile.myBusinesses')} icon="storefront-outline" variant="secondary" onPress={() => router.push('/my-businesses')} />
            <Button title={t('profile.editProfile')} icon="create-outline" variant="outline" onPress={() => router.push('/edit-profile')} />
            <Button testID="signout" title={t('auth.signOut')} icon="log-out-outline" variant="danger" onPress={signOut} />
          </>
        ) : (
          <Card style={styles.guest}>
            <Ionicons name="person-circle-outline" size={56} color="#8A94A8" />
            <AppText variant="heading">{t('profile.guestTitle')}</AppText>
            <AppText tone="secondary" style={styles.center}>
              {t('profile.guestSubtitle')}
            </AppText>
            <Button testID="profile-signin" title={t('auth.signIn')} onPress={() => router.push('/login')} style={styles.fullWidth} />
            <Button title={t('auth.signUp')} variant="outline" onPress={() => router.push('/register')} style={styles.fullWidth} />
          </Card>
        )}
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg, gap: spacing.md },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.lg },
  identityText: { flex: 1, gap: 2 },
  verification: { gap: spacing.sm },
  verificationHeader: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  guest: { alignItems: 'center', gap: spacing.md },
  center: { textAlign: 'center' },
  fullWidth: { alignSelf: 'stretch' },
});
