// Chaque texte à traduire a sa traduction anglaise dans le en.json de sa brique, avec les mêmes {0}, {1}… ; pas de
// traduction orpheline. Textes : T($"…") et Log.*($"…") en C# (moteur canvas, Dataworld), tr`…` dans le front.
// --write : réécrit les en.json dans l'ordre du code, textes manquants à "" (à traduire), orphelins retirés.
import { execSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const root = join(import.meta.dirname, '..');
const bricks = [
  { dir: 'canvas/engine/src', catalog: 'canvas/engine/src/en.json', ext: /\.cs$/ },
  { dir: 'database/src', catalog: 'database/src/en.json', ext: /\.cs$/ },
  { dir: 'canvas/frontend/react/src', catalog: 'canvas/frontend/react/src/en.json', ext: /\.tsx?$/, skip: /\.test\.tsx?$|testdata\.ts$|i18n\.ts$/ },
];

// Fin d'une expression ${…} commencée en i (après « ${ ») : accolades, chaînes et gabarits imbriqués
function skipExpression(src, i) {
  for (let depth = 1; i < src.length; i++) {
    const c = src[i];
    if (c === '{') depth++;
    else if (c === '}' && --depth === 0) return i + 1;
    else if (c === '\'' || c === '"') {
      for (i++; src[i] !== c; i++) if (src[i] === '\\') i++;
    } else if (c === '`') i = readTemplate(src, i + 1).end - 1;
  }
  throw new Error('expression non fermée');
}

// Gabarit commencé en i (après le `) : { parts (texte brut entre les ${}), end }
function readTemplate(src, i) {
  const parts = [''];
  for (; src[i] !== '`'; i++) {
    if (src[i] === '\\') parts[parts.length - 1] += src[i] + src[++i];
    else if (src[i] === '$' && src[i + 1] === '{') {
      i = skipExpression(src, i + 2) - 1;
      parts.push('');
    } else parts[parts.length - 1] += src[i];
  }
  return { parts, end: i + 1 };
}

const cooked = (raw) => new Function(`return \`${raw}\`;`)();
const tsKey = (src, i) => readTemplate(src, i).parts.map(cooked).reduce((k, s, n) => k + `{${n - 1}}` + s);

// Chaîne interpolée C# commencée en i (après $") : clé au format de FormattableString.Format ({0}, {1}… ; {{ et }} gardés)
function csKey(src, i) {
  let key = '';
  let hole = 0;
  for (; src[i] !== '"'; i++) {
    if (src[i] === '\\') key += JSON.parse(`"${src[i] + src[++i]}"`);
    else if (src.startsWith('{{', i) || src.startsWith('}}', i)) key += src[i] + src[++i];
    else if (src[i] === '{') {
      for (let depth = 1; depth;) {
        i++;
        if (src[i] === '"') for (i++; src[i] !== '"'; i++) { if (src[i] === '\\') i++; }
        else if (src[i] === '{') depth++;
        else if (src[i] === '}') depth--;
      }
      key += `{${hole++}}`;
    } else key += src[i];
  }
  return key;
}

function keys({ dir, ext, skip }) {
  const files = execSync(`git ls-files -co --exclude-standard ${dir}`, { cwd: root, encoding: 'utf8' })
    .split('\n').filter((f) => ext.test(f) && !skip?.test(f) && !/\/(bin|obj)\/|I18n\.cs$/.test(f));
  const found = new Map();
  for (const f of files) {
    const src = readFileSync(join(root, f), 'utf8');
    const calls = f.endsWith('.cs')
      ? [...src.matchAll(/(?<![\w.])(I18n\.)?(T|Log\.(Info|Warn|Error))\(\$"/g)].map((m) => ({ at: m.index, key: csKey(src, m.index + m[0].length) }))
      : [...src.matchAll(/(?<![\w$.])tr`/g)].map((m) => ({ at: m.index, key: tsKey(src, m.index + 3) }));
    for (const { at, key } of calls) if (!found.has(key)) found.set(key, `${f}:${src.slice(0, at).split('\n').length}`);
  }
  return found;
}

const placeholders = (text) => [...text.matchAll(/\{(\d+)\}/g)].map((m) => m[1]).sort().join(',');
const write = process.argv.includes('--write');
const problems = [];
let total = 0;

for (const brick of bricks) {
  const found = keys(brick);
  const file = join(root, brick.catalog);
  const catalog = JSON.parse(readFileSync(file, 'utf8'));
  total += found.size;
  if (write) {
    const next = Object.fromEntries([...found.keys()].map((k) => [k, catalog[k] ?? '']));
    writeFileSync(file, JSON.stringify(next, null, 2) + '\n');
    console.log(`${brick.catalog} : ${found.size} textes, ${Object.values(next).filter((v) => !v).length} à traduire.`);
    continue;
  }
  for (const [key, where] of found) {
    if (!catalog[key]) problems.push(`${where} : sans traduction : ${JSON.stringify(key)}`);
    else if (placeholders(key) !== placeholders(catalog[key])) problems.push(`${where} : {n} différents : ${JSON.stringify(catalog[key])}`);
  }
  for (const key of Object.keys(catalog)) if (!found.has(key)) problems.push(`${brick.catalog} : traduction orpheline : ${JSON.stringify(key)}`);
}

if (problems.length) {
  console.error(problems.slice(0, 30).join('\n') + (problems.length > 30 ? `\n… et ${problems.length - 30} autre(s)` : ''));
  console.error('`node scripts/i18n-test.mjs --write` met les en.json à jour (textes à traduire vides).');
  process.exit(1);
}
if (!write) console.log(`ok : ${total} textes traduits`);
