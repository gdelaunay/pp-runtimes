import type { CSSProperties } from 'react';
import type { Value } from './protocol';

/** Couleur publiée `#rrggbbaa` → CSS. `null`, erreur et non-couleur : `undefined`. */
export function cssColor(v: Value | undefined): string | undefined {
  if (typeof v !== 'string') return undefined;
  const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(v);
  if (!m) return undefined;
  const hex = (i: number) => parseInt(m[i] as string, 16);
  const a = hex(4);
  return a === 255 ? `rgb(${hex(1)},${hex(2)},${hex(3)})` : `rgba(${hex(1)},${hex(2)},${hex(3)},${a / 255})`;
}

export function num(v: Value | undefined): number | undefined {
  return typeof v === 'number' && Number.isFinite(v) ? v : undefined;
}

export function bool(v: Value | undefined): boolean | undefined {
  return typeof v === 'boolean' ? v : undefined;
}

/** Texte, ou valeur d'enum publiée telle quelle (`"Left"`, `"Edit"`). */
export function word(v: Value | undefined): string | undefined {
  return typeof v === 'string' ? v : undefined;
}

/** Lecteur des propriétés publiées d'un contrôle. */
export type Read = (property: string) => Value | undefined;

export const WEIGHTS: Record<string, CSSProperties['fontWeight']> = { Lighter: '300', Normal: '400', Semibold: '600', Bold: '700' };
/** `Align` publié → `text-align` (classiques et modernes). */
export const ALIGN: Record<string, CSSProperties['textAlign']> = { Left: 'left', Center: 'center', Right: 'right' };
const VALIGN: Record<string, CSSProperties['alignItems']> = { Top: 'flex-start', Middle: 'center', Bottom: 'flex-end' };
const BORDER: Record<string, CSSProperties['borderStyle']> = { None: 'hidden', Solid: 'solid', Dashed: 'dashed', Dotted: 'dotted' };

export const displayMode = (read: Read) => word(read('DisplayMode')) ?? 'Edit';
export const isDisabled = (read: Read) => displayMode(read) === 'Disabled';

/** Styles de texte d'un contrôle classique, d'après ses propriétés publiées. */
export function textStyle(read: Read): CSSProperties {
  const decoration = [bool(read('Underline')) && 'underline', bool(read('Strikethrough')) && 'line-through'].filter(
    Boolean,
  ) as string[];
  return {
    color: cssColor(read('Color')),
    fontFamily: word(read('Font')),
    // `Size` est en points : le player écrit `font-size: 13pt` (relevé) ; blank (effacé dans Studio, `Size: =`) : 10pt
    fontSize: read('Size') === null ? '10pt' : num(read('Size')) !== undefined ? `${num(read('Size'))}pt` : undefined,
    fontWeight: WEIGHTS[word(read('FontWeight')) ?? ''] ?? '400',
    fontStyle: bool(read('Italic')) ? 'italic' : undefined,
    textAlign: ALIGN[word(read('Align')) ?? 'Left'],
    textDecoration: decoration.length ? decoration.join(' ') : undefined,
    lineHeight: num(read('LineHeight')) !== undefined ? String(num(read('LineHeight'))) : undefined,
  };
}

/** Alignement vertical d'un texte (`VerticalAlign`), dans une boîte en flex. */
export function valignStyle(read: Read): CSSProperties {
  return { alignItems: VALIGN[word(read('VerticalAlign')) ?? 'Top'] };
}

// Couleur d'une propriété, ou de sa variante `Disabled*` quand le contrôle est désactivé.
export const tone = (read: Read, on: string, off: string) => cssColor(read(isDisabled(read) ? off : on));

/** Fond et bordure d'un contrôle classique (`Fill`, `Border*`, `Radius*`, variantes `Disabled*`). */
export function boxStyle(read: Read, fill?: string): CSSProperties {
  const thickness = num(read('BorderThickness')) ?? 0;
  return {
    background: tone(read, 'Fill', 'DisabledFill') ?? fill,
    borderColor: tone(read, 'BorderColor', 'DisabledBorderColor'),
    // `View` : la bordure n'est pas dessinée (relevé dans le player)
    borderStyle: thickness === 0 || displayMode(read) === 'View' ? 'hidden' : (BORDER[word(read('BorderStyle')) ?? 'Solid'] ?? 'solid'),
    borderWidth: thickness,
    borderTopLeftRadius: num(read('RadiusTopLeft')),
    borderTopRightRadius: num(read('RadiusTopRight')),
    borderBottomLeftRadius: num(read('RadiusBottomLeft')),
    borderBottomRightRadius: num(read('RadiusBottomRight')),
  };
}

