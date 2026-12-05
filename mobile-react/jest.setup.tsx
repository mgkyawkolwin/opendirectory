import React from "react";
/* Global Jest setup: mock native modules that have no JS implementation in tests. */
jest.mock('react-native-keychain', () => {
  const store = new Map<string, string>();
  return {
    getGenericPassword: async ({ service }: { service: string }) =>
      store.has(service) ? { username: service, password: store.get(service) } : false,
    setGenericPassword: async (_user: string, password: string, { service }: { service: string }) => {
      store.set(service, password);
      return { service, storage: 'mock' };
    },
    resetGenericPassword: async ({ service }: { service: string }) => {
      store.delete(service);
      return true;
    },
  };
});

jest.mock('@react-native-google-signin/google-signin', () => ({
  GoogleSignin: { configure: jest.fn(), hasPlayServices: jest.fn(), signIn: jest.fn() },
  isSuccessResponse: jest.fn(),
}));

jest.mock('react-native-fbsdk-next', () => ({
  AccessToken: { getCurrentAccessToken: jest.fn() },
  LoginManager: { logInWithPermissions: jest.fn() },
}));

jest.mock('@react-native-vector-icons/ionicons/static', () => {
  const { Text } = require('react-native');
  return { Ionicons: ({ name, testID }: { name: string; testID?: string }) => <Text testID={testID}>{name}</Text> };
});

jest.mock('react-native-safe-area-context', () => {
  const inset = { top: 0, right: 0, bottom: 0, left: 0 };
  const { View } = require('react-native');
  return {
    SafeAreaProvider: ({ children }: { children: unknown }) => children,
    SafeAreaView: View,
    useSafeAreaInsets: () => inset,
    SafeAreaInsetsContext: { Consumer: ({ children }: { children: (i: typeof inset) => unknown }) => children(inset) },
  };
});
