import { Platform } from 'react-native';

/**
 * App configuration. Edit the values below (or replace this file in CI) for your environment.
 *
 * - apiUrl: the Android emulator reaches the host machine through 10.0.2.2, the iOS simulator through localhost.
 *   For a physical device use your computer's LAN address, e.g. http://192.168.1.20:5555/api/v1.
 * - googleWebClientId: the OAuth *web* client id (used to obtain an id token the API can verify).
 * - facebookAppId: also configure the Facebook SDK natively as described in the README.
 */
const defaultHost = Platform.OS === 'android' ? '10.0.2.2' : 'localhost';

export const config = {
  apiUrl: `http://${defaultHost}:5555/api/v1`,
  requestTimeoutMs: 20000,
  pageSize: 20,
  googleWebClientId: '',
  facebookAppId: '',
};
