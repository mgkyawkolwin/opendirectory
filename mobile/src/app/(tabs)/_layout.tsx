import React from 'react';
import { Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { router, Tabs } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useTranslation } from 'react-i18next';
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

/** Bell (in-app messages, with a red dot while there are unread ones) shown to the left of the settings icon. */
function HeaderActions() {
  const { t } = useTranslation();
  const { colors } = useTheme();
  const unread = useUnreadCount();

  return (
    <View style={styles.actions}>
      <Pressable
        testID="open-support"
        accessibilityRole="button"
        accessibilityLabel={t('titles.support')}
        hitSlop={8}
        onPress={() => router.push('/support')}
      >
        <Ionicons name="headset-outline" size={24} color={colors.text} />
      </Pressable>
      <Pressable
        testID="open-notifications"
        accessibilityRole="button"
        accessibilityLabel={t('notifications.bell')}
        hitSlop={8}
        onPress={() => router.push('/notifications')}
      >
        <Ionicons name="notifications-outline" size={24} color={colors.text} />
        {unread > 0 ? <View testID="notifications-dot" style={[styles.dot, { backgroundColor: colors.danger, borderColor: colors.surface }]} /> : null}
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

function AppHeaderTitle({ title }: { title: string }) {
  const { colors } = useTheme();

  return (
    <View style={styles.appTitle}>
      <Image
        testID="app-header-logo"
        source={require('../../../assets/logo.png')}
        style={styles.appLogo}
        resizeMode="contain"
        accessibilityLabel="Open Directory"
        accessibilityIgnoresInvertColors
      />
      <Text style={[styles.appTitleText, { color: colors.text }]} numberOfLines={1}>{title}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', alignItems: 'center', gap: 18, marginRight: 16 },
  dot: { position: 'absolute', top: -2, right: -2, width: 10, height: 10, borderRadius: 5, borderWidth: 1.5 },
  appTitle: { flexDirection: 'row', alignItems: 'center', gap: 8 },
  appLogo: { width: 32, height: 32 },
  appTitleText: { fontSize: 18, fontWeight: '700', lineHeight: 22 },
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
      <Tabs.Screen
        name="index"
        options={{
          title: t('tabs.home'),
          headerTitle: () => <AppHeaderTitle title={t('common.appName')} />,
        }}
      />
      <Tabs.Screen name="explore" options={{ title: t('tabs.explore') }} />
      <Tabs.Screen name="favorites" options={{ title: t('tabs.favorites') }} />
      <Tabs.Screen name="claims" options={{ title: t('tabs.claims') }} />
      <Tabs.Screen name="profile" options={{ title: t('tabs.profile') }} />
    </Tabs>
  );
}
