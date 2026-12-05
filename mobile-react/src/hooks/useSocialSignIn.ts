import { useState } from 'react';
import { GoogleSignin, isSuccessResponse } from '@react-native-google-signin/google-signin';
import { AccessToken, LoginManager } from 'react-native-fbsdk-next';
import { authApi } from '@/api/endpoints';
import { ApiError } from '@/api/errors';
import type { SocialProvider } from '@/api/types';
import { config } from '@/config';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';

export class SocialAuthCancelled extends Error {}
export class SocialAuthNotConfigured extends Error {}

let googleConfigured = false;

async function getGoogleIdToken(): Promise<string> {
  if (!config.googleWebClientId) throw new SocialAuthNotConfigured();
  if (!googleConfigured) {
    GoogleSignin.configure({ webClientId: config.googleWebClientId, scopes: ['profile', 'email'] });
    googleConfigured = true;
  }
  await GoogleSignin.hasPlayServices({ showPlayServicesUpdateDialog: true });
  const response = await GoogleSignin.signIn();
  if (!isSuccessResponse(response)) throw new SocialAuthCancelled();
  const token = response.data.idToken;
  if (!token) throw new ApiError(0, 'SOCIAL_TOKEN_INVALID', 'Missing id token');
  return token;
}

async function getFacebookAccessToken(): Promise<string> {
  if (!config.facebookAppId) throw new SocialAuthNotConfigured();
  const result = await LoginManager.logInWithPermissions(['public_profile', 'email']);
  if (result.isCancelled) throw new SocialAuthCancelled();
  const data = await AccessToken.getCurrentAccessToken();
  if (!data?.accessToken) throw new ApiError(0, 'SOCIAL_TOKEN_INVALID', 'Missing access token');
  return data.accessToken;
}

/**
 * Google / Facebook sign-in using the native SDKs. The provider token is sent to the API, which validates it
 * server-side and returns our own session tokens.
 */
export function useSocialSignIn() {
  const [busy, setBusy] = useState(false);
  const setSession = useAuth((s) => s.setSession);
  const language = usePreferences((s) => s.language);

  async function signIn(provider: SocialProvider): Promise<void> {
    setBusy(true);
    try {
      const token = provider === 'Google' ? await getGoogleIdToken() : await getFacebookAccessToken();
      const response = await authApi.social({ provider, token, preferredLanguage: language });
      await setSession(response);
    } finally {
      setBusy(false);
    }
  }

  return { signIn, busy };
}
