import React, { useEffect, useState } from 'react';
import { StatusBar } from 'react-native';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { syncLanguage } from '@/i18n';
import { RootNavigator } from '@/navigation/RootNavigator';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { useTheme } from '@/theme';

function ThemedStatusBar() {
  const { isDark } = useTheme();
  return <StatusBar barStyle={isDark ? 'light-content' : 'dark-content'} />;
}

export default function App() {
  const [queryClient] = useState(
    () => new QueryClient({ defaultOptions: { queries: { retry: 1, staleTime: 30_000, refetchOnWindowFocus: false } } }),
  );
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
        <ThemedStatusBar />
        <RootNavigator />
      </QueryClientProvider>
    </SafeAreaProvider>
  );
}
