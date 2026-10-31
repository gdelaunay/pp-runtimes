// Catalogue des contrôles (reference/, extrait de la doc Microsoft par pp-toolkit) : propriétés typées et défauts
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const dir = join(import.meta.dirname, '..', 'reference');
let catalog;

export function loadCatalog() {
  if (catalog) return catalog;
  const controls = JSON.parse(readFileSync(join(dir, 'controls.json'), 'utf8'));
  const { App, Screen } = JSON.parse(readFileSync(join(dir, 'app-screen.json'), 'utf8'));
  catalog = { controls: new Map(Object.values(controls).map((c) => [c.name.toLowerCase(), c])), App, Screen };
  return catalog;
}
