import React, { createContext, useContext, useMemo } from 'react';
import { useColorScheme } from 'react-native';
import type { SettingsMap } from './types';

export const ACCENTS: Record<string, { primary: string; primary2: string; soft: string; gradient: string[] }> = {
  violet: { primary: '#7C3AED', primary2: '#EC4899', soft: '#F3E8FF', gradient: ['#7C3AED', '#EC4899'] },
  sunset: { primary: '#F97316', primary2: '#E11D48', soft: '#FFEDD5', gradient: ['#F97316', '#E11D48'] },
  ocean: { primary: '#0EA5E9', primary2: '#6366F1', soft: '#E0F2FE', gradient: ['#0EA5E9', '#6366F1'] },
  forest: { primary: '#10B981', primary2: '#059669', soft: '#D1FAE5', gradient: ['#10B981', '#059669'] },
  rose: { primary: '#F43F5E', primary2: '#A855F7', soft: '#FFE4E6', gradient: ['#F43F5E', '#A855F7'] },
  midnight: { primary: '#1E293B', primary2: '#475569', soft: '#E2E8F0', gradient: ['#1E293B', '#475569'] },
};

export interface Theme {
  dark: boolean;
  bg: string;
  surface: string;
  surface2: string;
  text: string;
  muted: string;
  border: string;
  accent: string;
  accent2: string;
  accentSoft: string;
  gradient: string[];
  danger: string;
  fontScale: number;
}

export function useTheme(settings?: Partial<SettingsMap>): Theme {
  const scheme = useColorScheme();
  return useMemo(() => {
    const dark = settings?.theme === 'dark' || (settings?.theme !== 'light' && scheme === 'dark');
    const a = ACCENTS[settings?.accent || 'violet'] || ACCENTS.violet;
    return {
      dark,
      bg: dark ? '#09090F' : '#FFFFFF',
      surface: dark ? '#14141E' : '#F8F8FB',
      surface2: dark ? '#1E1E2A' : '#F1F1F6',
      text: dark ? '#F5F5FA' : '#111118',
      muted: dark ? '#9A9AAD' : '#71717F',
      border: dark ? '#272736' : '#E7E7EE',
      accent: a.primary,
      accent2: a.primary2,
      accentSoft: a.soft,
      gradient: a.gradient,
      danger: '#EF4444',
      fontScale: Number(settings?.font_scale) || 1,
    };
  }, [scheme, settings?.theme, settings?.accent, settings?.font_scale]);
}

export const DEFAULT_THEME: Theme = {
  dark: false, bg: '#FFFFFF', surface: '#F8F8FB', surface2: '#F1F1F6',
  text: '#111118', muted: '#71717F', border: '#E7E7EE',
  accent: ACCENTS.violet.primary, accent2: ACCENTS.violet.primary2,
  accentSoft: ACCENTS.violet.soft, gradient: ACCENTS.violet.gradient,
  danger: '#EF4444', fontScale: 1,
};
export const ThemeContext = createContext<Theme>(DEFAULT_THEME);
export const useAppTheme = () => useContext(ThemeContext);
