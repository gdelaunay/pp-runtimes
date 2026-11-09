// @vitest-environment jsdom
import { createRoot } from 'react-dom/client';
import { afterEach, describe, expect, it } from 'vitest';
import { createApi, type Api } from './api';
import { Host } from './host';

// Le piège à ne pas reprendre : une dépendance d'effet dont l'identité change à chaque rendu relance le démarrage en
// boucle — un WebSocket ouvert puis refermé aussitôt par tour (« closed before the connection is established ») et un
// `history.replaceState` à chaque tour, que le navigateur finit par étrangler. D'où ce test qui compte.
class FakeResizeObserver {
  observe(): void {}
  disconnect(): void {}
  unobserve(): void {}
}
(globalThis as { ResizeObserver?: unknown }).ResizeObserver ??= FakeResizeObserver;

class FakeSocket {
  static urls: string[] = [];
  readyState = 0;
  onopen: (() => void) | null = null;
  onclose: (() => void) | null = null;
  onerror: (() => void) | null = null;
  onmessage: ((e: { data: string }) => void) | null = null;
  constructor(url: string) {
    FakeSocket.urls.push(url);
  }
  send(): void {}
  close(): void {
    this.readyState = 3;
    this.onclose?.();
  }
}
(globalThis as { WebSocket?: unknown }).WebSocket = FakeSocket;

const wait = async (ms = 20) => new Promise((resolve) => setTimeout(resolve, ms));

// Budget large : sous Vitest parallèle, le premier rendu de Fluent (griffel, providers) dépasse aisément les 2 s
async function until(label: string, done: () => boolean): Promise<void> {
  for (let i = 0; i < 500; i++) {
    if (done()) return;
    await wait();
  }
  throw new Error(`timeout : ${label}`);
}

const mounted: (() => void)[] = [];
afterEach(() => {
  for (const unmount of mounted.splice(0)) unmount();
  FakeSocket.urls = [];
});

// Un hôte qui répond la même chose à tout : la liste d'apps ouverte
function host(list: unknown[]): { api: Api; calls: string[] } {
  const calls: string[] = [];
  const api = createApi((async (url: string) => {
    calls.push(String(url));
    // les miettes du panneau attendent un listing ; un dépôt poste les octets et reçoit l'app ouverte
    const body = String(url).startsWith('/fs')
      ? { path: null, parent: null, folders: [] }
      : String(url) === '/app/upload'
        ? { id: 'up1', name: 'Deposee', path: 'temp/Deposee.msapp', loaded: '' }
        : list;
    return { ok: true, status: 200, statusText: '', text: async () => JSON.stringify(body) } as unknown as Response;
  }) as unknown as typeof fetch);
  return { api, calls };
}

async function mount(api: Api) {
  const root = document.createElement('div');
  document.body.append(root);
  const tree = createRoot(root);
  mounted.push(() => {
    tree.unmount();
    root.remove();
  });
  tree.render(<Host api={api} wsBase="ws://test/ws" />);
  return root;
}

describe('host', () => {
  it('ouvre la seule app chargée, une fois', async () => {
    const { api, calls } = host([{ id: 'a1', name: 'MonApp', path: 'C:\\Dev\\MonApp', loaded: '' }]);
    await mount(api);
    await until('socket ouvert', () => FakeSocket.urls.length > 0);
    expect(calls).toEqual(['/app']);
    expect(FakeSocket.urls).toEqual(['ws://test/ws/a1']);
    // Rien ne boucle : attendre encore ne crée ni requête ni socket
    await wait(80);
    expect(calls).toEqual(['/app']);
    expect(FakeSocket.urls).toHaveLength(1);
  });

  // La page s'ouvre sur la vue app, vide : « Changer d'app » pose le panneau d'exploration sur la scène, sans la quitter
  it('sans app chargée, ouvre la vue app vide et ne connecte rien', async () => {
    const { api, calls } = host([]);
    const root = await mount(api);
    // La vue app vide s'affiche avant même la lecture de la liste : c'est bien le `GET /app` qu'on attend
    await until('liste lue', () => calls.length > 0);
    await until('vue app', () => root.textContent?.includes('Aucune app ouverte') ?? false);
    expect(calls).toEqual(['/app']);
    expect(FakeSocket.urls).toEqual([]);
    expect(root.querySelector('.explorerpanel')).toBeNull();

    // « Changer d'app » ouvre le panneau (premier `GET /fs` pour les racines), referme sans requête de plus,
    // et ne connecte rien : le cadre reste visible, vide
    const change = [...root.querySelectorAll('button')].find((b) => b.getAttribute('aria-label') === "Changer d'app");
    change?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('panneau', () => root.querySelector('.explorerpanel') !== null);
    await until('racines lues', () => calls.includes('/fs'));
    expect(calls).toEqual(['/app', '/fs']);
    expect(FakeSocket.urls).toEqual([]);
    change?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('panneau refermé', () => root.querySelector('.explorerpanel') === null);
    expect(calls).toEqual(['/app', '/fs']);
  });

  // Le survol d'un fichier fait apparaître la carte de dépôt ; le lâcher poste les octets et branche l'app
  it('déposer un .msapp ouvre la page dessus', async () => {
    const { api, calls } = host([]);
    const root = await mount(api);
    // attendre que le montage ait eu lieu et que les écouteurs de dépôt soient en place
    await until('hôte prêt', () => calls.length > 0);
    const drag = (type: string, files: { name: string }[] = []) => {
      const event = new Event(type);
      Object.defineProperty(event, 'dataTransfer', { value: { types: ['Files'], files } });
      window.dispatchEvent(event);
    };
    drag('dragenter');
    await until('carte de dépôt', () => root.querySelector('.droppanel') !== null);
    drag('dragleave');
    await until('carte refermée', () => root.querySelector('.droppanel') === null);

    // hors cible : un dépôt sans archive se dit, ne branche rien
    drag('dragenter');
    drag('drop', [{ name: 'note.txt' }]);
    await until('refus', () => root.textContent?.includes('.zip d') ?? false);
    expect(FakeSocket.urls).toEqual([]);

    // .msapp puis .zip d'export : les deux se postent, la page se rebranche à chaque dépôt
    drag('dragenter');
    drag('drop', [{ name: 'Deposee.msapp' }]);
    await until('app déposée branchée', () => FakeSocket.urls.length > 0);
    drag('dragenter');
    drag('drop', [{ name: 'Export.zip' }]);
    await until('zip déposé branché', () => FakeSocket.urls.length > 1);
    expect(FakeSocket.urls).toEqual(['ws://test/ws/up1', 'ws://test/ws/up1']);
  });
});
