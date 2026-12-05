import { useEffect, useState } from 'react';
import { Alert } from 'react-native';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/store/auth';
import { navigationRef } from '@/navigation/types';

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
    Alert.alert(t('auth.loginRequiredTitle'), t('auth.loginRequiredMessage'), [
      { text: t('common.cancel'), style: 'cancel' },
      { text: t('auth.signIn'), onPress: () => navigationRef.navigate('Login') },
    ]);
    return false;
  };
}
