// Test du runtime sur l'app fixtures/apps/Runtime : les cas nommés « … (échec) » doivent échouer, les autres réussir.
// node engine/runtime-test.mjs
import { join } from 'node:path';
import { AppModel } from '../loader/model.mjs';
import { readTests } from '../loader/tests.mjs';
import { runTests } from './index.mjs';

const dir = join(import.meta.dirname, 'fixtures', 'apps', 'Runtime');
const { suites } = readTests(dir);
let failures = 0;
for (const suite of runTests({ app: AppModel.load(dir, { runtime: true }).toJSON(), suites })) {
  for (const c of suite.cases) {
    const expected = c.name.endsWith('(échec)') ? 'failed' : 'passed';
    if (c.status !== expected) failures++;
    console.log(`${c.status === expected ? 'ok    ' : 'ÉCART '} ${c.name} : ${c.status}${c.message ? ` (${c.step ? `étape ${c.step} : ` : ''}${c.message})` : ''}`);
  }
}
console.log(failures ? `${failures} écart(s)` : 'OK');
process.exitCode = failures ? 1 : 0;
