// Cohérence d'écriture entre le front et le catalogue des contrôles (`reference/controls.json`, maintenu d'après
// les relevés dans Studio). Le front ne lit pas le catalogue à l'exécution — c'est un principe : il ne projette que ce que
// publie le moteur. Mais une clé de `REGISTRY` qui n'est pas un type du catalogue est un typo, et son effet est
// silencieux : le contrôle part en emprise pointillée, comme un type non rendu.
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { REGISTRY, UNSUPPORTED } from './render';
import * as classic from './views/classic';
import * as gallery from './views/classic/gallery';
import * as form from './views/classic/form';
import * as datatable from './views/classic/datatable';
import * as toggles from './views/classic/toggles';
import * as shapes from './views/classic/shapes';
import * as choices from './views/classic/choices';
import * as slider from './views/classic/slider';
import * as datepicker from './views/classic/datepicker';
import * as media from './views/classic/media';
import * as camera from './views/classic/camera';
import * as pen from './views/classic/pen';
import * as playback from './views/classic/playback';
import * as pdf from './views/classic/pdf';
import * as charts from './views/classic/charts';
import * as richtext from './views/classic/richtext';

// Le moteur synthétise l'écran courant sous ce nom ; le catalogue décrit les contrôles, pas l'écran.
const HORS_CATALOGUE = ['Screen'];

const catalog = JSON.parse(
  readFileSync(new URL('../../../reference/controls.json', import.meta.url), 'utf-8'),
) as Record<string, { family?: string }>;

describe('REGISTRY face au catalogue', () => {
  it('le catalogue est bien lu', () => expect(Object.keys(catalog).length).toBeGreaterThan(50));

  it('chaque clé est un type du catalogue', () => {
    for (const type of Object.keys(REGISTRY)) {
      if (HORS_CATALOGUE.includes(type)) continue;
      expect(catalog[type], type).toBeTruthy();
    }
  });

  it('une vue par clé, pas de trou', () => {
    for (const [type, view] of Object.entries(REGISTRY)) expect(typeof view, type).toBe('function');
  });

  it('les non supportés sont des types du catalogue, sans vue', () => {
    expect(UNSUPPORTED.size).toBeGreaterThan(0);
    for (const type of UNSUPPORTED) {
      expect(catalog[type], type).toBeTruthy();
      expect(REGISTRY[type], type).toBeUndefined();
    }
  });

  // La famille dit dans quel fichier la vue a sa place (rendering.md) : une vue rangée dans la mauvaise
  // famille se voit ici plutôt qu'à la prochaine relecture. `Switch` (FluentV9) est l'alias assumé de la vue
  // de `ModernToggle` (mêmes propriétés publiées), d'où l'exception.
  it('une vue reste dans le fichier de sa famille', () => {
    for (const [type, view] of Object.entries(REGISTRY)) {
      const family = catalog[type]?.family;
      if (!family || HORS_CATALOGUE.includes(type)) continue;
      if (family === 'React') expect(view.name, type).toMatch(/^Modern/);
      if (family === 'FluentV9' && type !== 'Switch') expect(view.name, type).not.toMatch(/^Modern/);
      if (family === 'Classic') expect([...Object.values(classic), ...Object.values(gallery), ...Object.values(form), ...Object.values(datatable), ...Object.values(toggles), ...Object.values(shapes), ...Object.values(choices), ...Object.values(slider), ...Object.values(datepicker), ...Object.values(media), ...Object.values(camera), ...Object.values(pen), ...Object.values(pdf), ...Object.values(richtext), ...Object.values(playback), ...Object.values(charts)], `${type} → ${view.name}`).toContain(view);
    }
  });
});
