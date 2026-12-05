import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';

/**
 * Small key/value storage. Uses the secure keychain/keystore on devices and falls back to
 * localStorage / memory on web and when the native module is unavailable (e.g. tests).
 */
const memory = new Map<string, string>();

const useLocalStorage = Platform.OS === 'web' && typeof localStorage !== 'undefined';

export const storage = {
  async get(key: string): Promise<string | null> {
    try {
      if (useLocalStorage) return localStorage.getItem(key);
      return await SecureStore.getItemAsync(key);
    } catch {
      return memory.get(key) ?? null;
    }
  },

  async set(key: string, value: string): Promise<void> {
    try {
      if (useLocalStorage) localStorage.setItem(key, value);
      else await SecureStore.setItemAsync(key, value);
    } catch {
      memory.set(key, value);
    }
  },

  async remove(key: string): Promise<void> {
    try {
      if (useLocalStorage) localStorage.removeItem(key);
      else await SecureStore.deleteItemAsync(key);
    } catch {
      memory.delete(key);
    }
  },
};
