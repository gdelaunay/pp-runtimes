export interface Size {
  width: number;
  height: number;
}

export interface Scale {
  x: number;
  y: number;
}

/**
 * Échelle d'un canvas de conception dans la sous-fenêtre de l'app (régime Fixe). Ratio verrouillé : échelle uniforme et
 * letterbox ; sinon le canvas est étiré sur chaque axe, comme le player.
 */
export function fit(window: Size, design: Size, maintainAspectRatio: boolean): Scale {
  const x = window.width / design.width;
  const y = window.height / design.height;
  return maintainAspectRatio ? { x: Math.min(x, y), y: Math.min(x, y) } : { x, y };
}

/** Place du canvas dans la sous-fenêtre : centré quand l'échelle laisse du jeu (letterbox). */
export function center(window: Size, canvas: Size): { x: number; y: number } {
  return { x: Math.max(0, (window.width - canvas.width) / 2), y: Math.max(0, (window.height - canvas.height) / 2) };
}

/** Taille d'une sous-fenêtre bornée (le front ne laisse pas traîner un canvas à 0). */
export const clamp = (value: number, min = 120) => Math.max(min, Math.round(value) || min);
