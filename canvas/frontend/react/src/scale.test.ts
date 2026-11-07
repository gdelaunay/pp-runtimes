import { describe, expect, it } from 'vitest';
import { center, clamp, fit } from './scale';

describe('sous-fenêtre de l app', () => {
  const design = { width: 640, height: 1136 };

  it('ratio verrouillé : échelle uniforme, letterbox sur l axe qui manque', () => {
    expect(fit({ width: 640, height: 640 }, design, true)).toEqual({ x: 0.5633802816901409, y: 0.5633802816901409 });
    expect(fit({ width: 1280, height: 2272 }, design, true)).toEqual({ x: 2, y: 2 });
  });

  it('ratio libre : le canvas est étiré sur chaque axe', () => {
    expect(fit({ width: 320, height: 1136 }, design, false)).toEqual({ x: 0.5, y: 1 });
  });

  it('le canvas centré rend le jeu de la letterbox', () => {
    expect(center({ width: 640, height: 640 }, { width: 360, height: 640 })).toEqual({ width: 140, height: 0 });
    expect(center({ width: 1000, height: 1000 }, { width: 1000, height: 1000 })).toEqual({ width: 0, height: 0 });
  });

  it('une sous-fenêtre ne descend pas à zéro', () => {
    expect(clamp(1234.6)).toBe(1235);
    expect(clamp(10)).toBe(120);
    expect(clamp(Number.NaN)).toBe(120);
  });
});
