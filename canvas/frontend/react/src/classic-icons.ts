import { createElement, type CSSProperties, type ReactElement } from 'react';
import atlas from './classic-icons.json';

// Les 180 icônes du contrôle `Classic/Icon`, telles que le player les dessine (relevé RELEVES-DOM, `reference/icons-rendered.json`) :
// un SVG par icône, `viewBox` propre (le plus souvent 32 × 32, parfois 24 × 24 ou 32 × 28) et des formes `path`, `polygon`, `rect`
// ou `circle`. Les formes sans `fill` prennent la couleur du contrôle ; les rares fixes (blanc, aucun) le gardent. Clé : la valeur
// de l'énumération `Icon` (`Add`, `ZoomOut`…) ; coordonnées arrondies à 3 décimales.
interface Shape {
  tag: 'path' | 'polygon' | 'rect' | 'circle';
  fill?: string;
  [attribute: string]: string | undefined;
}

const ICONS = atlas as Record<string, { viewBox: string; shapes: Shape[] }>;

/** Le dessin d'une icône classique, `size` pixels de côté, à la couleur du texte ; `undefined` pour un nom inconnu. */
export function classicIcon(name: string, size: number): ReactElement | undefined {
  const icon = Object.hasOwn(ICONS, name) ? ICONS[name] : undefined;
  if (!icon) return undefined;
  const style: CSSProperties = { width: size, height: size };
  return createElement(
    'svg',
    { viewBox: icon.viewBox, fill: 'currentColor', style, 'aria-hidden': true },
    icon.shapes.map(({ tag, ...attributes }, i) => createElement(tag, { ...attributes, key: i })),
  );
}
