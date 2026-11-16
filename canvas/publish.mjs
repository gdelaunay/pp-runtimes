// Release : construit le front (npm ci d'abord sans node_modules) puis publie le binaire autonome qui l'embarque (toujours à jour).
// --no-front : publie sans front (pas de npm, rien d'embarqué). Les autres arguments passent à dotnet publish (-r <rid>…).
// Usage : node publish.mjs [--no-front] [options de dotnet publish]
import { spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
const noFront = args.includes('--no-front');
const publishArgs = args.filter((a) => a !== '--no-front');

function run(command, cmdArgs, cwd) {
  // Windows : shell requis pour npm (.cmd) ; une seule chaîne commandée pour éviter args+shell (DEP0190)
  const quote = (a) => (/[\s"]/.test(a) ? `"${a.replace(/"/g, '\\"')}"` : a);
  const result = process.platform === 'win32'
    ? spawnSync([command, ...cmdArgs.map(quote)].join(' '), { cwd, stdio: 'inherit', shell: true })
    : spawnSync(command, cmdArgs, { cwd, stdio: 'inherit' });
  if (result.status !== 0) process.exit(result.status ?? 1);
}

if (!noFront) {
  const front = path.join(root, 'frontend/react');
  // Clone neuf : dépendances du front à installer
  if (!existsSync(path.join(front, 'node_modules'))) run('npm', ['ci'], front);
  run('npm', ['run', 'build'], front);
}
run('dotnet', ['publish', 'engine/src', '-c', 'Release', ...(noFront ? ['-p:IncludeFrontend=false'] : []), ...publishArgs], root);