/**
 * Fond, couleur, bordure d'un contrôle classique interactif. `Disabled` : contrôle inerte, couleurs
 * `Disabled*`. `View` : contrôle inerte, couleurs normales, bordure non dessinée (relevé dans le player).
 * Pas d'atténuation d'intensité en `View` ; le survol ne change rien en `View` ni en `Disabled`.
 * Les curseurs ne sont pas ici : ils dépendent du contrôle (`buttonCursor`, `fieldCursor`).
 */
export function chromeStyle(read: Read, defaults: { fill?: string; color?: string } = {}): CSSProperties {
  return {
    ...boxStyle(read, defaults.fill),
    color: tone(read, 'Color', 'DisabledColor') ?? defaults.color,
  };
}

/**
 * Survol et appui d'un classique : `Hover*` / `Pressed*` (`Fill`, `Color`, `BorderColor`) en variables, appliquées par
 * `.pp-hover` (`index.css`) sur `:hover` puis `:active` ; l'appui retombe sur le survol, le survol sur l'état normal.
 * Le style normal passe aussi en variable, pour que la règle ait un repli. Rien ne change en `View` ni en `Disabled`
 * (`inert` force ce cas, pour un contrôle inerte par un autre moyen). `borderOnly` : seule la bordure change (listes déroulantes).
 */
export function hoverStyle(read: Read, style: CSSProperties, inert = false, borderOnly = false): CSSProperties {
  const vars: Record<string, string | undefined> = {
    '--pp-n-bg': style.background as string | undefined,
    '--pp-n-color': style.color as string | undefined,
    '--pp-n-border': style.borderColor as string | undefined,
  };
  if (!inert && !isDisabled(read) && displayMode(read) !== 'View') {
    for (const [state, prefix] of [['h', 'Hover'], ['p', 'Pressed']] as const) {
      if (!borderOnly) {
        vars[`--pp-${state}-bg`] = cssColor(read(`${prefix}Fill`));
        vars[`--pp-${state}-color`] = cssColor(read(`${prefix}Color`));
      }
      vars[`--pp-${state}-border`] = cssColor(read(`${prefix}BorderColor`));
    }
  }
  return Object.fromEntries(Object.entries(vars).filter(([, v]) => v !== undefined)) as CSSProperties;
}

// Curseurs relevés dans le player (console DevTools) : le classique ne connaît pas `not-allowed`,
// le moderne en a en `Disabled` (sauf checkbox et toggle, qui perdent seulement `pointer`).

/** Bouton classique : `pointer` dans les trois modes, son `<button>` natif `disabled` compris. */
export const buttonCursor: CSSProperties = { cursor: 'pointer' };

/** Champ classique : `text` en `Edit`, `default` en `View` et `Disabled`. */
export const fieldCursor = (read: Read): CSSProperties => ({ cursor: displayMode(read) === 'Edit' ? 'text' : 'default' });

/** Bouton moderne : `not-allowed` en `Disabled`, `pointer` sinon (même en `View`). */
export const modernButtonCursor = (read: Read): CSSProperties =>
  ({ cursor: isDisabled(read) ? 'not-allowed' : 'pointer' });

/** Champ moderne : `not-allowed` en `Disabled`, `text` en `Edit` et `View`. */
export const modernFieldCursor = (read: Read): CSSProperties =>
  ({ cursor: isDisabled(read) ? 'not-allowed' : 'text' });

/** Checkbox / toggle modernes : `default` en `Disabled`, `pointer` sinon. */
export const modernCheckCursor = (read: Read): CSSProperties =>
  ({ cursor: isDisabled(read) ? 'default' : 'pointer' });

/** Padding public (`PaddingLeft`…) ; Power Apps les publie pour les contrôles qui en ont. */
export function paddingStyle(read: Read): CSSProperties {
  return {
    paddingLeft: num(read('PaddingLeft')),
    paddingRight: num(read('PaddingRight')),
    paddingTop: num(read('PaddingTop')),
    paddingBottom: num(read('PaddingBottom')),
  };
}

/**
 * Taille d'une icône classique ou moderne : le plus petit côté de la boîte moins les marges (relevé au
 * player), jamais négative.
 */
export function iconSize(read: Read): number {
  const room = (axis: 'Width' | 'Height', side1: 'PaddingLeft' | 'PaddingTop', side2: 'PaddingRight' | 'PaddingBottom') =>
    (num(read(axis)) ?? 0) - (num(read(side1)) ?? 0) - (num(read(side2)) ?? 0);
  return Math.max(0, Math.min(room('Width', 'PaddingLeft', 'PaddingRight'), room('Height', 'PaddingTop', 'PaddingBottom')));
}
