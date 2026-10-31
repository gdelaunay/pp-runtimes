// Tests Test Studio d'une canvas app joués sur le runtime : node run-tests.mjs <dossier de l'app> (Src/*.pa.yaml, tests/*.yaml)
import { resolve } from 'node:path';
import { styleText } from 'node:util';
import { runTests } from './engine/index.mjs';
import { AppModel } from './loader/model.mjs';
import { readTests } from './loader/tests.mjs';

const [dir] = process.argv.slice(2);
if (!dir) throw new Error('Usage : node run-tests.mjs <dossier de l\'app>');
const appDir = resolve(dir);
const { properties, suites } = readTests(appDir);
const totals = { passed: 0, failed: 0, skipped: 0 };
for (const suite of runTests({ app: AppModel.load(appDir, { runtime: true }).toJSON(), properties, suites })) {
  console.log(suite.name);
  for (const c of suite.cases) {
    totals[c.status]++;
    const mark = { passed: styleText('green', '✓'), failed: styleText('red', '✗'), skipped: styleText('gray', '-') }[c.status];
    const detail = c.status === 'failed' ? styleText('red', ` — ${c.step ? `étape ${c.step} : ` : ''}${c.message}`)
      : c.status === 'skipped' ? styleText('gray', ` (${c.message})`) : '';
    console.log(`  ${mark} ${c.name}${detail}`);
  }
}
console.log(`\n${totals.passed} réussi(s), ${totals.failed} échoué(s)${totals.skipped ? `, ${totals.skipped} ignoré(s)` : ''}`);
if (totals.failed) process.exitCode = 1;
