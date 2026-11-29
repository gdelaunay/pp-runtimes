// @vitest-environment jsdom
import { createRoot } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { Api, Listing } from './api';
import { displayed, crumbsOf, Explorer } from './explorer';

// jsdom n'a pas de ResizeObserver : le Spinner et les boutons Fluent s'en passent, mais le MessageBar l'exige
(globalThis as { ResizeObserver?: unknown }).ResizeObserver ??= class {
  observe(): void {}
  disconnect(): void {}
  unobserve(): void {}
};

const wait = async (ms = 20) => new Promise((resolve) => setTimeout(resolve, ms));

// Les rendus React concurrents en jsdom ne tombent pas à date fixe : on attend le fait, pas le temps
async function until(label: string, done: () => boolean): Promise<void> {
  for (let i = 0; i < 200; i++) {
    if (done()) return;
    await wait();
  }
  throw new Error(`timeout : ${label}`);
}

const listing = (path: string | null, folders: Listing['folders'], parent: string | null = null): Listing => ({
  path,
  parent,
  folders,
});

const mounted: (() => void)[] = [];
beforeEach(() => {
  localStorage.clear();
  vi.resetModules();
});
afterEach(() => {
  for (const unmount of mounted.splice(0)) unmount();
});

async function mount(api: Api) {
  const root = document.createElement('div');
  document.body.append(root);
  const tree = createRoot(root);
  mounted.push(() => {
    tree.unmount();
    root.remove();
  });
  const picked: string[] = [];
  tree.render(<Explorer api={api} onPick={(path) => picked.push(path)} />);
  await wait();
  return { root, picked };
}

function clickButton(root: HTMLElement, label: string): void {
  const button = [...root.querySelectorAll('button')].find(
    (each) => each.textContent?.trim() === label || each.getAttribute('aria-label') === label,
  );
  if (!button) throw new Error(`bouton « ${label} » introuvable`);
  button.dispatchEvent(new MouseEvent('click', { bubbles: true }));
}

describe('crumbs', () => {
  it("décompose un chemin Windows : racine « / » d'abord, la miette disque garde le séparateur", () => {
    expect(crumbsOf('C:\\Users\\Goulwen')).toEqual([
      { label: '/', path: null },
      { label: 'C:', path: 'C:\\' },
      { label: 'Users', path: 'C:\\Users' },
      { label: 'Goulwen', path: 'C:\\Users\\Goulwen' },
    ]);
  });

  it('décompose un chemin POSIX avec la racine en tête', () => {
    expect(crumbsOf('/home/dev')).toEqual([
      { label: '/', path: null },
      { label: 'home', path: '/home' },
      { label: 'dev', path: '/home/dev' },
    ]);
  });

  it('les racines ne sont que la miette « / »', () => {
    expect(crumbsOf(null)).toEqual([{ label: '/', path: null }]);
  });

  it('tronque à 4 au plus : tête, « … », trois derniers', () => {
    const deep = crumbsOf('C:\\a\\b\\c\\d\\e');
    expect(deep.length).toBe(7);
    const shown = displayed(deep);
    expect(shown.map((c) => (typeof c === 'string' ? c : c.label))).toEqual(['/', '…', 'c', 'd', 'e']);
    expect(displayed(crumbsOf('C:\\a\\b'))).toHaveLength(4); // court : rien n'est caché
  });
});

describe('explorateur', () => {
  it('liste les racines, descend, et ouvre un dossier-app', async () => {
    const browsed: (string | null | undefined)[] = [];
    const api = {
      apps: async () => [],
      open: async (path: string) => ({ id: '', name: '', path, loaded: '' }),
      reload: async (id: string) => ({ id, name: '', path: '', loaded: '' }),
      close: async () => {},
      browse: async (path?: string | null) => {
        browsed.push(path);
        return path
          ? listing(path, [], 'C:\\')
          : listing(null, [
              { name: 'C:', path: 'C:\\', app: false },
              { name: 'MonApp', path: 'C:\\MonApp', app: true },
            ]);
      },
    } as unknown as Api;
    const { root, picked } = await mount(api);
    await until('racines lues', () => browsed.length > 0);
    expect(browsed).toEqual([null]);
    expect(root.textContent).toContain('C:');

    // descendre dans C:\ (les listes de dossiers y sont vides ici, la miette reste)
    clickButton(root, 'C:');
    await until('descente', () => browsed.at(-1) === 'C:\\');
    await until('C:\\ affiché', () => root.querySelector('nav[aria-label="Chemin exploré"]') !== null);
    // le dernier dossier visité est mémorisé
    expect(localStorage.getItem('pp-canvas-runtime.lastDir')).toBe('C:\\');

    // revenir aux racines (miette « / »), puis ouvrir le dossier-app depuis son bouton d'icône seule
    clickButton(root, '/');
    await until('retour racines', () => browsed.at(-1) === null);
    await until('MonApp affiché', () => [...root.querySelectorAll('button')].some((b) => b.textContent?.trim() === 'Ouvrir'));
    clickButton(root, 'Ouvrir');
    await wait();
    expect(picked).toEqual(['C:\\MonApp']);
  });

  // un .msapp (package) : un fichier, on n'y descend pas — un clic sur la ligne ouvre
  it("un package s'ouvre au clic de sa ligne", async () => {
    const browsed: (string | null | undefined)[] = [];
    const api = {
      browse: async (path?: string | null) => {
        browsed.push(path);
        return listing(null, [{ name: 'MaApp.msapp', path: 'C:\\MaApp.msapp', app: true, package: true }]);
      },
    } as unknown as Api;
    const { root, picked } = await mount(api);
    clickButton(root, 'MaApp.msapp');
    await wait();
    expect(picked).toEqual(['C:\\MaApp.msapp']);
    expect(browsed).toEqual([null]); // on n'a pas cherché à descendre dans le fichier
  });

  it('repart du dernier dossier visité', async () => {
    localStorage.setItem('pp-canvas-runtime.lastDir', 'D:\\MesApps');
    const browsed: (string | null | undefined)[] = [];
    const api = {
      browse: async (path?: string | null) => {
        browsed.push(path);
        return listing(path ?? '', [], null);
      },
    } as unknown as Api;
    await mount(api);
    expect(browsed).toEqual(['D:\\MesApps']);
  });

  it('montre le message de l hôte et reprend aux racines', async () => {
    const api = {
      browse: async (path?: string | null) => {
        if (path) throw new Error(`${path} : dossier introuvable`);
        return listing(null, []);
      },
    } as unknown as Api;
    localStorage.setItem('pp-canvas-runtime.lastDir', 'C:\\Disparu');
    const { root } = await mount(api);
    await until('message de l hôte', () => root.textContent?.includes('dossier introuvable') ?? false);
    clickButton(root, 'Reprendre aux racines');
    await until('racines', () => root.textContent?.includes('/') ?? false);
    expect(root.querySelector('nav[aria-label="Chemin exploré"]')).not.toBeNull();
    // le chemin disparu est oublié : le prochain ouverture du panneau repart des racines, sans erreur
    expect(localStorage.getItem('pp-canvas-runtime.lastDir')).toBeNull();
  });
});
