import { useEffect, useState } from 'react';
import { createDarkTheme, createLightTheme, type BrandVariants, type Theme } from '@fluentui/react-components';

// Palette de marque Power Apps : le chrome porte l'accent de la plateforme.
const brand: BrandVariants = {
  10: '#070107',
  20: '#290B28',
  30: '#430D44',
  40: '#561257',
  50: '#681C68',
  60: '#772A77',
  70: '#853885',
  80: '#934792',
  90: '#A1569F',
  100: '#AE66AB',
  110: '#BA76B7',
  120: '#C687C3',
  130: '#D198CE',
  140: '#DCAAD8',
  150: '#E5BCE2',
  160: '#EECEEB',
};

const light = createLightTheme(brand);
const dark = createDarkTheme(brand);
// L'accent de marque brut est trop sombre sur un fond sombre.
dark.colorBrandForeground1 = brand[110];
dark.colorBrandForeground2 = brand[120];

export type ThemeMode = 'auto' | 'light' | 'dark';

const NEXT: Record<ThemeMode, ThemeMode> = { auto: 'light', light: 'dark', dark: 'auto' };

export const THEME_LABEL: Record<ThemeMode, string> = {
  auto: 'Thème : auto',
  light: 'Thème : clair',
  dark: 'Thème : sombre',
};

// Ni `localStorage` ni `matchMedia` hors navigateur (rendu serveur des tests) : on retombe sur les défauts.
const savedMode = (): ThemeMode => {
  const saved = typeof localStorage === 'undefined' ? null : localStorage.getItem('theme');
  return saved === 'light' || saved === 'dark' ? saved : 'auto';
};

const prefersDark = () => typeof matchMedia === 'function' && matchMedia('(prefers-color-scheme: dark)').matches;

/**
 * Thème du chrome : le mode demandé (persisté, `auto` suit le système) et le thème Fluent qui en découle.
 * L'app rendue n'est pas concernée : ses couleurs viennent du moteur.
 */
export function useTheme(): { mode: ThemeMode; theme: Theme; cycle: () => void } {
  const [mode, setMode] = useState<ThemeMode>(savedMode);
  const [system, setSystem] = useState(prefersDark);

  useEffect(() => {
    if (typeof matchMedia !== 'function') return;
    const query = matchMedia('(prefers-color-scheme: dark)');
    const onChange = (event: MediaQueryListEvent) => setSystem(event.matches);
    query.addEventListener('change', onChange);
    return () => query.removeEventListener('change', onChange);
  }, []);

  const isDark = mode === 'dark' || (mode === 'auto' && system);

  useEffect(() => {
    localStorage.setItem('theme', mode);
    document.documentElement.style.colorScheme = isDark ? 'dark' : 'light';
  }, [mode, isDark]);

  return { mode, theme: isDark ? dark : light, cycle: () => setMode((current) => NEXT[current]) };
}
