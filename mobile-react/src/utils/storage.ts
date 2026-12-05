import * as Keychain from 'react-native-keychain';

/**
 * Small key/value storage backed by the iOS Keychain / Android Keystore (react-native-keychain).
 * Each key is stored as its own generic-password "service". Falls back to memory if the native module fails.
 */
const memory = new Map<string, string>();

export const storage = {
  async get(key: string): Promise<string | null> {
    try {
      const result = await Keychain.getGenericPassword({ service: key });
      return result ? result.password : null;
    } catch {
      return memory.get(key) ?? null;
    }
  },

  async set(key: string, value: string): Promise<void> {
    try {
      await Keychain.setGenericPassword(key, value, { service: key });
    } catch {
      memory.set(key, value);
    }
  },

  async remove(key: string): Promise<void> {
    try {
      await Keychain.resetGenericPassword({ service: key });
    } catch {
      memory.delete(key);
    }
  },
};
