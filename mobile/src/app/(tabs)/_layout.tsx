import React from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { router, Tabs } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
import { AppText } from '@/components/AppText';
import { useUnreadCount } from '@/hooks/useNotifications';
import { useTheme } from '@/theme';

type IconName = keyof typeof Ionicons.glyphMap;

const icons: Record<string, [IconName, IconName]> = {
  index: ['home', 'home-outline'],
  explore: ['search', 'search-outline'],
  favorites: ['heart', 'heart-outline'],
  claims: ['document-text', 'document-text-outline'],
  profile: ['person', 'person-outline'],
};

/** Bell (in-app messages, with an unread badge) shown to the left of the settings icon. */
function HeaderActions() {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const unread = useUnreadCount();

  return (
    <View style={styles.actions}>
      <Pressable
        testID="open-notifications"
        accessibilityRole="button"
        accessibilityLabel={t('notifications.bell')}
        hitSlop={8}
        onPress={() => router.push('/notifications')}
      >
        <Ionicons name="notifications-outline" size={24} color={colors.text} />
        {unread > 0 ? (
          <View testID="notifications-badge" style={[styles.badge, { backgroundColor: colors.danger }]}>
            <AppText variant="caption" style={styles.badgeText}>
              {unread > 99 ? '99+' : String(unread)}
            </AppText>
          </View>
        ) : null}
      </Pressable>
      <Pressable
        testID="open-settings"
        accessibilityRole="button"
        accessibilityLabel={t('titles.settings')}
        hitSlop={8}
        onPress={() => router.push('/settings')}
      >
        <Ionicons name="settings-outline" size={24} color={colors.text} />
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', alignItems: 'center', gap: 18, marginRight: 16 },
  badge: {
    position: 'absolute',
    top: -6,
    right: -8,
    minWidth: 16,
    height: 16,
    borderRadius: 8,
    paddingHorizontal: 3,
    alignItems: 'center',
    justifyContent: 'center',
  },
  badgeText: { color: '#FFFFFF', fontSize: 10, lineHeight: 12, fontWeight: '700' },
});

export default function TabsLayout() {
  const { t } = useTranslation();
  const { colors } = useTheme();

  return (
    <Tabs
      screenOptions={({ route }) => ({
        headerStyle: { backgroundColor: colors.surface },
        headerTintColor: colors.text,
        headerTitleStyle: { fontWeight: '700' },
        headerRight: () => <HeaderActions />,
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.textSecondary,
        tabBarStyle: { backgroundColor: colors.surface, borderTopColor: colors.border },
        sceneStyle: { backgroundColor: colors.background },
        tabBarIcon: ({ focused, color, size }) => {
          const [filled, outline] = icons[route.name] ?? ['ellipse', 'ellipse-outline'];
          return <Ionicons name={focused ? filled : outline} size={size} color={color as string} />;
        },
      })}
    >
      <Tabs.Screen name="index" options={{ title: t('tabs.home'), headerTitle: t('common.appName') }} />
      <Tabs.Screen name="explore" options={{ title: t('tabs.explore') }} />
      <Tabs.Screen name="favorites" options={{ title: t('tabs.favorites') }} />
      <Tabs.Screen name="claims" options={{ title: t('tabs.claims') }} />
      <Tabs.Screen name="profile" options={{ title: t('tabs.profile') }} />
    </Tabs>
  );
}
