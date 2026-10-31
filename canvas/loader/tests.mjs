// Tests Test Studio de l'app : tests/<suite>.yaml (une suite par fichier) et tests/_app.yaml (propriétés globales).
// Format : docs/tests.md de pp-toolkit. Sans Id, une suite ou un cas est identifié par son nom.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { parse } from 'yaml';

export function readTests(appDir) {
  const dir = join(appDir, 'tests');
  if (!existsSync(dir)) return { properties: undefined, suites: [] };
  const read = (name) => parse(readFileSync(join(dir, name), 'utf8')) ?? {};
  const files = readdirSync(dir).filter((f) => f.endsWith('.yaml') && f !== '_app.yaml').sort();
  const suites = files.map((name) => {
    const s = read(name);
    if (typeof s.Suite !== 'string') throw new Error(`tests/${name} : Suite attendu`);
    return {
      id: s.Id ?? s.Suite, name: s.Suite, description: s.Description,
      cases: (s.Cases ?? []).map((c) => ({
        id: c.Id ?? c.Name, name: c.Name, description: c.Description,
        steps: (c.Steps ?? []).map((step) => (typeof step === 'string' ? { formula: step } : { description: step.Description, formula: step.Formula })),
      })),
    };
  });
  return { properties: existsSync(join(dir, '_app.yaml')) ? read('_app.yaml') : undefined, suites };
}
