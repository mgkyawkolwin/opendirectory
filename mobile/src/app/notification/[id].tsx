import React, { useEffect } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { router, useLocalSearchParams } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Card, Screen } from '@/components/Layout';
import { ErrorState, Loading } from '@/components/StateViews';
import { useMarkRead, useNotification } from '@/hooks/useNotifications';
import { spacing, useTheme } from '@/theme';
import { errorMessage } from '@/utils/errors';
import { isRejection, notificationIcon } from '@/utils/status';

export default function NotificationDetailScreen() {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const { id } = useLocalSearchParams<{ id: string }>();
  const notification = useNotification(id);
  const markRead = useMarkRead();

  // Opening a message marks it as read (this also refreshes the bell badge).
  const unread = notification.data ? !notification.data.isRead : false;
  const { mutate } = markRead;
  useEffect(() => {
    if (id && unread) mutate(id);
  }, [id, unread, mutate]);

  if (notification.isLoading) {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (notification.isError || !notification.data) {
    return (
      <Screen>
        <ErrorState message={errorMessage(notification.error)} onRetry={() => void notification.refetch()} />
      </Screen>
    );
  }

  const data = notification.data;
  const icon = notificationIcon(data.type);
  const tint = icon.tone === 'success' ? colors.success : icon.tone === 'danger' ? colors.danger : colors.primary;
  const soft = icon.tone === 'success' ? colors.successSoft : icon.tone === 'danger' ? colors.dangerSoft : colors.primarySoft;
  const rejection = isRejection(data.type);

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <ScrollView contentContainerStyle={styles.content}>
        <Card style={styles.card}>
          <View style={styles.header}>
            <View style={[styles.icon, { backgroundColor: soft }]}>
              <Ionicons name={icon.name} size={26} color={tint} />
            </View>
            <AppText variant="heading" style={styles.title} testID="notification-title">
              {data.title}
            </AppText>
          </View>
          <AppText variant="caption" tone="secondary">
            {t('notifications.received')}: {new Date(data.createdAt).toLocaleString()}
          </AppText>
          <AppText testID="notification-message">{data.message}</AppText>
          {data.reason ? (
            <View style={[styles.reason, { backgroundColor: rejection ? colors.dangerSoft : colors.surfaceAlt }]}>
              <AppText variant="label" tone={rejection ? 'danger' : 'secondary'}>
                {t(rejection ? 'notifications.reason' : 'notifications.comment')}
              </AppText>
              <AppText testID="notification-reason">{data.reason}</AppText>
            </View>
          ) : null}
          {data.type === 'VerificationRejected' ? (
            <Button testID="notification-verify-again" title={t('verify.again')} icon="shield-checkmark-outline" onPress={() => router.push('/verify')} />
          ) : null}
        </Card>
      </ScrollView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { padding: spacing.lg, paddingBottom: spacing.xxl },
  card: { gap: spacing.md },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  icon: { width: 48, height: 48, borderRadius: 24, alignItems: 'center', justifyContent: 'center' },
  title: { flex: 1 },
  reason: { padding: spacing.md, borderRadius: 12, gap: spacing.xs },
});
