export const palette = {
  light: {
    background: '#F4F6FA',
    surface: '#FFFFFF',
    surfaceAlt: '#EEF1F7',
    text: '#111827',
    textSecondary: '#5B6475',
    primary: '#2563EB',
    primaryText: '#FFFFFF',
    primarySoft: '#DBE7FE',
    border: '#E2E6EE',
    danger: '#DC2626',
    dangerSoft: '#FDE8E8',
    success: '#15803D',
    successSoft: '#DCFCE7',
    warning: '#B45309',
    warningSoft: '#FEF3C7',
    star: '#F59E0B',
    overlay: 'rgba(15, 23, 42, 0.45)',
    placeholder: '#9AA3B2',
    shadow: '#0F172A',
  },
  dark: {
    background: '#0B1220',
    surface: '#131C2E',
    surfaceAlt: '#1B2640',
    text: '#F1F5F9',
    textSecondary: '#9AA6BD',
    primary: '#5B93FF',
    primaryText: '#0B1220',
    primarySoft: '#1C2E52',
    border: '#243050',
    danger: '#F87171',
    dangerSoft: '#3A1F24',
    success: '#4ADE80',
    successSoft: '#12301F',
    warning: '#FBBF24',
    warningSoft: '#3A2D10',
    star: '#FBBF24',
    overlay: 'rgba(0, 0, 0, 0.6)',
    placeholder: '#6B7790',
    shadow: '#000000',
  },
};

export type ThemeColors = typeof palette.light;
export type ColorScheme = 'light' | 'dark';

export const spacing = { xs: 4, sm: 8, md: 12, lg: 16, xl: 24, xxl: 32 } as const;
export const radius = { sm: 8, md: 12, lg: 16, pill: 999 } as const;
export const fontSize = { xs: 12, sm: 14, md: 16, lg: 18, xl: 22, xxl: 28 } as const;
