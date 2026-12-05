import { useAuth } from '@/store/auth';
import { usePreferences } from '@/store/preferences';
import { storage } from '@/utils/storage';
import type { AuthResponse } from '@/api/types';

const response: AuthResponse = {
  accessToken: 'a',
  refreshToken: 'r',
  accessTokenExpiresAt: '2030-01-01T00:00:00Z',
  user: { id: 'u', email: 'e@x.com', displayName: 'E', avatarUrl: null, role: 'User', preferredLanguage: 'en', isActive: true, rowVersion: 3 },
};

describe('auth store', () => {
  beforeEach(async () => {
    await useAuth.getState().clear();
    useAuth.setState({ hydrated: false });
  });

  it('persists the session and restores it on hydrate', async () => {
    await useAuth.getState().setSession(response);
    useAuth.setState({ user: null, accessToken: null, refreshToken: null });

    await useAuth.getState().hydrate();

    expect(useAuth.getState().user?.email).toBe('e@x.com');
    expect(useAuth.getState().accessToken).toBe('a');
    expect(useAuth.getState().hydrated).toBe(true);
  });

  it('clears the session and the stored copy', async () => {
    await useAuth.getState().setSession(response);
    await useAuth.getState().clear();
    expect(useAuth.getState().user).toBeNull();
    expect(await storage.get('obd.session')).toBeNull();
  });

  it('ignores corrupted stored data', async () => {
    await storage.set('obd.session', '{not json');
    await useAuth.getState().hydrate();
    expect(useAuth.getState().user).toBeNull();
    expect(useAuth.getState().hydrated).toBe(true);
  });

  it('updates the cached user', async () => {
    await useAuth.getState().setSession(response);
    useAuth.getState().setUser({ ...response.user, displayName: 'New', rowVersion: 4 });
    expect(useAuth.getState().user?.displayName).toBe('New');
  });
});

describe('preferences store', () => {
  it('persists language and theme and restores them', async () => {
    usePreferences.getState().setLanguage('my');
    usePreferences.getState().setThemeMode('dark');
    await new Promise((r) => setTimeout(r, 0));

    usePreferences.setState({ language: 'en', themeMode: 'system', hydrated: false });
    await usePreferences.getState().hydrate();

    expect(usePreferences.getState().language).toBe('my');
    expect(usePreferences.getState().themeMode).toBe('dark');
    expect(usePreferences.getState().hydrated).toBe(true);
  });

  it('falls back to defaults for invalid stored values', async () => {
    await storage.set('obd.preferences', JSON.stringify({ language: 'xx', themeMode: 'neon' }));
    await usePreferences.getState().hydrate();
    expect(usePreferences.getState().language).toBe('en');
    expect(usePreferences.getState().themeMode).toBe('system');
  });
});
