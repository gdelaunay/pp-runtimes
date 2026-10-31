// Lancement du moteur Power Fx (.NET) : compilé au premier appel, puis à chaque modification de ses sources.
// dotnet : PATH, sinon installation utilisateur sans admin (%LOCALAPPDATA%\Microsoft\dotnet, ~/.dotnet).
import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, statSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';

const dir = import.meta.dirname;
const out = join(dir, 'bin', 'out');
const dll = join(out, 'PpFx.dll');

function findDotnet() {
  const exe = process.platform === 'win32' ? 'dotnet.exe' : 'dotnet';
  const candidates = [
    process.env.DOTNET_ROOT && join(process.env.DOTNET_ROOT, exe),
    process.env.LOCALAPPDATA && join(process.env.LOCALAPPDATA, 'Microsoft', 'dotnet', exe),
    join(homedir(), '.dotnet', exe),
  ].filter(Boolean);
  const local = candidates.find((c) => existsSync(c));
  if (local) return local;
  const probe = spawnSync(exe, ['--version'], { encoding: 'utf8' });
  return probe.status === 0 ? exe : null;
}

const sources = () => readdirSync(dir).filter((f) => /\.(cs|csproj)$/.test(f)).map((f) => statSync(join(dir, f)).mtimeMs);

function env(dotnet) {
  const root = dotnet.includes('/') || dotnet.includes('\\') ? join(dotnet, '..') : undefined;
  return { ...process.env, ...(root && { DOTNET_ROOT: root }), DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1' };
}

let ready;
function build() {
  if (ready) return ready;
  const dotnet = findDotnet();
  if (!dotnet) throw new Error('SDK .NET introuvable (PATH, DOTNET_ROOT ou %LOCALAPPDATA%\\Microsoft\\dotnet) : formules non vérifiées');
  if (!existsSync(dll) || Math.max(...sources()) > statSync(dll).mtimeMs) {
    const r = spawnSync(dotnet, ['build', dir, '-c', 'Release', '-o', out, '--nologo', '-v', 'q'], { encoding: 'utf8', env: env(dotnet) });
    if (r.status !== 0) throw new Error(`compilation du moteur Power Fx échouée :\n${(r.stdout + r.stderr).trim()}`);
  }
  return (ready = dotnet);
}

function exec(input) {
  const dotnet = build();
  const r = spawnSync(dotnet, [dll], { input: JSON.stringify(input), encoding: 'utf8', env: env(dotnet), maxBuffer: 256 * 1024 * 1024 });
  if (r.status !== 0) throw new Error(`moteur Power Fx : ${(r.stderr || r.stdout).trim().split('\n')[0]}`);
  return JSON.parse(r.stdout);
}

const run = (input) => exec(input).diagnostics;

// model : voir Model.cs. Renvoie les diagnostics bruts du moteur.
export const checkApp = (model) => run(model);

// Tests Test Studio exécutés sur le runtime (TestRunner.cs) : { app: modèle, properties, suites } → rapport par suite
export const runTests = (tests) => exec({ tests }).suites;
