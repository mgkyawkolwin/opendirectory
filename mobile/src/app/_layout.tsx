import React, { useEffect, useState } from 'react';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { useTranslation } from 'react-i18next';
import { useSyncMe } from '@/hooks/useHelpers';
import { ToastHost } from '@/components/Toast';
import { syncLanguage } from '@/i18n';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { useTheme } from '@/theme';

function useAppQueryClient() {
  const [client] = useState(
    () =>
      new QueryClient({
        defaultOptions: { queries: { retry: 1, staleTime: 30_000, refetchOnWindowFocus: false } },
      }),
  );
  return client;
}

function ThemedStack() {
  const { t } = useTranslation();
  const { colors, isDark } = useTheme();
  useSyncMe();

  return (
    <>
      <StatusBar style={isDark ? 'light' : 'dark'} />
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: colors.surface },
          headerTintColor: colors.text,
          headerTitleStyle: { fontWeight: '700' },
          contentStyle: { backgroundColor: colors.background },
        }}
      >
        <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
        <Stack.Screen name="login" options={{ title: t('titles.login'), presentation: 'modal' }} />
        <Stack.Screen name="register" options={{ title: t('titles.register') }} />
        <Stack.Screen name="business/[id]" options={{ title: t('titles.business') }} />
        <Stack.Screen name="business/form" options={{ title: t('titles.addBusiness') }} />
        <Stack.Screen name="my-businesses" options={{ title: t('titles.myBusinesses') }} />
        <Stack.Screen name="edit-profile" options={{ title: t('titles.editProfile') }} />
        <Stack.Screen name="settings" options={{ title: t('titles.settings') }} />
        <Stack.Screen name="verify" options={{ title: t('titles.verify') }} />
        <Stack.Screen name="claim/[id]" options={{ title: t('titles.claim') }} />
        <Stack.Screen name="notifications" options={{ title: t('titles.notifications') }} />
        <Stack.Screen name="notification/[id]" options={{ title: t('titles.notification') }} />
        <Stack.Screen name="support" options={{ title: t('titles.support') }} />
      </Stack>
    </>
  );
}

export default function RootLayout() {
  const queryClient = useAppQueryClient();
  const prefsReady = usePreferences((s) => s.hydrated);
  const authReady = useAuth((s) => s.hydrated);
  const userId = useAuth((s) => s.user?.id ?? null);

  useEffect(() => {
    void usePreferences
      .getState()
      .hydrate()
      .then(() => syncLanguage(usePreferences.getState().language));
    void useAuth.getState().hydrate();
  }, []);

  // Per-user data (liked / favorite flags, my businesses) must be reloaded when the account changes.
  useEffect(() => {
    void queryClient.invalidateQueries();
  }, [userId, queryClient]);

  if (!prefsReady || !authReady) return null;

  return (
    <SafeAreaProvider>
      <QueryClientProvider client={queryClient}>
        <ThemedStack />
        <ToastHost />
      </QueryClientProvider>
    </SafeAreaProvider>
  );
}
