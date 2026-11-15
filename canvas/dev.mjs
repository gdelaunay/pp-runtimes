// Dev : le moteur (dotnet watch … dev, port 5180, hot reload) et le front à chaud (Vite, port 5173, proxy vers le moteur).
// Les deux s'arrêtent ensemble (Ctrl+C, ou la mort de l'un). Usage : node dev.mjs [app] [options de dev]
import { spawn } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.dirname(fileURLToPath(import.meta.url));
const children = [];
let stopping = false;

function run(name, command, args, cwd) {
  // Windows : shell requis pour npm (.cmd) ; une seule chaîne commandée pour éviter args+shell (DEP0190)
  const quote = (a) => (/[\s"]/.test(a) ? `"${a.replace(/"/g, '\\"')}"` : a);
  const child = process.platform === 'win32'
    ? spawn([command, ...args.map(quote)].join(' '), { cwd, stdio: 'inherit', shell: true })
    : spawn(command, args, { cwd, stdio: 'inherit' });
  children.push(child);
  child.on('exit', (code) => {
    if (stopping) return;
    console.log(`${name} s'est arrêté (code ${code}) : arrêt de l'autre.`);
    stop(code ?? 0);
  });
  return child;
}

function stop(code) {
  if (stopping) return;
  stopping = true;
  for (const child of children) {
    if (child.exitCode !== null) continue;
    // shell:true sur Windows : le vrai processus est sous cmd, taskkill prend l'arbre
    if (process.platform === 'win32') spawn('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
    else child.kill('SIGTERM');
  }
  process.exit(code);
}

process.on('SIGINT', () => stop(0));
process.on('SIGTERM', () => stop(0));

run('moteur', 'dotnet', ['watch', '--project', 'engine/src', 'run', '--', 'dev', '--front-port', '5173', ...process.argv.slice(2)], root);
run('front', 'npm', ['run', 'dev'], path.join(root, 'frontend/react'));
console.log('front à chaud : http://localhost:5173 (moteur : http://localhost:5180)');
