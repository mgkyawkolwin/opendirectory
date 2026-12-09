import { Platform } from 'react-native';

/**
 * API base URL. Override with EXPO_PUBLIC_API_URL (e.g. https://api.example.com/api/v1).
 * The Android emulator reaches the host machine through 10.0.2.2.
 */
// const defaultHost = Platform.OS === 'android' ? '10.0.2.2' : 'http://192.168.15.3:5555';
const defaultHost = 'https://api.opendirectory.app';

export const config = {
  apiUrl: process.env.EXPO_PUBLIC_API_URL ?? `${defaultHost}/api/v1`,
  requestTimeoutMs: 20000,
  pageSize: 20,
  googleClientId: process.env.EXPO_PUBLIC_GOOGLE_CLIENT_ID ?? '',
  facebookAppId: process.env.EXPO_PUBLIC_FACEBOOK_APP_ID ?? '',
  appScheme: 'obd',
  /** Support contact shown on the claim screen. Leave empty to hide the matching button. */
  supportPhone: process.env.EXPO_PUBLIC_SUPPORT_PHONE ?? '',
  supportEmail: process.env.EXPO_PUBLIC_SUPPORT_EMAIL ?? '',
};
