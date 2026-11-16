import { webLightTheme } from '@fluentui/react-components';
import { describe, expect, it } from 'vitest';
import { appTheme } from './theme';
import { THEME } from './testdata';

// Les noms Power Apps de la rampe correspondent aux indices Fluent : Darker70…Darker10 = 10…70, Primary = 80,
// Lighter10…Lighter80 = 90…160 (docs/fr/support.md).
describe('thème Fluent de l app', () => {
  it('rampe publiée : la couleur de l app dans les tokens de marque', () => {
    const theme = appTheme(THEME);
    expect(theme.colorBrandBackground).toBe('#0f6cbd'); // Primary (80)
    expect(theme.colorBrandBackgroundHover).toBe('#115ea3'); // Darker10 (70)
    expect(theme.colorBrandBackground2).toBe('#ebf3fc'); // Lighter80 (160)
    expect(theme.colorNeutralForegroundOnBrand).toBe('#ffffff'); // PrimaryForeground, calculé par le moteur
    expect(theme.fontFamilyBase).toBe(THEME.Font);
  });

  it('rien de publié : le défaut de Fluent', () => {
    expect(appTheme(null)).toBe(webLightTheme);
  });

  it('rampe incomplète : le défaut de Fluent, pas un thème à moité fait', () => {
    expect(appTheme({ Name: 'X', Font: 'serif', Colors: { Primary: '#a84310ff' } })).toBe(webLightTheme);
  });

  it('toujours clair : la luminance de Primary ne bascule pas l app en sombre', () => {
    // Un thème sombre (Orange) garde ses fonds clairs, comme au player
    const orange = appTheme({ ...THEME, Name: 'Orange', Colors: { ...THEME.Colors, Primary: '#a84310ff' } });
    expect(orange.colorNeutralBackground1).toBe(webLightTheme.colorNeutralBackground1);
    expect(orange.colorBrandBackground).toBe('#a84310');
  });
});
