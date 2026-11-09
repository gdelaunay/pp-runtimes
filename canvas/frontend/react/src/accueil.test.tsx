// @vitest-environment jsdom
import { createRoot } from 'react-dom/client';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Accueil } from './accueil';
import type { Api, AppInfo } from './api';

// L'accueil dans le navigateur : ce qu'un chemin saisi, repris d'une app ouverte ou d'un récent provoque, et ce que
// la page dit d'un refus du moteur. L'explorateur, lui, n'est que la projection de GET /fs (api.test.ts, FoldersTests).
// jsdom n'a pas de ResizeObserver : le MessageBar de Fluent s'en sert pour mesurer son repli
class FakeResizeObserver {
  observe(): void {}
  disconnect(): void {}
  unobserve(): void {}
}
(globalThis as { ResizeObserver?: unknown }).ResizeObserver ??= FakeResizeObserver;

const wait = async (ms = 20) => new Promise((resolve) => setTimeout(resolve, ms));

// React installe son propre tracker sur `value` : écrire `field.value` ne déclenche pas son `onChange`. Ce que font
// les banques de tests React : le setter du prototype, puis un `input` qui bouge.
function typeInto(element: HTMLInputElement, value: string): void {
  const setter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value')?.set;
  if (!setter) throw new Error('setter `value` introuvable');
  setter.call(element, value);
  element.dispatchEvent(new Event('input', { bubbles: true }));
}

function click(root: HTMLElement, label: string): void {
  const button = [...root.querySelectorAll('button')].find(
    (each) => each.textContent?.trim() === label || each.getAttribute('aria-label') === label,
  );
  if (!button) throw new Error(`bouton « ${label} » introuvable`);
  button.dispatchEvent(new MouseEvent('click', { bubbles: true }));
}

const api = (over: Partial<Api> = {}): Api => ({
  apps: async () => [],
  open: async (path) => ({ id: 'a1', name: path, path, loaded: '' }),
  reload: async (id) => ({ id, name: '', path: '', loaded: '' }),
  close: async () => {},
  browse: async () => ({ path: null, parent: null, folders: [] }),
  ...over,
});

const mounted: (() => void)[] = [];

beforeEach(() => localStorage.clear());
afterEach(() => {
  for (const unmount of mounted.splice(0)) unmount();
});

async function mount(props: { api?: Api; apps?: AppInfo[]; notice?: string | null; onOpen?: (path: string) => Promise<void>; onClose?: (id: string) => Promise<void> } = {}) {
  const root = document.createElement('div');
  document.body.append(root);
  const tree = createRoot(root);
  mounted.push(() => {
    tree.unmount();
    root.remove();
  });
  tree.render(
    <Accueil
      api={props.api ?? api()}
      apps={props.apps ?? []}
      notice={props.notice ?? null}
      onOpen={props.onOpen ?? (async () => {})}
      onClose={props.onClose ?? (async () => {})}
    />,
  );
  await wait();
  return root;
}

describe('accueil', () => {
  it('ouvre le chemin saisi', async () => {
    const opened: string[] = [];
    const root = await mount({ onOpen: async (path) => void opened.push(path) });
    typeInto(root.querySelector('#app-path') as HTMLInputElement, 'C:\\Dev\\MonApp');
    await wait();
    click(root, 'Ouvrir');
    await wait();
    expect(opened).toEqual(['C:\\Dev\\MonApp']);
    // Le chemin saisi devient un récent, proposé au prochain passage
    expect(root.textContent).toContain('Récents');
    expect(JSON.parse(localStorage.getItem('pp-canvas.recent') ?? '[]')).toEqual(['C:\\Dev\\MonApp']);
  });

  it('affiche le refus du moteur et ne garde pas de récent', async () => {
    const root = await mount({
      onOpen: async () => {
        throw new Error("C:\\x : dossier Src absent, ce n'est pas une canvas app");
      },
    });
    typeInto(root.querySelector('#app-path') as HTMLInputElement, 'C:\\x');
    await wait();
    click(root, 'Ouvrir');
    await wait();
    expect(root.textContent).toContain('dossier Src absent');
    expect(localStorage.getItem('pp-canvas.recent')).toBeNull();
  });

  it('reprend une app déjà ouverte, et la ferme', async () => {
    const opened: string[] = [];
    const closed: string[] = [];
    const apps: AppInfo[] = [{ id: 'a1', name: 'MonApp', path: 'C:\\Dev\\MonApp', loaded: '' }];
    const root = await mount({ apps, onOpen: async (path) => void opened.push(path), onClose: async (id) => void closed.push(id) });
    click(root, 'MonApp');
    click(root, 'Fermer MonApp');
    await wait();
    expect(opened).toEqual(['C:\\Dev\\MonApp']);
    expect(closed).toEqual(['a1']);
  });

  it('dit ce que l hôte a à dire avant toute ouverture', async () => {
    const root = await mount({ notice: 'le runtime de dev ne répond pas' });
    expect(root.textContent).toContain('le runtime de dev ne répond pas');
  });

  // Le navigateur ne livre aucun chemin : sans explorateur, un récent est le seul raccourci vers un chemin connu
  it('reprend un récent', async () => {
    localStorage.setItem('pp-canvas.recent', JSON.stringify(['C:\\Dev\\Autre']));
    const opened: string[] = [];
    const root = await mount({ onOpen: async (path) => void opened.push(path) });
    click(root, 'C:\\Dev\\Autre');
    await wait();
    expect(opened).toEqual(['C:\\Dev\\Autre']);
  });
});
