import React from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { router } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import type { AppNotification } from '@/api/types';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { Card, Screen } from '@/components/Layout';
import { PagedList } from '@/components/PagedList';
import { useMarkAllRead, useNotifications } from '@/hooks/useNotifications';
import { useAuth } from '@/store/auth';
import { spacing, useTheme } from '@/theme';
import { notificationIcon, isRejection } from '@/utils/status';

function NotificationRow({ item }: { item: AppNotification }) {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const icon = notificationIcon(item.type);
  const tint = icon.tone === 'success' ? colors.success : icon.tone === 'danger' ? colors.danger : colors.primary;
  const soft = icon.tone === 'success' ? colors.successSoft : icon.tone === 'danger' ? colors.dangerSoft : colors.primarySoft;

  return (
    <Pressable
      testID={`notification-row-${item.id}`}
      accessibilityRole="button"
      onPress={() => router.push({ pathname: '/notification/[id]', params: { id: item.id } })}
      style={({ pressed }) => [{ opacity: pressed ? 0.85 : 1 }, styles.row]}
    >
      <Card style={styles.card}>
        <View style={[styles.icon, { backgroundColor: soft }]}>
          <Ionicons name={icon.name} size={22} color={tint} />
        </View>
        <View style={styles.text}>
          <AppText variant="label" numberOfLines={1} style={item.isRead ? undefined : styles.unreadTitle}>
            {item.title}
          </AppText>
          <AppText variant="caption" tone="secondary" numberOfLines={2}>
            {item.message}
          </AppText>
          {item.reason ? (
            <AppText variant="caption" tone={isRejection(item.type) ? 'danger' : 'secondary'} numberOfLines={2}>
              {t(isRejection(item.type) ? 'notifications.reason' : 'notifications.comment')}: {item.reason}
            </AppText>
          ) : null}
          <AppText variant="caption" tone="secondary">
            {new Date(item.createdAt).toLocaleString()}
          </AppText>
        </View>
        {item.isRead ? null : <View testID={`notification-unread-${item.id}`} style={[styles.dot, { backgroundColor: colors.primary }]} />}
      </Card>
    </Pressable>
  );
}

export default function NotificationsScreen() {
  const { t } = useTranslation();
  const user = useAuth((s) => s.user);
  const notifications = useNotifications(!!user);
  const markAll = useMarkAllRead();
  const hasUnread = notifications.items.some((n) => !n.isRead);

  if (!user) {
    return (
      <Screen>
        <Card style={styles.guest}>
          <Ionicons name="notifications-outline" size={56} color="#8A94A8" />
          <AppText variant="heading">{t('notifications.guestTitle')}</AppText>
          <AppText tone="secondary" style={styles.center}>
            {t('notifications.guestMessage')}
          </AppText>
          <Button testID="notifications-signin" title={t('auth.signIn')} onPress={() => router.push('/login')} style={styles.fullWidth} />
        </Card>
      </Screen>
    );
  }

  return (
    <Screen>
      <PagedList
        testID="notifications-list"
        data={notifications.items}
        query={notifications}
        keyExtractor={(n) => n.id}
        emptyIcon="notifications-outline"
        emptyTitle={t('notifications.empty')}
        emptyMessage={t('notifications.emptyHint')}
        header={
          hasUnread ? (
            <Button
              testID="notifications-mark-all"
              title={t('notifications.markAllRead')}
              icon="checkmark-done-outline"
              variant="ghost"
              onPress={() => markAll.mutate()}
              loading={markAll.isPending}
              style={styles.markAll}
            />
          ) : null
        }
        renderItem={({ item }) => <NotificationRow item={item} />}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { marginBottom: spacing.md },
  card: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  icon: { width: 44, height: 44, borderRadius: 22, alignItems: 'center', justifyContent: 'center' },
  text: { flex: 1, gap: 2 },
  unreadTitle: { fontWeight: '700' },
  dot: { width: 10, height: 10, borderRadius: 5 },
  markAll: { alignSelf: 'flex-end', marginBottom: spacing.sm },
  guest: { margin: spacing.lg, alignItems: 'center', gap: spacing.md },
  center: { textAlign: 'center' },
  fullWidth: { alignSelf: 'stretch' },
});
