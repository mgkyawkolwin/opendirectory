import { useState } from 'react';
import * as AuthSession from 'expo-auth-session';
import * as WebBrowser from 'expo-web-browser';
import { authApi } from '@/api/endpoints';
import { ApiError } from '@/api/errors';
import type { SocialProvider } from '@/api/types';
import { config } from '@/config';
import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';

WebBrowser.maybeCompleteAuthSession();

export class SocialAuthCancelled extends Error {}
export class SocialAuthNotConfigured extends Error {}

const facebookDiscovery: AuthSession.DiscoveryDocument = {
  authorizationEndpoint: 'https://www.facebook.com/v19.0/dialog/oauth',
  tokenEndpoint: 'https://graph.facebook.com/v19.0/oauth/access_token',
};

/**
 * Google / Facebook sign-in using the system browser (expo-auth-session). The provider token is sent to
 * the API, which validates it server-side and returns our own session tokens.
 *
 * Client ids come from EXPO_PUBLIC_GOOGLE_CLIENT_ID and EXPO_PUBLIC_FACEBOOK_APP_ID.
 */
export function useSocialSignIn() {
  const [busy, setBusy] = useState(false);
  const setSession = useAuth((s) => s.setSession);
  const language = usePreferences((s) => s.language);

  const redirectUri = AuthSession.makeRedirectUri({ scheme: config.appScheme, path: 'auth' });
  const googleDiscovery = AuthSession.useAutoDiscovery('https://accounts.google.com');
  const [nonce] = useState(() => Math.random().toString(36).slice(2) + Date.now().toString(36));

  const [googleRequest, , promptGoogle] = AuthSession.useAuthRequest(
    {
      clientId: config.googleClientId,
      redirectUri,
      scopes: ['openid', 'profile', 'email'],
      responseType: AuthSession.ResponseType.IdToken,
      usePKCE: false,
      extraParams: { nonce },
    },
    googleDiscovery,
  );

  const [facebookRequest, , promptFacebook] = AuthSession.useAuthRequest(
    {
      clientId: config.facebookAppId,
      redirectUri,
      scopes: ['public_profile', 'email'],
      responseType: AuthSession.ResponseType.Token,
      usePKCE: false,
    },
    facebookDiscovery,
  );

  async function signIn(provider: SocialProvider): Promise<void> {
    const configured = provider === 'Google' ? !!config.googleClientId : !!config.facebookAppId;
    if (!configured) throw new SocialAuthNotConfigured();

    setBusy(true);
    try {
      const request = provider === 'Google' ? googleRequest : facebookRequest;
      const prompt = provider === 'Google' ? promptGoogle : promptFacebook;
      if (!request) throw new SocialAuthNotConfigured();

      const result = await prompt();
      if (result.type !== 'success') {
        if (result.type === 'error') throw new ApiError(0, 'SOCIAL_TOKEN_INVALID', result.error?.message ?? 'Sign-in failed');
        throw new SocialAuthCancelled();
      }

      const token = provider === 'Google' ? result.params.id_token : result.params.access_token;
      if (!token) throw new ApiError(0, 'SOCIAL_TOKEN_INVALID', 'Missing token');

      const response = await authApi.social({ provider, token, preferredLanguage: language });
      await setSession(response);
    } finally {
      setBusy(false);
    }
  }

  return { signIn, busy };
}
