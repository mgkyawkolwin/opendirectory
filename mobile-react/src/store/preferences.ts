import { create } from 'zustand';
import { storage } from '@/utils/storage';

export type Language = 'en' | 'my';
export type ThemeMode = 'system' | 'light' | 'dark';

const KEY = 'obd.preferences';

export function detectLanguage(): Language {
  try {
    // Hermes exposes the device locale through Intl (e.g. "my-MM", "en-US").
    const locale = Intl.DateTimeFormat().resolvedOptions().locale;
    return locale.toLowerCase().startsWith('my') ? 'my' : 'en';
  } catch {
    return 'en';
  }
}

interface PreferencesState {
  language: Language;
  themeMode: ThemeMode;
  hydrated: boolean;
  hydrate: () => Promise<void>;
  setLanguage: (language: Language) => void;
  setThemeMode: (mode: ThemeMode) => void;
}

const persist = (state: Pick<PreferencesState, 'language' | 'themeMode'>) =>
  storage.set(KEY, JSON.stringify({ language: state.language, themeMode: state.themeMode }));

export const usePreferences = create<PreferencesState>((set, get) => ({
  language: 'en',
  themeMode: 'system',
  hydrated: false,

  hydrate: async () => {
    let language = detectLanguage();
    let themeMode: ThemeMode = 'system';
    try {
      const raw = await storage.get(KEY);
      if (raw) {
        const saved = JSON.parse(raw) as Partial<{ language: Language; themeMode: ThemeMode }>;
        if (saved.language === 'en' || saved.language === 'my') language = saved.language;
        if (saved.themeMode === 'system' || saved.themeMode === 'light' || saved.themeMode === 'dark') {
          themeMode = saved.themeMode;
        }
      }
    } catch {
      // corrupted value: fall back to defaults
    }
    set({ language, themeMode, hydrated: true });
  },

  setLanguage: (language) => {
    set({ language });
    void persist({ language, themeMode: get().themeMode });
  },

  setThemeMode: (themeMode) => {
    set({ themeMode });
    void persist({ language: get().language, themeMode });
  },
}));
