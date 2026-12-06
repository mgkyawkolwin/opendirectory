import { create } from 'zustand';
import { storage } from '@/utils/storage';
import type { AuthResponse, User } from '@/api/types';

const KEY = 'obd.session';

interface Session {
  accessToken: string;
  refreshToken: string;
  user: User;
}

interface AuthState {
  user: User | null;
  accessToken: string | null;
  refreshToken: string | null;
  hydrated: boolean;
  hydrate: () => Promise<void>;
  setSession: (response: AuthResponse) => Promise<void>;
  setUser: (user: User) => void;
  clear: () => Promise<void>;
}

export const useAuth = create<AuthState>((set, get) => ({
  user: null,
  accessToken: null,
  refreshToken: null,
  hydrated: false,

  hydrate: async () => {
    try {
      const raw = await storage.get(KEY);
      if (raw) {
        const session = JSON.parse(raw) as Session;
        if (session.accessToken && session.refreshToken && session.user) {
          set({ ...session, hydrated: true });
          return;
        }
      }
    } catch {
      await storage.remove(KEY);
    }
    set({ hydrated: true });
  },

  setSession: async (response) => {
    const session: Session = {
      accessToken: response.accessToken,
      refreshToken: response.refreshToken,
      user: response.user,
    };
    set(session);
    await storage.set(KEY, JSON.stringify(session));
  },

  setUser: (user) => {
    const { accessToken, refreshToken } = get();
    // A signed-out app must stay signed out, even if a late response brings a profile.
    if (!accessToken || !refreshToken) return;
    set({ user });
    void storage.set(KEY, JSON.stringify({ accessToken, refreshToken, user }));
  },

  clear: async () => {
    set({ user: null, accessToken: null, refreshToken: null });
    await storage.remove(KEY);
  },
}));

export const isSignedIn = () => useAuth.getState().user !== null;
