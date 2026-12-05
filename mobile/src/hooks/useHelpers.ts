import { useEffect, useState } from 'react';
import { router } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { userApi } from '@/api/endpoints';
import { useAuth } from '@/store/auth';
import { alert } from '@/utils/alert';

export function useDebounced<T>(value: T, delayMs = 400): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const handle = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(handle);
  }, [value, delayMs]);
  return debounced;
}

/**
 * Returns a guard for features that need an account. When the user is a guest it offers to sign in
 * and returns false, so callers can simply `if (!requireAuth()) return;`.
 */
export function useRequireAuth() {
  const { t } = useTranslation();
  const signedIn = useAuth((s) => s.user !== null);

  return () => {
    if (signedIn) return true;
    alert(t('auth.loginRequiredTitle'), t('auth.loginRequiredMessage'), [
      { text: t('common.cancel'), style: 'cancel' },
      { text: t('auth.signIn'), onPress: () => router.push('/login') },
    ]);
    return false;
  };
}

export const ME_SYNC_KEY = ['me', 'sync'] as const;

/**
 * Keeps the stored profile fresh: verification results, new avatar links (they are short-lived signed
 * URLs) and edits made elsewhere. Mount once inside the QueryClientProvider.
 */
export function useSyncMe() {
  const signedIn = useAuth((s) => s.user !== null);
  const setUser = useAuth((s) => s.setUser);
  const me = useQuery({ queryKey: ME_SYNC_KEY, queryFn: () => userApi.me(), enabled: signedIn, staleTime: 60_000 });

  useEffect(() => {
    if (me.data) setUser(me.data);
  }, [me.data, setUser]);
}
