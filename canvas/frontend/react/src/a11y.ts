// Focus et noms accessibles, d'après les propriétés publiées. Comportements relevés au player :
//   · `TabIndex` (les classiques seulement — les modernes ne l'ont pas) : toute valeur ≥ 0 donne
//     `tabindex="0"`, les positifs ne réordonnent rien et l'ordre de tabulation suit le DOM, donc
//     l'ordre des sources publié par le moteur (A1, A3, A4). Une valeur négative, comme le `-1` des
//     libellés et des formes, donne `tabindex="-1"` : hors de la tabulation, atteignable à la souris (A1, A2).
//     L'ordre de création prime aussi à travers un composant et une galerie (B1, B3, B5) : rien à trier ici.
//   · `AccessibleLabel` : `aria-label` sur l'élément interactif lui-même, classique et moderne (D1, D6) ;
//     vide, aucun attribut, et le nom vient alors du texte ou de l'indice (D3, D4).
//   · `ContentLanguage` : `lang` sur l'écran et sur le contrôle quand il est rempli (H1).
//   · L'anneau de focus d'un classique : `FocusedBorderThickness` en `FocusedBorderColor`, posé à
//     l'intérieur de la boîte (F1, F2) ; épaisseur 0, le défaut d'un libellé : aucun anneau (F4).
import type { CSSProperties } from 'react';
import { cssColor, displayMode, num, word, type Read } from './style';

/** Ce que `DisplayMode` fait au DOM et aux gestes d'un contrôle moderne. */
export interface Interaction {
  /** `Disabled` : attribut `disabled` — le contrôle sort de la tabulation et prend l'aspect atténué de Fluent. */
  disabled: boolean;
  /** `View` : attribut `aria-disabled` — le contrôle reste atteignable et garde ses couleurs, seul son geste est refusé. Sur un champ de saisie, se rend en `readOnly` (le texte reste sélectionnable et copiable). */
  view: boolean;
  /** `Disabled` ou `View` : rien ne part au moteur. */
  inert: boolean;
}

/**
 * Lecture de `DisplayMode` pour les contrôles modernes, relevée au player : en `Disabled` le contrôle sort
 * de la tabulation, en `View` il reste atteignable (le player pose `aria-disabled`, et le champ passe en
 * `readOnly`) avec les mêmes curseurs qu'en `Edit` ([support](../../docs/fr/support.md#contrôles-rendus)).
 *
 * Les classiques ne passent pas par là : leur bouton sort de la tabulation dans les deux modes (son
 * `disabled` natif suffit, relevé), et leur champ est en `readOnly` en `View` — voir `views/classic.tsx`.
 */
export function interaction(read: Read): Interaction {
  const mode = displayMode(read);
  return { disabled: mode === 'Disabled', view: mode === 'View', inert: mode !== 'Edit' };
}

/** Classe des contrôles classiques, pour l'anneau de focus (`index.css`). */
/** Hors de la vue, lu par les lecteurs d'écran : régions live, descriptions. */
export const visuallyHidden: CSSProperties = { position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)' };

export const classicFocus = 'pp-classic';

/** Classe des classiques qui changent de couleurs au survol et à l'appui (`hoverStyle`, `index.css`), en plus du focus. */
export const classicHover = 'pp-classic pp-hover';

/** `tabIndex` DOM d'après le `TabIndex` publié ; `undefined` (rien posé) quand la propriété n'existe pas. */
export function tabIndex(read: Read): number | undefined {
  const index = num(read('TabIndex'));
  return index === undefined ? undefined : index < 0 ? -1 : 0;
}

/** Nom accessible et langue : `aria-label` seulement si l'étiquette est remplie, `lang` seulement si elle vaut. */
export function nameProps(read: Read): { 'aria-label'?: string; lang?: string } {
  const props: { 'aria-label'?: string; lang?: string } = {};
  const label = word(read('AccessibleLabel'));
  if (label) props['aria-label'] = label;
  const language = word(read('ContentLanguage'));
  if (language) props.lang = language;
  return props;
}

/**
 * Variables de l'anneau de focus d'un classique, à poser sur sa boîte avec la classe `classicFocus`.
 * Le player le dessine sur une surcouche sans décaler le contenu (F1, F2) ; ici un `outline` ramené
 * dans la boîte, même effet, sans nœud de plus.
 */
export function focusRing(read: Read): CSSProperties {
  const thickness = num(read('FocusedBorderThickness')) ?? 0;
  if (thickness === 0) return {};
  return {
    '--pp-focus-ring': `${thickness}px solid ${cssColor(read('FocusedBorderColor')) ?? 'currentColor'}`,
    '--pp-focus-offset': `-${thickness}px`,
  } as CSSProperties;
}
