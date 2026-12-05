import { useColorScheme } from 'react-native';
import { palette, ThemeColors, ColorScheme } from './tokens';
import { usePreferences } from '@/store/preferences';

export interface Theme {
  scheme: ColorScheme;
  isDark: boolean;
  colors: ThemeColors;
}

/** Resolves the active theme from the user's preference (system/light/dark). */
export function useTheme(): Theme {
  const system = useColorScheme();
  const mode = usePreferences((s) => s.themeMode);
  const scheme: ColorScheme = mode === 'system' ? (system === 'dark' ? 'dark' : 'light') : mode;
  return { scheme, isDark: scheme === 'dark', colors: palette[scheme] };
}

export * from './tokens';
