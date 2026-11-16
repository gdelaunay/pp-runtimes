import { useEffect, useMemo, useState } from 'react';
import { createDarkTheme, createLightTheme, webLightTheme, type BrandVariants, type Theme } from '@fluentui/react-components';
import { tr } from './i18n';
import type { AppTheme } from './protocol';
import { useStatus } from './runtime';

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

export const themeLabel = (mode: ThemeMode): string =>
  mode === 'light' ? tr`Thème : clair` : mode === 'dark' ? tr`Thème : sombre` : tr`Thème : auto`;

// Ni `localStorage` ni `matchMedia` hors navigateur (rendu serveur des tests) : on retombe sur les défauts.
const savedMode = (): ThemeMode => {
  const saved = typeof localStorage === 'undefined' ? null : localStorage.getItem('theme');
  return saved === 'light' || saved === 'dark' ? saved : 'auto';
};

const prefersDark = () => typeof matchMedia === 'function' && matchMedia('(prefers-color-scheme: dark)').matches;

/**
 * Thème du chrome : le mode demandé (persisté, `auto` suit le système) et le thème Fluent qui en découle.
 * L'app rendue est hors de là : elle a son propre `FluentProvider` (`useAppTheme`), celui de son thème.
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

// Thème de l'app : la rampe de marque que le moteur publie, montée en `BrandVariants`. Les noms Power Apps correspondent
// aux indices Fluent : `Darker70…Darker10` = 10…70, `Primary` = 80, `Lighter10…Lighter80` = 90…160.
const RAMP = [
  'Darker70', 'Darker60', 'Darker50', 'Darker40', 'Darker30', 'Darker20', 'Darker10', 'Primary',
  'Lighter10', 'Lighter20', 'Lighter30', 'Lighter40', 'Lighter50', 'Lighter60', 'Lighter70', 'Lighter80',
];

// Couleur du fil (`#rrggbbaa`) → hex sans alpha de Fluent
const tint = (color: string | undefined): string | undefined =>
  color && /^#[0-9a-f]{8}$/i.test(color) ? color.slice(0, 7) : undefined;

/**
 * Thème Fluent de l'app, construit depuis le champ `theme` publié par le moteur : les tokens internes (survol, anneau
 * de focus, fonds) suivent la couleur de l'app au lieu de celle du chrome.
 */
export function appTheme(published: AppTheme | null): Theme {
  // Rien de publié (avant le premier lot) ou rampe incomplète : le défaut de Fluent, celui du thème par défaut de l'app
  if (!published) return webLightTheme;
  const tints = RAMP.map((slot) => tint(published.Colors[slot]));
  if (tints.some((t) => t === undefined)) return webLightTheme;

  // Toujours clair : un thème moderne Power Apps garde son canvas clair, quelle que soit la luminance de sa couleur
  // principale — c'est `PrimaryForeground` qui s'adapte, et le moteur l'a déjà calculé
  const ramp: Record<number, string> = {};
  tints.forEach((t, i) => (ramp[(i + 1) * 10] = t!));
  const theme = createLightTheme(ramp as BrandVariants);
  const on = tint(published.Colors.PrimaryForeground);
  if (on) {
    theme.colorNeutralForegroundOnBrand = on;
    theme.colorNeutralStrokeOnBrand = on;
  }
  if (published.Font) theme.fontFamilyBase = published.Font;
  return theme;
}

/** Thème de l'app courant, mémoïsé sur la valeur publiée. */
export function useAppTheme(): Theme {
  const published = useStatus((s) => s.theme);
  return useMemo(() => appTheme(published), [published]);
}
