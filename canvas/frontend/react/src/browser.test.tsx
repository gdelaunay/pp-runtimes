// @vitest-environment jsdom
import { createRoot } from 'react-dom/client';
import { afterEach, describe, expect, it, onTestFinished, vi } from 'vitest';
import { App } from './App';
import { Client } from './client';
import { RuntimeProvider } from './runtime';
import type { Batch } from './protocol';
import { Store } from './store';
import { ELEMENTS, START } from './testdata';

// PDF.js : jsdom n'a ni worker ni canvas ; un document de 3 pages, sauf l'URL « echec »
vi.mock('pdfjs-dist', () => ({
  GlobalWorkerOptions: {},
  getDocument: ({ url }: { url: string }) => ({
    promise: url.includes('echec') ? Promise.reject(new Error('CORS'))
      : Promise.resolve({
        numPages: 3, fingerprints: ['f'], loadingTask: { destroy: async () => {} },
        // Page de 600 × 800 points ; son texte porte le mot cherché
        getPage: async () => ({
          getViewport: () => ({ width: 600, height: 800 }),
          render: () => ({ promise: Promise.resolve(), cancel: () => {} }),
          getTextContent: async () => ({ items: [{ str: 'Fusce magna sed', transform: [1, 0, 0, 1, 30, 760], width: 90, height: 12 }] }),
        }),
      }),
  }),
}));

// Le chemin du navigateur : montage React client, effets, `useSyncExternalStore`, clic réel sur un
// bouton rendu, frappe réelle dans un champ, et ce qui repart sur le socket. Le socket est factice
// — sous jsdom, le `WebSocket` natif de Node se casse la figure (jsdom remplace `Event`) ; ce n'est
// pas notre code. Le vrai bout d'essai du protocole reste `live.test.tsx`.
class FakeSocket {
  readyState = 1;
  sent: Record<string, unknown>[] = [];
  onopen: (() => void) | null = null;
  onclose: (() => void) | null = null;
  onmessage: ((e: { data: string }) => void) | null = null;

  send(data: string): void {
    // Le premier message (données de SaveData, `client.test.ts`) n'est pas un événement de l'UI
    const message = JSON.parse(data) as Record<string, unknown>;
    if (!('storage' in message)) this.sent.push(message);
  }

  close(): void {
    this.readyState = 3;
  }

  emit(batch: Batch): void {
    this.onmessage?.({ data: JSON.stringify(batch) });
  }
}

const wait = async (ms = 30) => new Promise((resolve) => setTimeout(resolve, ms));

// React installe son propre tracker sur `value` (propriété own de l'élément) : écrire
// `field.value` ne déclenche pas son `onChange`. Ce que font les banques de tests React : le setter
// du prototype, puis un `input` qui bouge.
function typeInto(element: HTMLInputElement, value: string): void {
  const setter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value')?.set;
  if (!setter) throw new Error('setter `value` introuvable');
  setter.call(element, value);
  element.dispatchEvent(new Event('input', { bubbles: true }));
}

async function until(label: string, done: () => boolean): Promise<void> {
  for (let i = 0; i < 100; i++) {
    if (done()) return;
    await wait();
  }
  throw new Error(`timeout : ${label}`);
}

// jsdom n'a pas de ResizeObserver : la branche qui relit la taille après un glisser de poignée ne
// s'exécuterait jamais. Un faux observateur la rend testable.
class FakeResizeObserver {
  static instances: FakeResizeObserver[] = [];
  callback: (entries: { contentRect: { width: number; height: number } }[]) => void;

  constructor(callback: FakeResizeObserver['callback']) {
    this.callback = callback;
    FakeResizeObserver.instances.push(this);
  }

  target?: Element;

  observe(target: Element): void {
    this.target = target;
  }
  disconnect(): void {}

  resize(width: number, height: number): void {
    this.callback([{ contentRect: { width, height } }]);
  }
}

type Size = { width: number; height: number };

// Montages du test en cours, démontés après lui : sinon leurs ids (`#Accueil`, `#txtNom`) restent dans
// `document` et un `getElementById` des tests suivants lirait le mauvais élément.
const mounted: (() => void)[] = [];
afterEach(() => {
  for (const unmount of mounted.splice(0)) unmount();
});

// Monte l'app sur un socket factice avec le lot donné (layout compris).
async function mount(batch: Batch) {
  const socket = new FakeSocket();
  const store = new Store();
  const client = new Client(store, 'ws://test', { open: () => socket as unknown as WebSocket });
  const root = document.createElement('div');
  document.body.append(root);
  const tree = createRoot(root);
  mounted.push(() => {
    client.close();
    tree.unmount();
    root.remove();
  });
  tree.render(<RuntimeProvider runtime={{ store, client }}><App /></RuntimeProvider>);
  client.start();
  socket.onopen?.();
  socket.emit(batch);
  await until('cadre monté', () => root.querySelector('.box') !== null);
  const resizes = () => socket.sent.filter((message) => 'resize' in message);
  const lastResize = () => resizes().at(-1)?.resize as Size | undefined;
  // Les entrées Largeur/Hauteur portent la taille courante (le texte « l × h px » n'existe plus dans le panneau)
  const sizeInputs = () => [...root.querySelectorAll('.sizes input')].map((input) => (input as HTMLInputElement).value);
  return { root, seen: (text: string) => root.innerHTML.includes(text), lastResize, sizeInputs, socket };
}

describe('montage dans le DOM', () => {
  it('rend l écran, envoie le clic, et suit les valeurs', async () => {
    const { root, seen, socket } = await mount(START);
    const field = () => document.getElementById('txtNom') as HTMLInputElement; // le chrome a ses propres champs, et txtDiffere est un autre texte
    await until('écran rendu', () => seen('Tâches (2)'));
    expect(field().value).toBe('Nouvelle');
    expect(root.innerHTML).toMatch(/left:\s?20px/); // jsdom sérialise les styles avec un espace
    expect(root.innerHTML).toContain('Écran Accueil');
    expect(root.innerHTML).toContain('micNote · TypeFutur');

    // L'écran occupe le viewport : `Screen.Width/Height` sont à `null`, et une boîte à hauteur 0
    // avec `overflow: hidden` rogne tous les contrôles (ce que seul un vrai moteur de rendu voit).
    const screen = root.querySelector('#Accueil') as HTMLElement;
    expect(screen.style.width).toBe('100%');
    expect(screen.style.height).toBe('100%');

    // Le nom Power Apps est l'identifiant DOM, y compris derrière un préfixe d'instance.
    expect(root.querySelector('#btnAjouter')).toBeTruthy();
    expect(root.querySelector('#lblTitre')?.textContent).toContain('Tâches (2)');
    expect(document.getElementById('cmpA/lblValeur')?.textContent).toBe('10');

    // Clic sur le bouton de l'app (les boutons du chrome de la sous-fenêtre sont avant lui dans le DOM).
    const button = root.querySelector('#btnAjouter');
    expect(button?.textContent).toBe('Ajouter');
    button?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('select parti', () => socket.sent.length === 1);
    expect(socket.sent[0]).toEqual({ seq: 1, select: 'btnAjouter' });

    // Le lot du runtime suit, et la valeur change à l'écran.
    socket.emit({ ack: 1, busy: false, props: { 'lblTitre.Text': 'Tâches (3) — Ana — 1' } });
    await until('titre après clic', () => seen('Tâches (3)'));

    // Frappe : `input` à chaque frappe, `change` à la sortie du champ.
    typeInto(field(), 'Alpha');
    await until('input parti', () => socket.sent.length === 2);
    expect(socket.sent[1]).toEqual({ seq: 2, input: 'txtNom.Text', value: 'Alpha' });
    expect(field().value).toBe('Alpha'); // la saisie locale reste affichée pendant que c'est en vol
    field().dispatchEvent(new FocusEvent('focusout', { bubbles: true })); // React écoute `focusout`
    await until('change parti', () => socket.sent.length === 3);
    expect(socket.sent[2]).toEqual({ seq: 3, change: 'txtNom' });

    // Règle du champ qui a le focus : une valeur dont l'ack est antérieur à notre dernier `seq` ne
    // doit pas écraser la saisie en vol (3 envoyé, ack 1 reçu). Acceptée (ack 3), elle la remplace.
    socket.emit({ ack: 1, busy: false, props: { 'txtNom.Text': 'Nouvelle' } });
    await wait();
    expect(field().value).toBe('Alpha');
    socket.emit({ ack: 3, busy: false, props: { 'txtNom.Text': 'Alpha' } });
    await wait();
    expect(field().value).toBe('Alpha');

    // Une entrée changée par l'app (ici un `Reset` publié par un timer, `ack: null`) remplace la saisie.
    socket.emit({ ack: null, busy: false, props: { 'txtNom.Text': '' } });
    await until('saisie remplacée', () => field().value === '');

    // Saisie différée (DelayOutput vrai) : rien ne part pendant la frappe, une seule valeur après la pause.
    const delayed = document.getElementById('txtDiffere') as HTMLInputElement;
    const inputs = () => socket.sent.filter((message) => message.input === 'txtDiffere.Text');
    expect(delayed.placeholder).toBe('saisie différée');
    typeInto(delayed, 'A');
    typeInto(delayed, 'Al');
    await wait();
    expect(inputs()).toHaveLength(0);
    await until('différée partie', () => inputs().length === 1);
    expect(socket.sent[3]).toEqual({ seq: 4, input: 'txtDiffere.Text', value: 'Al' });

    // La frappe reprend pendant que la valeur précédente est en vol : son ack ne doit pas écraser la
    // frappe en attente.
    typeInto(delayed, 'Alph');
    socket.emit({ ack: 4, busy: false, props: { 'txtDiffere.Text': 'Al' } });
    await wait();
    expect(delayed.value).toBe('Alph');

    // La valeur en attente part avant le change.
    delayed.dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('différée puis change', () => socket.sent.length === 6);
    expect(socket.sent[4]).toEqual({ seq: 5, input: 'txtDiffere.Text', value: 'Alph' });
    expect(socket.sent[5]).toEqual({ seq: 6, change: 'txtDiffere' });

    // Reconnexion : le runtime renvoie tout l'écran ; le brouillon en vol est abandonné (plus de réponse
    // attendue) et une valeur différée en attente ne part pas au nouveau runtime.
    typeInto(field(), 'en vol');
    await until('frappe envoyée', () => socket.sent.some((message) => message.seq === 7));
    typeInto(delayed, 'périmé');
    expect(field().value).toBe('en vol');
    socket.emit({ ...START, ack: 0 });
    await until('brouillon abandonné', () => field().value === 'Nouvelle' && delayed.value === '');
    await wait(600);
    expect(socket.sent.some((message) => message.value === 'périmé')).toBe(false);

    // En Réactif, la taille de la sous-fenêtre est rapportée au moteur à chaque changement ; elle part des
    // dimensions de conception reçues, pas d'une taille d'avant.
    const responsive = { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false } as const;
    socket.emit({ ack: 5, busy: false, app: responsive });
    const resizes = () => socket.sent.filter((message) => 'resize' in message);
    await until('resize envoyé', () => resizes().length === 1);
    expect(resizes()[0]?.resize).toEqual({ width: 800, height: 600 });

    // Runtime relancé : nouveau layout, même taille ; elle est renvoyée (le moteur l'a oubliée).
    socket.emit({ ack: 0, busy: false, app: { ...responsive } });
    await until('resize renvoyé', () => resizes().length === 2);
  });

  // Galerie : sa fenêtre part au montage ; clic dans le vide d'une ligne → la ligne, sur un contrôle → le contrôle (le bouton
  // a son propre clic) ; un VisibleIndex publié une fois le défilement traité replace la galerie, qui renvoie sa fenêtre
  it('galerie : fenêtre, clics, VisibleIndex du moteur', async () => {
    const { root, socket } = await mount({ ...START, props: { ...START.props, 'galItems.Visible': true } });
    const viewports = () => socket.sent.filter((message) => 'viewport' in message);
    await until('fenêtre envoyée', () => viewports().length === 1);
    expect(viewports()[0]).toMatchObject({ viewport: 'galItems', from: 0, count: 3 });

    root.querySelector('[aria-posinset="2"]')?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    document.getElementById('lblLigne#@10')?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    const selects = () => socket.sent.filter((message) => 'select' in message).map((message) => message.select);
    await until('clics envoyés', () => selects().length === 2);
    expect(selects()).toEqual(['galItems#@11', 'lblLigne#@10']);

    const list = root.querySelector('[role="list"]') as HTMLElement;
    socket.emit({ ack: socket.sent.at(-1)?.seq as number, busy: false, props: { 'galItems.VisibleIndex': 3 } });
    await until('galerie replacée', () => list.scrollTop === 210);
    await until('fenêtre renvoyée', () => viewports().length === 2);
    expect(viewports()[1]).toMatchObject({ from: 2 });
  });

  // Galerie flexible (variante VariableHeight) : chaque ligne à la hauteur de son contenu (bas du contenu mesuré sur le
  // DOM), décalages cumulés et pas de TemplatePadding (relevé galF : 81/122/164/185) ; VisibleIndex place à son décalage
  it('galerie flexible : hauteurs de contenu, décalages cumulés, VisibleIndex', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const { root, socket } = await mount({ ...START, props: { ...START.props, 'galFlex.Visible': true } });
      const viewports = () => socket.sent.filter((message) => 'viewport' in message && message.viewport === 'galFlex');
      await until('fenêtre envoyée', () => viewports().length === 1);
      expect(viewports()[0]).toMatchObject({ from: 0, count: 4 });

      // jsdom ne met pas en page : la géométrie rendue est posée sur les enfants, puis l'observateur de la ligne relit
      const geometry = (id: string, top: number, height: number) => {
        const el = document.getElementById(id)!;
        Object.defineProperty(el, 'offsetTop', { value: top, configurable: true });
        Object.defineProperty(el, 'offsetHeight', { value: height, configurable: true });
      };
      const heights = [52, 93, 135, 156];
      heights.forEach((h, i) => {
        geometry(`lblFlex#@${i + 1}`, 0, h);
        geometry(`btnFlex#@${i + 1}`, h, 24);
      });
      const observed = (id: string) => FakeResizeObserver.instances.findLast((o) => o.target === document.getElementById(id));
      // un observateur par ligne, posé sur ses enfants : le dernier suivi est le bouton
      await until('observateurs posés', () => observed('btnFlex#@1') !== undefined);
      heights.forEach((h, i) => observed(`btnFlex#@${i + 1}`)?.resize(100, 24));
      const row = (n: number) => root.querySelector(`#galFlex [aria-posinset="${n}"]`) as HTMLElement;
      await until('hauteurs mesurées', () => row(4).style.height === '180px');
      expect([1, 2, 3, 4].map((n) => row(n).style.top)).toEqual(['5px', '86px', '208px', '372px']);
      expect([1, 2, 3, 4].map((n) => row(n).style.height)).toEqual(['76px', '117px', '159px', '180px']);
      expect((root.querySelector('#galFlex [role="list"] > div') as HTMLElement).style.height).toBe('552px');

      // VisibleIndex 3 : la ligne 3 en haut, à son décalage cumulé ; la fenêtre repart
      const list = root.querySelector('#galFlex [role="list"]') as HTMLElement;
      socket.emit({ ack: socket.sent.at(-1)?.seq as number, busy: false, props: { 'galFlex.VisibleIndex': 3 } });
      await until('galerie replacée', () => list.scrollTop === 208);
      await until('fenêtre renvoyée', () => viewports().length === 2);
      expect(viewports()[1]).toMatchObject({ from: 2, count: 2 });
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });

  // Hauteur automatique : le libellé se rend au contenu, sa hauteur rendue part au moteur (un message pour la même image),
  // et plus rien quand le moteur publie la même hauteur arrondie
  it('AutoHeight : hauteur rendue rapportée au moteur', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const auto = ['lblTitre', 'lblCache', 'lnkModerne'];
      // InteractiveText : `AutoHeight` sans effet (relevé), il garde sa hauteur
      const { socket } = await mount({ ...START, props: { ...START.props, ...Object.fromEntries([...auto, 'lnkInteractif'].map((id) => [`${id}.AutoHeight`, true])), 'lblCache.Visible': true } });
      for (const id of auto) expect((document.getElementById(id) as HTMLElement).style.height).toBe('');
      expect((document.getElementById('lnkInteractif') as HTMLElement).style.height).toBe('30px');
      const observed = (id: string) => FakeResizeObserver.instances.findLast((o) => o.target === document.getElementById(id));
      const report = (id: string, blockSize: number) => (observed(id)?.callback as (entries: unknown[]) => void)([{ borderBoxSize: [{ blockSize }] }]);
      await until('observateurs posés', () => auto.every((id) => observed(id) !== undefined));
      report('lblTitre', 51.6);
      report('lblCache', 93.2);
      report('lnkModerne', 44.8);
      const heights = () => socket.sent.filter((message) => 'heights' in message);
      await until('hauteurs envoyées', () => heights().length === 1);
      expect(heights()[0]?.heights).toEqual({ lblTitre: 51.6, lblCache: 93.2, lnkModerne: 44.8 });

      const before = FakeResizeObserver.instances.length;
      socket.emit({ ack: heights()[0]?.seq as number, busy: false, props: { 'lblTitre.Height': 52 } });
      await until('observateur reposé sur la hauteur publiée', () => FakeResizeObserver.instances.length > before);
      report('lblTitre', 51.8);
      await wait();
      expect(heights()).toHaveLength(1);
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });

  it('DataGrid : une colonne AutoWidth vaut son Width plus une part égale de la place restante', async () => {
    const screen = { name: 'Accueil', components: {}, elements: ELEMENTS.map((e) => (e.name === 'dtTaches' ? { ...e, control: 'DataGrid' } : e)) };
    const { root } = await mount({ ...START, screen, props: { ...START.props, 'dtTaches.Visible': true, 'dtcNom.AutoWidth': true, 'dtcDate.Width': 100 } });
    const width = (id: string) => (root.querySelector(`[id="${id}"]`) as HTMLElement | null)?.style.width;
    // Somme des Width : 198 + 100 ; le corps, 15 px plus étroit, partage la même place (jsdom simplifie le calc)
    await until('part posée', () => width('dtcNom')?.startsWith('calc') === true);
    expect(width('dtcNom')).toBe('calc(198px + round(down, 100% - 298px, 1px))');
    expect(width('dtcNom#@1')).toBe('calc(198px + round(down, 100% - 283px, 1px))');
    expect(width('dtcDate')).toBe('100px');
  });

  it('DataTable : une colonne AutoWidth prend la place restante, la dernière garde son Width', async () => {
    const { root } = await mount({ ...START, props: { ...START.props, 'dtTaches.Visible': true, 'dtcNom.AutoWidth': true, 'dtcDate.Width': 100 } });
    const cell = (id: string) => root.querySelector(`[id="${id}"]`) as HTMLElement | null;
    await until('classe posée', () => cell('dtcNom')?.closest('table')?.classList.contains('pp-autowidth') === true);
    expect(cell('dtcNom')?.style.width).toBe('');
    expect(cell('dtcDate')?.style.width).toBe('100px');
  });
});

describe('sous-fenêtre de l app', () => {
  // Les saisies modernes partagent la même mécanique que le classique (`useField`) : rythme
  // `TriggerOutput.Keypress`, brouillon pendant l'aller-retour, `change` à la sortie du champ ; le
  // nombre part converti, pas en texte.
  it('saisies modernes : un `input` par frappe, brouillon tenu, valeur nombre', async () => {
    const { socket } = await mount(START);
    const text = () => document.getElementById('txtModerne') as HTMLInputElement;
    await until('champ moderne rendu', () => text() !== null);

    const texts = () => socket.sent.filter((message) => message.input === 'txtModerne.Text');
    typeInto(text(), 'A');
    await until('première frappe envoyée', () => texts().length === 1);
    typeInto(text(), 'Ab');
    await until('seconde frappe envoyée', () => texts().length === 2);
    expect(texts().map((message) => message.value)).toEqual(['A', 'Ab']);
    expect(text().value).toBe('Ab');

    // Le brouillon tient tant que l'`ack` ne couvre pas le dernier `seq` envoyé (2 envoyés, ack 1 reçue).
    socket.emit({ ack: 1, busy: false, props: { 'txtModerne.Text': 'Reprise' } });
    await wait();
    expect(text().value).toBe('Ab');

    text().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('change parti', () => socket.sent.some((message) => message.change === 'txtModerne'));

    // Nombre : la valeur envoyée est un nombre, et le champ affiche ce qui est frappé.
    const num = () => document.getElementById('numModerne') as HTMLInputElement;
    await until('nombre rendu', () => num() !== null);
    expect(num().value).toBe('42');
    typeInto(num(), '7');
    await until('nombre envoyé', () => socket.sent.some((message) => message.input === 'numModerne.Value'));
    expect(socket.sent.find((message) => message.input === 'numModerne.Value')!.value).toBe(7);
    expect(num().value).toBe('7');

    // Effacé, le champ part en `Blank` (null sur le fil) et reste vide quand le moteur le confirme, même
    // avec un `Default` publié : un « 0 » ou le défaut renvoyé à l'effacement rendrait le champ
    // impossible à vider.
    typeInto(num(), '');
    await until('effacement envoyé', () => socket.sent.some((message) => message.input === 'numModerne.Value' && message.value === null));
    const cleared = socket.sent.filter((message) => message.input === 'numModerne.Value').at(-1)!.seq as number;
    socket.emit({ ack: cleared, busy: false, props: { 'numModerne.Value': null, 'numModerne.Default': 42 } });
    await until('champ vidé tenu', () => num().value === '');
  });

  // Rythme relevé : rien ne part pendant la frappe ; la date part à la sortie du champ, puis `OnChange`.
  // Un texte refusé ne part pas ; un champ vidé part en blank.
  it('ModernDatePicker saisissable : date publiée à la validation, pas à la frappe', async () => {
    const { socket } = await mount({ ...START, props: { ...START.props, 'dateModerne.IsEditable': true } });
    const field = () => document.getElementById('dateModerne') as HTMLInputElement;
    await until('champ date rendu', () => field() !== null);
    const sent = () => socket.sent.filter((message) => message.input === 'dateModerne.SelectedDate' || message.change === 'dateModerne');
    await wait(); // effets de montage passés : le DatePicker y pose son texte

    typeInto(field(), '15/03/2025');
    await wait();
    expect(sent()).toEqual([]);
    field().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('date validée', () => sent().length === 2);
    expect(sent()[0]!.value).toBe('2025-03-15');
    expect(sent()[1]!.change).toBe('dateModerne');

    socket.sent.length = 0;
    typeInto(field(), 'abc');
    field().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await wait();
    expect(sent().filter((m) => m.change)).toEqual([]); // refus : pas d'OnChange
    expect(field().value).toBe('abc'); // texte gardé, comme au player
    field().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await until('date du jour', () => sent().some((m) => m.change));
    const now = new Date();
    const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
    expect(sent().filter((m) => m.value).at(-1)?.value).toBe(today);
    socket.sent.length = 0;

    typeInto(field(), '');
    field().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('date vidée', () => sent().length === 2);
    expect(sent()[0]!.value).toBeNull();
  });

  // DatePicker classique (relevés) : champ au format ShortDate « 12 novembre 2026 », saisie acceptée au seul format affiché,
  // calendrier rouvert après un refus sur la dernière date valide ; flèches dans la grille, Entrée valide ; liste Année 1970…2050
  it('DatePicker classique : saisie, clavier de la grille, listes Mois et Année', async () => {
    const { socket } = await mount({ ...START, props: { ...START.props, 'dpClassique.IsEditable': true } });
    const picker = () => document.getElementById('dpClassique') as HTMLElement;
    await until('sélecteur rendu', () => picker() !== null);
    const field = () => picker().querySelector('input') as HTMLInputElement;
    const key = (target: Element, k: string) => target.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    const dialog = () => picker().querySelector('[role="dialog"]') as HTMLElement | null;
    const dates = () => socket.sent.filter((m) => m.input === 'dpClassique.SelectedDate').map((m) => m.value);
    expect(field().value).toBe('12 novembre 2026');

    typeInto(field(), '15/03/2025');
    key(field(), 'Enter');
    await until('refus envoyé', () => dates().length === 1);
    expect(dates()).toEqual([null]);
    expect(field().value).toBe('15/03/2025');
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, props: { 'dpClassique.SelectedDate': null } });
    typeInto(field(), '17 mars 2025');
    key(field(), 'Enter');
    await until('date acceptée', () => dates().length === 2);
    expect(dates()[1]).toBe('2025-03-17');
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, props: { 'dpClassique.SelectedDate': '2025-03-17' } });
    await until('champ à jour', () => field().value === '17 mars 2025');

    typeInto(field(), 'abc');
    key(field(), 'Enter');
    await until('refus', () => dates().length === 3);
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, props: { 'dpClassique.SelectedDate': null } });
    await wait();
    expect(field().value).toBe('abc');
    picker().dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('dernière date rétablie', () => dates().length === 4);
    expect(dates()[3]).toBe('2025-03-17');

    await until('calendrier ouvert', () => dialog() !== null);
    const year = dialog()!.querySelector('select[aria-label="Année"]') as HTMLSelectElement;
    expect(year.options).toHaveLength(81);
    expect(year.value).toBe('2025');
    const focused = () => document.activeElement as HTMLElement;
    await until('jour retenu focalisé', () => focused().getAttribute('aria-pressed') === 'true');
    key(focused(), 'ArrowRight');
    await until('lendemain', () => focused().textContent === '18');
    key(focused(), 'ArrowDown');
    await until('semaine suivante', () => focused().textContent === '25');
    key(focused(), 'Enter');
    await until('validé', () => dialog() === null);
    expect(dates()[4]).toBe('2025-03-25');
  });

  // Galerie de cartes (relevé) : un clic choisit la carte, re-clic la garde ; en SelectMultiple, il la bascule et garde
  // le choix simple fait avant
  it('ModernCardGallery : choix simple, puis multiple', async () => {
    const { socket } = await mount(START);
    const cells = () => [...document.querySelectorAll('#cdgModerne [role="gridcell"]')] as HTMLElement[];
    await until('cartes rendues', () => cells().length === 6);
    const cell = (i: number) => cells()[i]!;
    const picks = () => socket.sent.filter((m) => m.pick === 'cdgModerne').map((m) => m.ids);
    // cartes groupées (GroupBy de la fixture) : Watercolor Wonders (@16) puis Studio Collection (@21) en tête
    cell(1).dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('choix simple', () => picks().length === 1);
    expect(picks()[0]).toEqual(['@21']);
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, props: { 'cdgModerne.SelectMultiple': true }, selected: { cdgModerne: ['@21'] } });
    await until('sélecteur carré', () => document.querySelector('#cdgModerne [data-affordance="checkbox"]') !== null);
    cell(0).dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('ajout', () => picks().length === 2);
    expect(picks()[1]).toEqual(['@21', '@16']);
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, selected: { cdgModerne: ['@21', '@16'] } });
    await until('deux choisies', () => cell(0).getAttribute('aria-selected') === 'true');
    cell(1).dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('retrait', () => picks().length === 3);
    expect(picks()[2]).toEqual(['@16']);
  });

  // Lecteur de codes-barres : un clic ouvre le calque de scan ; sans caméra, le message ; « Annuler » ferme et envoie un
  // scan sans code (OnCancel)
  it('BarcodeReader : calque de scan, annulation', async () => {
    const { socket } = await mount(START);
    const button = () => document.querySelector('#bcrLecteur button') as HTMLButtonElement;
    await until('bouton rendu', () => button() !== null);
    button().click();
    const dialog = () => document.querySelector('[role="dialog"][aria-label="Lecture de code-barres"]') as HTMLElement | null;
    await until('calque sans caméra', () => dialog()?.textContent?.includes('Caméra indisponible') === true);
    (dialog()!.querySelector('button') as HTMLButtonElement).click();
    await until('scan annulé', () => socket.sent.some((m) => m.scan === 'bcrLecteur'));
    expect(socket.sent.find((m) => m.scan === 'bcrLecteur')!.codes).toEqual([]);
    expect(dialog()).toBeNull();
  });

  // Caméra : un clic sans flux (pas de caméra) envoie une photo vide (relevé : Photo "" sans autorisation), puis OnSelect
  it('Camera : clic sans flux, photo vide', async () => {
    const { socket } = await mount(START);
    const button = () => document.querySelector('#camPhoto button') as HTMLButtonElement;
    await until('caméra rendue', () => button() !== null);
    button().click();
    await until('photo envoyée', () => socket.sent.some((m) => m.files === 'camPhoto'));
    expect(socket.sent.find((m) => m.files === 'camPhoto')!.items).toEqual([]);
  });

  // Microphone : un clic démarre l'enregistrement (OnStart), un autre l'arrête et envoie l'audio (Audio, OnStop)
  it('Microphone : enregistrement démarré puis arrêté', async () => {
    class FakeRecorder {
      mimeType = 'audio/webm';
      ondataavailable: ((e: { data: Blob }) => void) | null = null;
      onstop: (() => void) | null = null;
      constructor(public stream: { getTracks: () => { stop: () => void }[] }) {}
      start() {}
      stop() {
        this.ondataavailable?.({ data: new Blob(['son'], { type: 'audio/webm' }) });
        this.onstop?.();
      }
    }
    const stream = { getTracks: () => [{ stop: () => {} }] };
    // Micro simulé pour ce test seulement : retiré à la fin (les vues caméra de l'écran ne doivent pas obtenir de flux)
    Object.defineProperty(navigator, 'mediaDevices', {
      configurable: true,
      value: { enumerateDevices: async () => [], getUserMedia: async (c: MediaStreamConstraints) => (c.audio ? stream : Promise.reject(new Error('pas de caméra'))) },
    });
    (globalThis as unknown as { MediaRecorder: unknown }).MediaRecorder = FakeRecorder;
    onTestFinished(() => {
      delete (navigator as unknown as { mediaDevices?: unknown }).mediaDevices;
      delete (globalThis as unknown as { MediaRecorder?: unknown }).MediaRecorder;
    });
    const { socket } = await mount(START);
    const button = () => document.querySelector('#micEnreg button') as HTMLButtonElement;
    await until('micro rendu', () => button() !== null);
    const records = () => socket.sent.filter((m) => m.record === 'micEnreg');
    button().click();
    await until('démarré', () => records().length === 1);
    expect(records()[0]!.audio).toBeUndefined();
    await until('en cours', () => button().getAttribute('aria-label') === "Arrêter l'enregistrement");
    button().click();
    await until('arrêté', () => records().length === 2);
    expect(String(records()[1]!.audio)).toMatch(/^data:audio\/webm;base64,/);
  });

  // Panneau des écrans : l'écran courant marqué ; un clic sur un autre l'ouvre (navigate)
  it('panneau des écrans : clic → navigate', async () => {
    const { socket } = await mount(START);
    await until('panneau replié', () => document.querySelector('button[aria-label="Déplier le panneau"]') !== null);
    (document.querySelector('button[aria-label="Déplier le panneau"]') as HTMLButtonElement).click();
    const item = (name: string) => [...document.querySelectorAll('[role="treeitem"]')].find((e) => e.textContent === name) as HTMLElement | undefined;
    await until('panneau rendu', () => item('Detail') !== undefined);
    expect(item('Accueil')!.getAttribute('aria-current')).toBe('page');
    item('Detail')!.click();
    await until('navigation envoyée', () => socket.sent.some((m) => m.navigate === 'Detail'));
  });

  // Visionneuse PDF : le nombre de pages part au moteur ; un document illisible affiche le calque d'échec et son lien
  it('PDFViewer : pages envoyées, échec affiché', async () => {
    const { socket } = await mount(START);
    const sent = () => socket.sent.filter((m) => m.pdf === 'pdfDoc');
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Document': 'http://hote/ctrllib/pdfViewer/data/SamplePdf.pdf' } });
    // Relevé : deux OnStateChange au chargement, l'échelle à la largeur rapportée avec eux
    await until('pages envoyées', () => sent().length === 2);
    expect(sent().map((m) => m.pages)).toEqual([3, 3]);
    expect(sent()[0]!.zoom).toBeGreaterThan(0);
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Document': 'https://x.fr/echec.pdf' } });
    // Relevé : quatre tentatives, 2,5 s d'écart, le calque n'apparaît qu'après la dernière (≈ 10 s)
    const deadline = Date.now() + 15000;
    while (document.querySelector('#pdfDoc [data-pdf-error]') === null && Date.now() < deadline) await new Promise((r) => setTimeout(r, 250));
    expect(document.querySelector<HTMLAnchorElement>('#pdfDoc a.pdf-open')!.href).toBe('https://x.fr/echec.pdf');
    expect(sent()).toHaveLength(2); // un échec ne rapporte rien de plus
  }, 20000);

  // Relevé (L7) : `Page` imposée saute à sa page, `Zoom` d'une valeur posée en cours de session s'applique, `FindText`
  // surligne la première occurrence ; chacun rapporte un `OnStateChange`
  it('PDFViewer : page imposée, zoom de session, texte cherché', async () => {
    const { socket } = await mount(START);
    const sent = () => socket.sent.filter((m) => m.pdf === 'pdfDoc').map(({ seq: _, ...m }) => m);
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Document': 'http://hote/ctrllib/pdfViewer/data/SamplePdf.pdf' } });
    await until('document lu', () => sent().length === 2);
    const zoom0 = sent()[0]!.zoom as number;

    // Page imposée : un état avec la page 2
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Page': 2 } });
    await until('page rapportée', () => sent().some((m) => m.page === 2));

    // Zoom de session : FitBoth donne une échelle plus petite que la largeur
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Zoom': 'FitBoth' } });
    await until('zoom rapporté', () => sent().some((m) => typeof m.zoom === 'number' && (m.zoom as number) < zoom0));

    // Recherche : la première occurrence est surlignée en orange
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.FindText': 'magna' } });
    await until('occurrence surlignée', () => document.querySelector('#pdfDoc span.highlight') !== null);
    const span = document.querySelector('#pdfDoc span.highlight') as HTMLSpanElement;
    expect(span.style.background).toBe('rgb(255, 146, 0)');
    expect(span.textContent).toBe('Fusce magna sed');
  });

  // Relevé (L7) : le zoom posé dès le chargement ne s'applique pas, modifié ensuite il l'est et chaque changement joue
  // OnStateChange ; FindText surligne la première occurrence en orange
  it('PDFViewer : zoom appliqué seulement après le chargement, recherche surlignée', async () => {
    const { root, socket } = await mount({ ...START, props: { ...START.props, 'pdfDoc.Zoom': 'FitBoth' } } as Batch);
    const sent = () => socket.sent.filter((m) => m.pdf === 'pdfDoc');
    socket.emit({ ack: 0, busy: false, props: { 'pdfDoc.Document': 'http://hote/doc.pdf' } });
    await until('pages envoyées', () => sent().length === 2);
    // Largeur utile 640 − 2 × 18 − 2 × 2 = 600 : à la largeur, le zoom vaut 600 / 600 = 100 %, pas la hauteur
    expect(sent()[0]!.zoom).toBe(100);
    socket.emit({ ack: null, busy: false, props: { 'pdfDoc.Zoom': 300 } });
    await until('zoom appliqué', () => sent().some((m) => m.zoom === 300 && m.state === true));
    socket.emit({ ack: null, busy: false, props: { 'pdfDoc.FindText': 'magna' } });
    await until('occurrence surlignée', () => root.querySelector('#pdfDoc .highlight.selected') !== null);
    const span = root.querySelector('#pdfDoc .highlight.selected') as HTMLElement;
    expect(span.style.background).toBe('rgb(255, 146, 0)');
    expect(span.textContent).toContain('magna');
  }, 20000);

  // Stylet : un trait envoie le dessin (PNG à la taille du contrôle) ; Effacer tout aussi
  it('PenInput : trait puis effacement, dessin envoyé', async () => {
    // jsdom n'a ni contexte 2D, ni export, ni capture du pointeur : simulés pour ce test
    const proto = HTMLCanvasElement.prototype as unknown as Record<string, unknown>;
    const saved = { getContext: proto.getContext, toDataURL: proto.toDataURL };
    const ctx = new Proxy({}, { get: (_, k) => (k === 'then' ? undefined : () => {}), set: () => true });
    Object.assign(proto, { getContext: () => ctx, toDataURL: () => 'data:image/png;base64,iVBORw0KGgo=', setPointerCapture: () => {} });
    onTestFinished(() => { Object.assign(proto, saved); delete proto.setPointerCapture; });
    const { socket } = await mount(START);
    const canvas = () => document.querySelector('#penSignature canvas') as HTMLCanvasElement;
    await until('stylet rendu', () => canvas() !== null);
    const sent = () => socket.sent.filter((m) => m.files === 'penSignature');
    const r = canvas().getBoundingClientRect();
    const at = (type: string, x: number) =>
      canvas().dispatchEvent(new PointerEvent(type, { bubbles: true, button: 0, pointerId: 1, clientX: r.left + x, clientY: r.top + 40 }));
    at('pointerdown', 20);
    at('pointermove', 80);
    at('pointerup', 80);
    await until('trait envoyé', () => sent().length === 1);
    expect((sent()[0]!.items as { value: string }[])[0]!.value).toMatch(/^data:image\/png;base64,/);
    (document.querySelector('#penSignature button[aria-label="Effacer tout"]') as HTMLButtonElement).click();
    await until('effacement envoyé', () => sent().length === 2);
    // Relevé : un simple clic sans tracé joue aussi OnSelect, au relâchement
    const selects = () => socket.sent.filter((m) => m.select === 'penSignature');
    expect(selects()).toHaveLength(1); // le trait joue déjà OnSelect
    at('pointerdown', 30);
    at('pointerup', 30);
    await until('select au relâchement', () => selects().length === 2);
  });

  // Éditeur de texte enrichi : la frappe envoie HtmlText (balises de CKEditor, texte dans un paragraphe, styles
  // normalisés), la sortie OnChange
  it('RichTextEditor : saisie envoyée en HTML, OnChange à la sortie', async () => {
    const { socket } = await mount(START);
    const body = () => document.querySelector('#rteNote .rte-body') as HTMLDivElement;
    await until('éditeur rendu', () => body()?.innerHTML.includes('texte enrichi'));
    body().focus();
    body().innerHTML = '<b>test</b>';
    body().dispatchEvent(new Event('input', { bubbles: true }));
    await until('saisie envoyée', () => socket.sent.some((m) => m.input === 'rteNote.HtmlText'));
    expect(socket.sent.filter((m) => m.input === 'rteNote.HtmlText').at(-1)!.value).toBe('<p><strong>test</strong></p>');
    // Relevé : couleurs en hexadécimal minuscule, taille en px, alignement sans espace
    body().innerHTML = '<p style="text-align: center;"><span style="color: rgb(192, 57, 43); font-size: 24px;">abc</span></p>';
    body().dispatchEvent(new Event('input', { bubbles: true }));
    await until('styles envoyés', () => socket.sent.some((m) => m.input === 'rteNote.HtmlText' && String(m.value).includes('#c0392b')));
    expect(socket.sent.filter((m) => m.input === 'rteNote.HtmlText').at(-1)!.value)
      .toBe('<p style="text-align:center"><span style="color:#c0392b;font-size:24px">abc</span></p>');
    body().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('OnChange envoyé', () => socket.sent.some((m) => m.change === 'rteNote'));
  });

  // Relevé : « Format de paragraphe » à quatre entrées, barre dépliée dans l'ordre relevé
  it('RichTextEditor : formats relevés, barre dépliée dans l ordre', async () => {
    const { root } = await mount(START);
    const frame = () => document.getElementById('rteNote') as HTMLDivElement;
    await until('éditeur rendu', () => frame().querySelector('.rte-body') !== null);
    const labels = () => [...frame().querySelectorAll('[role="toolbar"] button, [role="toolbar"] select, [role="toolbar"] input')]
      .map((el) => el.getAttribute('aria-label'));
    expect([...frame().querySelectorAll('[aria-label="Format de paragraphe"] option')].map((o) => o.textContent))
      .toEqual(['Format', 'Normal', 'Titre 1', 'Titre 2', 'Titre 3']);
    expect(labels()).not.toContain('Barré');
    (frame().querySelector('[aria-label="Dérouler la barre d\'outils"]') as HTMLButtonElement).click();
    await until('barre dépliée', () => labels().includes('Barré'));
    expect(labels()).toEqual([
      'Format de paragraphe', 'Gras (Ctrl+B)', 'Italique (Ctrl+I)', 'Souligné (Ctrl+U)',
      'Barré', 'Exposant', 'Indice', 'Couleur du texte', "Couleur d'arrière-plan", 'Taille de police',
      'Lien (Ctrl+K)', 'Supprimer le lien', 'Supprimer la mise en forme',
      'Aligner à gauche', 'Centrer', 'Aligner à droite', 'Justifier', 'Augmenter le retrait', 'Diminuer le retrait',
      'Insérer/Supprimer une liste à puces', 'Insérer/Supprimer une liste numérotée', "Enrouler la barre d'outils",
    ]);
    expect(root.querySelector('#rteNote')).not.toBeNull();
  });

  // Relevé : le cadre passe de 2 à 4 px tant que le focus est dans l'éditeur, et la barre ne prend pas le Tab
  it('RichTextEditor : cadre au focus, barre hors du parcours de Tab', async () => {
    const { root } = await mount(START);
    const frame = () => document.getElementById('rteNote') as HTMLDivElement;
    const body = () => frame().querySelector('.rte-body') as HTMLDivElement;
    await until('éditeur rendu', () => body() !== null);
    const toolbar = frame().querySelector('[role="toolbar"]')!;
    expect([...toolbar.querySelectorAll('button, select, input')].every((el) => el.getAttribute('tabindex') === '-1')).toBe(true);
    expect(body().getAttribute('tabindex')).toBe('0');
    expect(frame().getAttribute('style')).toContain('border: 2px solid');
    body().focus();
    await until('cadre épais', () => frame().getAttribute('style')!.includes('border: 4px solid'));
    body().blur();
    await until('cadre fin', () => frame().getAttribute('style')!.includes('border: 2px solid'));
    expect(root.querySelector('#rteNote')).not.toBeNull();
  });

  // Graphiques : le bouton d'accessibilité qui prend le focus vient en haut à gauche du graphique, et sa barre prend un
  // cadre noir (relevé L10.1) ; le clic envoie la barre
  it('BarChart : bouton focalisé visible, cadre sur la barre, clic envoyé', async () => {
    const { socket } = await mount(START);
    const buttons = () => [...document.querySelectorAll('#barGraph button')] as HTMLButtonElement[];
    const rects = () => [...document.querySelectorAll('#barGraph svg rect')].map((r) => r.getAttribute('stroke'));
    await until('histogramme rendu', () => buttons().length === 3);
    expect(buttons()[0]!.getAttribute('style')).toContain('left: -380px');
    buttons()[1]!.focus();
    await until('bouton visible', () => buttons()[1]!.getAttribute('style')!.includes('left: 0'));
    await until('cadre noir', () => rects().includes('#000000'));
    buttons()[1]!.click();
    await until('clic envoyé', () => socket.sent.some((m) => m.chart === 'barGraph'));
    expect(socket.sent.filter((m) => m.chart === 'barGraph').at(-1)).toMatchObject({ chart: 'barGraph', item: 1, series: 0 });
    buttons()[1]!.blur();
    await until('bouton hors de la vue', () => buttons()[1]!.getAttribute('style')!.includes('left: -380px'));
  });

  // Objet 3D : une épingle par ligne d'Items ; le clic envoie sa ligne (Selected, OnSelect côté moteur) et la marque
  it('ViewIn3D : clic d une épingle envoyé, anneau sur la sélectionnée', async () => {
    const { socket } = await mount(START);
    const pins = () => [...document.querySelectorAll('#v3dCube [aria-label^="Épingle"]')] as HTMLButtonElement[];
    await until('vue rendue', () => document.querySelector('#v3dCube canvas') !== null);
    socket.emit({ ack: 0, busy: false, props: {
      'v3dCube.Items': [{ Nom: 'P1', __PinsX: 0, __PinsY: 1, __PinsZ: 0 }, { Nom: 'P2', __PinsX: 1, __PinsY: 0, __PinsZ: 0 }],
    } });
    await until('épingles rendues', () => pins().length === 2);
    expect(pins()[0]!.getAttribute('style')).toContain('background: rgb(0, 120, 212)');
    pins()[1]!.click();
    await until('clic envoyé', () => socket.sent.some((m) => m.pin === 'v3dCube'));
    expect(socket.sent.filter((m) => m.pin === 'v3dCube').at(-1)).toMatchObject({ pin: 'v3dCube', item: 1 });
    await until('anneau', () => pins()[1]!.getAttribute('style')!.includes('background: rgb(255, 255, 255)'));
  });

  // Visionneuse native : le bouton ouvre le calque ; Fermer envoie les pages lues, ou l'échec ; sans URL, l'échec sans calque
  it('NativePdfViewer : calque, pages envoyées à la fermeture, échecs', async () => {
    const { socket } = await mount(START);
    const open = () => (document.querySelector('#npdfDoc button') as HTMLButtonElement).click();
    const dialog = () => document.querySelector('[role="dialog"][aria-label="Visionneuse PDF"]');
    const close = () => [...dialog()!.querySelectorAll('button')].find((b) => b.textContent === 'Fermer')!.click();
    const sent = () => socket.sent.filter((m) => m.pdf === 'npdfDoc').map(({ seq: _, ...m }) => m);
    await until('bouton rendu', () => document.querySelector('#npdfDoc button') !== null);
    open();
    await until('calque ouvert', () => dialog() !== null);
    await new Promise((r) => setTimeout(r, 50)); // document (simulé) lu
    close();
    await until('fermeture envoyée', () => sent().length === 1);
    expect(dialog()).toBeNull();
    socket.emit({ ack: 0, busy: false, props: { 'npdfDoc.PdfUrl': 'https://x.fr/echec.pdf' } });
    open();
    // Relevé : le calque d'échec n'apparaît qu'après les quatre tentatives (≈ 10 s)
    const deadline = Date.now() + 15000;
    while (dialog()?.querySelector('[data-pdf-error]') == null && Date.now() < deadline) await new Promise((r) => setTimeout(r, 250));
    close();
    await until('échec envoyé', () => sent().length === 2);
    socket.emit({ ack: 0, busy: false, props: { 'npdfDoc.PdfUrl': '' } });
    await new Promise((r) => setTimeout(r, 50)); // rendu de la nouvelle URL
    open();
    await until('sans URL', () => sent().length === 3);
    expect(dialog()).toBeNull();
    expect(sent()).toEqual([
      { pdf: 'npdfDoc', pages: 3 },
      { pdf: 'npdfDoc', pages: 0, error: 'LoadFailed' },
      { pdf: 'npdfDoc', pages: 0, error: 'NoUrl' },
    ]);
  }, 30000);

  // Stylet natif : le bouton ouvre le calque ; Annuler n'envoie rien, Valider (après un trait) envoie le dessin
  it('NativePenInput : calque, annulation, capture validée', async () => {
    const proto = HTMLCanvasElement.prototype as unknown as Record<string, unknown>;
    const saved = { getContext: proto.getContext, toDataURL: proto.toDataURL };
    const ctx = new Proxy({}, { get: (_, k) => (k === 'then' ? undefined : () => {}), set: () => true });
    Object.assign(proto, { getContext: () => ctx, toDataURL: () => 'data:image/png;base64,iVBORw0KGgo=', setPointerCapture: () => {} });
    onTestFinished(() => { Object.assign(proto, saved); delete proto.setPointerCapture; });
    const { socket } = await mount(START);
    const open = () => (document.querySelector('#npiDessin button') as HTMLButtonElement).click();
    const dialog = () => document.querySelector('[role="dialog"][aria-label="Capturer le dessin"]');
    const action = (label: string) => [...dialog()!.querySelectorAll('button')].find((b) => b.textContent === label) as HTMLButtonElement;
    const sent = () => socket.sent.filter((m) => m.files === 'npiDessin').map((m) => m.items as { value: string }[]);
    await until('bouton rendu', () => document.querySelector('#npiDessin button') !== null);
    open();
    await until('calque ouvert', () => dialog() !== null);
    action('Annuler').click();
    await until('annulation envoyée', () => sent().length === 1);
    expect(sent()[0]).toEqual([]);
    expect(dialog()).toBeNull();
    open();
    await until('calque rouvert', () => dialog() !== null);
    expect(action('Valider').disabled).toBe(true);
    const canvas = dialog()!.querySelector('canvas')!;
    const at = (type: string, x: number) => canvas.dispatchEvent(new PointerEvent(type, { bubbles: true, button: 0, pointerId: 1, clientX: x, clientY: 40 }));
    at('pointerdown', 20);
    at('pointermove', 80);
    at('pointerup', 80);
    await until('Valider actif', () => !action('Valider').disabled);
    expect(socket.sent.some((m) => m.files === 'native-pen-capture')).toBe(false);
    action('Valider').click();
    await until('capture envoyée', () => sent().length === 2);
    expect(sent()[1]![0]!.value).toMatch(/^data:image\/png;base64,/);
  });

  it('Geolocation : suivi démarré, position envoyée, suivi arrêté', async () => {
    let success: PositionCallback | undefined;
    Object.defineProperty(navigator, 'geolocation', {
      configurable: true,
      value: { watchPosition: (ok: PositionCallback) => { success = ok; return 7; }, clearWatch: () => {} },
    });
    onTestFinished(() => { delete (navigator as unknown as { geolocation?: unknown }).geolocation; });
    const { socket } = await mount(START);
    const button = () => document.querySelector('#geoSuivi button') as HTMLButtonElement;
    await until('bouton rendu', () => button() !== null);
    const sent = () => socket.sent.filter((m) => m.locate === 'geoSuivi').map((m) => m.values as Record<string, unknown>);
    button().click();
    await until('suivi démarré', () => sent().some((v) => v.trackingStatus === 'tracking'));
    expect(button().getAttribute('aria-pressed')).toBe('true');
    success!({ coords: { latitude: 48.1, longitude: -1.6, accuracy: 5, altitude: null, heading: null, speed: null }, timestamp: 1000 } as unknown as GeolocationPosition);
    await until('position envoyée', () => sent().some((v) => v.latitude === 48.1));
    button().click();
    await until('suivi arrêté', () => sent().some((v) => v.trackingStatus === 'stopped'));
  });

  // GroupBy (relevé) : un clic sur l'en-tête replie le groupe (cartes retirées), un autre le rouvre
  it('ModernCardGallery : groupe replié puis rouvert', async () => {
    await mount(START);
    const cells = () => document.querySelectorAll('#cdgModerne [role="gridcell"]').length;
    const header = () => document.querySelector('#cdgModerne button[aria-expanded]') as HTMLButtonElement;
    await until('cartes rendues', () => cells() === 6);
    header().click();
    await until('Watercolor replié', () => cells() === 4 && header().getAttribute('aria-expanded') === 'false');
    header().click();
    await until('rouvert', () => cells() === 6);
  });

  // ComboBox classique (relevé) : ↓ déplace le curseur du volet, Entrée bascule sa ligne ; choix unique : texte simple
  // volet fermé, un choix remplace la sélection et ferme
  it('ComboBox classique : clavier du volet, choix unique', async () => {
    const { socket } = await mount(START);
    const combo = () => document.getElementById('cbClassique') as HTMLElement;
    await until('liste rendue', () => combo() !== null);
    const key = (target: Element, k: string) => target.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    const picks = () => socket.sent.filter((m) => m.pick === 'cbClassique').map((m) => m.ids);
    combo().dispatchEvent(new MouseEvent('click', { bubbles: true }));
    const search = () => combo().querySelector('[role="searchbox"]') as HTMLInputElement;
    await until('volet ouvert', () => search() !== null);
    expect(combo().textContent).toContain('×'); // ✕ des pastilles, volet ouvert
    expect(combo().style.height).toBe('auto'); // le champ grandit avec les pastilles
    key(search(), 'ArrowDown');
    await wait();
    key(search(), 'ArrowDown');
    await until('curseur sur q', () => combo().querySelector('[role="listbox"]')!.getAttribute('aria-activedescendant') === 'cbClassique-row-@2');
    key(search(), 'Enter');
    await until('q ajouté', () => picks().length === 1);
    expect(picks()[0]).toEqual(['@1', '@3', '@2']);

    key(combo(), 'Escape');
    await until('volet fermé', () => search() === null);
    socket.emit({ ack: socket.sent.at(-1)!.seq as number, busy: false, props: { 'cbClassique.SelectMultiple': false }, selected: { cbClassique: ['@1'] } });
    await until('texte simple', () => !combo().textContent!.includes('×') && combo().textContent!.startsWith('p'));
    combo().dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('volet rouvert', () => search() !== null);
    expect(search().placeholder).toBe('p');
    (combo().querySelectorAll('[role="option"]')[2] as HTMLElement).click();
    await until('r choisi', () => picks().length === 2);
    expect(picks()[1]).toEqual(['@3']);
    await until('volet refermé', () => search() === null);
  });

  // Dépôt de fichiers : POST /blob (fetch simulé) puis `files` ; le × renvoie la liste sans la pièce ; AddMedia de même
  it('Attachments et AddMedia : dépôt chez l hôte, puis files', async () => {
    const posted: { url: string; name: string | null }[] = [];
    const realFetch = globalThis.fetch;
    globalThis.fetch = (async (url: string, init: RequestInit) => {
      posted.push({ url, name: new Headers(init.headers).get('X-File-Name') });
      return new Response(JSON.stringify({ uri: `appres://blobmanager/${'a'.repeat(32)}/${posted.length}` }));
    }) as typeof fetch;
    try {
      const { socket } = await mount(START);
      const att = () => document.getElementById('attPieces') as HTMLElement;
      await until('pièces rendues', () => att() !== null);
      const choose = (input: HTMLInputElement, files: File[]) => {
        Object.defineProperty(input, 'files', { value: files, configurable: true });
        input.dispatchEvent(new Event('change', { bubbles: true }));
      };
      const sent = () => socket.sent.filter((m) => 'files' in m);

      choose(att().querySelector('input[type="file"]') as HTMLInputElement, [new File(['x'], 'ASSA.jpg', { type: 'image/jpeg' })]);
      await until('pièce envoyée', () => sent().length === 1);
      expect(posted[0]).toEqual({ url: 'http://test', name: 'ASSA.jpg' }); // base HTTP du socket (ws://test : pas de /ws à remplacer)
      const uri = `appres://blobmanager/${'a'.repeat(32)}/1`;
      expect(sent()[0]).toMatchObject({ files: 'attPieces', items: [{ name: 'ASSA.jpg', value: uri }] });

      // Le moteur publie la pièce : le × la retire
      socket.emit({
        ack: sent()[0]!.seq as number,
        busy: false,
        props: { 'attPieces.Attachments': [{ Name: 'ASSA.jpg', Value: uri }], 'attPieces.ItemFill': '#0f6cbdff', 'attPieces.ItemColor': '#ffffffff' },
      });
      await until('pièce rendue', () => att().querySelector('[aria-label="Supprimer ASSA.jpg"]') !== null);
      (att().querySelector('[aria-label="Supprimer ASSA.jpg"]') as HTMLButtonElement).dispatchEvent(new MouseEvent('click', { bubbles: true }));
      await until('retrait envoyé', () => sent().length === 2);
      expect(sent()[1]).toMatchObject({ files: 'attPieces', items: [] });
      // Focus rendu à « Joindre un fichier » : fond ItemFill, contour pointillé ItemColor
      const adder = () => att().querySelector('input[type="file"]')!.parentElement as HTMLElement;
      await until('focus visible', () => adder().style.background === 'rgb(15, 108, 189)');
      expect(adder().style.outline).toBe('4px dotted rgb(255, 255, 255)');

      // Pièce enregistrée (venue d'Items) retirée : gardée barrée, « Annuler la suppression » la remet à sa place
      socket.emit({ ack: null, busy: false, props: { 'attPieces.Attachments': [{ Name: 'a.pdf', Value: 'https://x/a.pdf' }, { Name: 'b.pdf', Value: 'https://x/b.pdf' }] } });
      await until('pièces enregistrées', () => att().querySelector('[aria-label="Supprimer a.pdf"]') !== null);
      expect(att().textContent).not.toContain('Non enregistré');
      (att().querySelector('[aria-label="Supprimer a.pdf"]') as HTMLButtonElement).dispatchEvent(new MouseEvent('click', { bubbles: true }));
      await until('retrait envoyé', () => sent().length === 3);
      expect(sent()[2]).toMatchObject({ items: [{ value: 'https://x/b.pdf' }] });
      socket.emit({ ack: sent()[2]!.seq as number, busy: false, props: { 'attPieces.Attachments': [{ Name: 'b.pdf', Value: 'https://x/b.pdf' }] } });
      const undo = () => att().querySelector('[aria-label="Annuler la suppression de a.pdf"]') as HTMLButtonElement | null;
      await until('retrait barré', () => undo() !== null);
      expect((att().querySelector('span[title="a.pdf"]') as HTMLElement).style.textDecoration).toBe('line-through');
      undo()!.dispatchEvent(new MouseEvent('click', { bubbles: true }));
      await until('annulation envoyée', () => sent().length === 4);
      expect(sent()[3]).toMatchObject({ items: [{ value: 'https://x/a.pdf' }, { value: 'https://x/b.pdf' }] });

      // Trop lourd (MaxAttachmentSize 10 Mo) : refusé, rien n'est déposé
      socket.emit({ ack: null, busy: false, props: { 'attPieces.MaxAttachmentSize': 10, 'attPieces.Attachments': [] } });
      await wait();
      const big = new File(['x'], 'gros.bin');
      Object.defineProperty(big, 'size', { value: 11 * 1024 * 1024 });
      choose(att().querySelector('input[type="file"]') as HTMLInputElement, [big]);
      await until('ligne d erreur', () => att().textContent!.includes('Fichier trop volumineux. 10 Mo maximum'));
      expect(posted).toHaveLength(1);

      const media = document.getElementById('amImage') as HTMLElement;
      choose(media.querySelector('input[type="file"]') as HTMLInputElement, [new File(['y'], 'logo.png', { type: 'image/png' })]);
      await until('image envoyée', () => sent().length === 5);
      expect(sent()[4]).toMatchObject({ files: 'amImage', items: [{ name: 'logo.png', value: `appres://blobmanager/${'a'.repeat(32)}/2` }] });
    } finally {
      globalThis.fetch = realFetch;
    }
  });

  // Curseur classique appuyé (relevé) : rail et poignée éclaircis de 15 % vers le blanc (la forme ne bouge pas), bordure du
  // cadre assombrie de 30 % — le relevé : rgb(15,108,189) → rgb(51,130,198), rgb(128,130,133) → rgb(147,148,151)
  it('curseur appuyé : teintes éclaircies de 15 %, cadre assombri', async () => {
    await mount(START);
    const input = () => document.getElementById('sldCurseur') as HTMLInputElement;
    await until('curseur rendu', () => input() !== null);
    const drawn = () => input().parentElement!.querySelector('[aria-hidden="true"]') as HTMLElement;
    const bars = () => [...drawn().children].map((c) => (c as HTMLElement).style.background);
    expect(bars()[0]).toBe('rgb(121, 102, 24)'); // rail rempli au repos
    expect(bars()[1]).toBe('rgb(128, 130, 133)');
    input().dispatchEvent(new PointerEvent('pointerdown', { bubbles: true }));
    await until('appui pris', () => bars()[0] === 'rgb(141, 124, 58)');
    expect(bars()[1]).toBe('rgb(147, 148, 151)');
    input().dispatchEvent(new PointerEvent('pointerup', { bubbles: true }));
    await until('appui relâché', () => bars()[0] === 'rgb(121, 102, 24)');
  });

  // Pièces jointes modernes (relevé) : dépôt chez l'hôte puis `files` (liste entière, nom vide) ; la ligne porte le nom
  // du fichier déposé (« a.txt », « 1 B - Non enregistré ») ; au-delà du maximum, ligne d'erreur et aucune pièce ajoutée ;
  // le × retire la pièce
  it('ModernAttachments : ajout, maximum atteint, retrait', async () => {
    const realFetch = globalThis.fetch;
    let posted = 0;
    globalThis.fetch = (async () => new Response(JSON.stringify({ uri: `appres://blobmanager/${'a'.repeat(32)}/${++posted}` }))) as typeof fetch;
    try {
      const { socket } = await mount(START);
      const att = () => document.getElementById('attModerne') as HTMLElement;
      await until('pièces jointes rendues', () => att() !== null);
      const choose = (files: File[]) => {
        const input = att().querySelector('input[type="file"]') as HTMLInputElement;
        Object.defineProperty(input, 'files', { value: files, configurable: true });
        input.dispatchEvent(new Event('change', { bubbles: true }));
      };
      const sent = () => socket.sent.filter((m) => m.files === 'attModerne');
      const uri = `appres://blobmanager/${'a'.repeat(32)}/1`;

      choose([new File(['a'], 'a.txt')]);
      await until('fichier envoyé', () => sent().length === 1);
      expect(sent()[0]).toMatchObject({ items: [{ name: '', value: uri }] });
      socket.emit({ ack: sent()[0]!.seq as number, busy: false, props: { 'attModerne.Attachments': [{ Name: '', Value: uri }] } });
      const name = () => att().querySelector('[title="a.txt"]') as HTMLElement | null;
      await until('ligne de la pièce', () => name() !== null);
      expect(name()!.textContent).toBe('a.txt');
      expect(att().querySelector('[aria-label="a.txt, 1 B, Non enregistré"]')).not.toBeNull();
      expect(att().textContent).toContain('1 B - Non enregistré');
      expect(att().textContent).toContain('1 pièce jointe - 1 non enregistré');

      // Maximum de 1 pièce, déjà atteint : le fichier suivant est refusé, la ligne d'erreur le nomme
      socket.emit({ ack: null, busy: false, props: { 'attModerne.MaxAttachments': 1 } });
      await wait();
      choose([new File(['x'], 'x.txt')]);
      await until('ligne d erreur', () => att().textContent!.includes('Le nombre maximal de pièces jointes a été atteint.'));
      expect(sent()).toHaveLength(1); // rien de déposé
      expect(posted).toBe(1);
      expect(att().textContent).toContain('x.txt');
      expect(att().textContent).toContain('Échec du chargement pour x.txt');
      (att().querySelector('[aria-label="Ignorer l’erreur pour x.txt"]') as HTMLButtonElement).dispatchEvent(new MouseEvent('click', { bubbles: true }));
      await until('erreur ignorée', () => att().querySelector('[aria-label="Ignorer l’erreur pour x.txt"]') === null);

      // Retrait : la liste repart sans la pièce
      (att().querySelector('[aria-label="Supprimer a.txt"]') as HTMLButtonElement).dispatchEvent(new MouseEvent('click', { bubbles: true }));
      await until('retrait envoyé', () => sent().length === 2);
      expect(sent()[1]).toMatchObject({ items: [] });
    } finally {
      globalThis.fetch = realFetch;
    }
  });

  // `DisplayMode.View` d'un moderne : le geste est refusé au moteur, le contrôle reste atteignable.
  // Le cas « Edit » ci-dessus sert de témoin : si jsdom ne transmettait pas le clic, il échouerait.
  it('View moderne : clic refusé, contrôle toujours atteignable', async () => {
    const { socket } = await mount(START);
    const box = () => document.getElementById('chkModerne') as HTMLInputElement;
    await until('case rendue', () => box() !== null);

    box().click();
    await until('clic transmis en Edit', () => socket.sent.some((message) => message.input === 'chkModerne.Checked'));
    socket.sent.length = 0;

    socket.emit({ ack: 9, busy: false, props: { 'chkModerne.DisplayMode': 'View' } });
    await wait();
    expect(box().disabled).toBe(false);
    expect(box().getAttribute('aria-disabled')).toBe('true');

    box().click();
    await wait();
    expect(socket.sent.some((message) => 'input' in message || 'change' in message)).toBe(false);

    // `Disabled` : le contrôle sort de la tabulation (relevé, l'autre moitié de la règle).
    socket.emit({ ack: 10, busy: false, props: { 'chkModerne.DisplayMode': 'Disabled' } });
    await wait();
    expect(box().disabled).toBe(true);
  });

  it('preset : la sous-fenêtre change et le canvas de conception est mis à l échelle', async () => {
    const { root, socket, sizeInputs } = await mount(START);
    expect(sizeInputs()).toEqual(['640', '1136']); // la taille part des dimensions de conception
    const canvas = document.querySelector('.canvas') as HTMLElement; // l'écran est dans le `FluentProvider` de l'app, lui dans le canvas
    expect(canvas.style.transform).toBe(''); // sous-fenêtre = conception : pas d échelle

    const phone = [...root.querySelectorAll('button')].find((button) => button.getAttribute('aria-label') === 'Téléphone');
    phone?.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('preset appliqué', () => sizeInputs().join('×') === '375×667');
    // Échelle uniforme (ratio verrouillé) : un seul facteur, le plus petit des deux. La valeur exacte
    // se teste dans scale.test.ts ; ici, ce que le DOM pose vraiment (jsdom arrondit la sérialisation).
    const uniform = /^scale\(([\d.]+)\)$/.exec(canvas.style.transform);
    expect(uniform, canvas.style.transform).not.toBeNull();
    const k = Number(uniform![1]);
    expect(k).toBeCloseTo(375 / 640, 4);
    expect(canvas.style.left).toBe('0px');
    expect(Number(canvas.style.top.replace('px', ''))).toBeCloseTo((667 - 1136 * k) / 2, 3); // letterbox centré
    expect(socket.sent.filter((message) => 'resize' in message)).toHaveLength(0); // Fixe : rien n'est rapporté
  });

  // Le ratio d'affichage est un zoom visuel de la sous-fenêtre : il ne change jamais la taille
  // virtuelle de l'app, celle que le moteur voit (`resize` en Réactif, inputs et poignées).
  it('ratio d affichage : pas de 5, empreinte physique seule à changer', async () => {
    const { root, lastResize } = await mount({
      ...START,
      app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false },
    });
    await until('première taille rapportée', () => lastResize()?.width === 800);
    const zoom = () => root.querySelector('.zoom input') as HTMLInputElement;
    const plus = () => root.querySelector('button[aria-label="Augmenter le ratio"]') as HTMLButtonElement;
    const moins = () => root.querySelector('button[aria-label="Diminuer le ratio"]') as HTMLButtonElement;
    const box = () => root.querySelector('.box') as HTMLElement;
    const phys = () => root.querySelector('.phys') as HTMLElement;

    plus().click();
    await until('ratio 105', () => zoom().value === '105');
    expect(parseFloat(/scale\(([\d.]+)\)/.exec(box().style.transform)?.[1] ?? '0')).toBeCloseTo(1.05, 2);
    expect(phys().style.width).toBe('840px'); // 800 × 1,05 : l'empreinte à l'écran suit le ratio
    expect(lastResize()).toEqual({ width: 800, height: 600 }); // la taille virtuelle ne bouge pas

    moins().click();
    await until('ratio 100', () => zoom().value === '100');
    moins().click(); // geste suivant : `stepZoom` relit la valeur du moment
    await until('ratio 95', () => zoom().value === '95');
    expect(phys().style.width).toBe('760px');
    expect(lastResize()).toEqual({ width: 800, height: 600 });

    // Saisie directe : le brouillon s'affiche tel quel (un « 5 » en cours de frappe n'est pas clumpé
    // sous les yeux), la sortie du champ reprend la valeur normalisée (bornée à 10).
    typeInto(zoom(), '5');
    await wait();
    expect(zoom().value).toBe('5');
    zoom().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
    await until('ratio normalisé', () => zoom().value === '10');
    expect(lastResize()).toEqual({ width: 800, height: 600 });
  });

  // La scène disponible borne la taille virtuelle : ni débordement ni défilement de page, à la poignée
  // comme aux champs et aux presets ; les ± eux-mêmes ne touchent qu au ratio.
  it('la scène plafonne la taille virtuelle de la sous-fenêtre', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const { root, sizeInputs } = await mount(START); // Fixe : 640 × 1136 de conception
      await until('taille de conception posée', () => sizeInputs().join('×') === '640×1136');

      await until('les deux observateurs installés', () => FakeResizeObserver.instances.length >= 2);
      FakeResizeObserver.instances[1]?.resize(300, 300); // l'observateur de la scène
      await until('sous-fenêtre plafonnée', () => sizeInputs().join('×') === '300×300');
      const box = root.querySelector('.box') as HTMLElement;
      expect(box.style.maxWidth).toBe('300px');
      expect(box.style.maxHeight).toBe('300px');
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });

  // Écran plus grand que la sous-fenêtre (sous `MinScreenWidth`) : le canvas défile, et le moteur reçoit la taille
  // visible, barres déduites (relevé player : 1385 = 1400 − 15).
  it('barres de défilement déduites de la taille rapportée', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const { root, socket, lastResize } = await mount(START);
      socket.emit({ ack: 5, busy: false, app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false } });
      await until('taille rapportée', () => lastResize()?.width === 800);
      const canvas = root.querySelector('.canvas') as HTMLElement;
      for (const [key, value] of Object.entries({ offsetWidth: 800, clientWidth: 785, offsetHeight: 600, clientHeight: 585 }))
        Object.defineProperty(canvas, key, { configurable: true, value });
      FakeResizeObserver.instances.findLast((observer) => observer.target === canvas)?.resize(785, 585);
      await until('barres déduites', () => lastResize()?.width === 785 && lastResize()?.height === 585);
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });

  // Le zoom ne change jamais la taille virtuelle : au plafond de la scène, il se bloque (+ grisé, saisie ramenée au max)
  it('zoom borné par la scène : la taille de l app ne bouge pas', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const { root, socket, sizeInputs, lastResize } = await mount({
        ...START,
        app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false },
      });
      await until('première taille rapportée', () => lastResize()?.width === 800);
      await until('les deux observateurs installés', () => FakeResizeObserver.instances.length >= 2);
      FakeResizeObserver.instances[1]?.resize(500, 500); // l'observateur de la scène
      await until('sous-fenêtre plafonnée', () => sizeInputs().join('×') === '500×500');
      const sends = socket.sent.filter((message) => 'resize' in message).length;

      const zoom = () => root.querySelector('.zoom input') as HTMLInputElement;
      const plus = () => root.querySelector(`.zoom button[aria-label="Augmenter le ratio"]`) as HTMLButtonElement;
      typeInto(zoom(), '200');
      zoom().dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
      await until('ratio ramené au max', () => zoom().value === '100');
      expect(plus().disabled).toBe(true);
      await wait();
      expect(sizeInputs().join('×')).toBe('500×500');
      expect(socket.sent.filter((message) => 'resize' in message).length).toBe(sends);
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });

  it('poignée : la taille observée revient dans l état et part au moteur en Réactif', async () => {
    const real = (globalThis as Record<string, unknown>).ResizeObserver;
    (globalThis as Record<string, unknown>).ResizeObserver = FakeResizeObserver;
    FakeResizeObserver.instances = [];
    try {
      const { sizeInputs, lastResize } = await mount({
        ...START,
        app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false },
      });
      await until('première taille rapportée', () => lastResize()?.width === 800);
      expect(FakeResizeObserver.instances.length).toBeGreaterThan(0); // le cadre est bien observé

      FakeResizeObserver.instances[0]?.resize(500, 900);
      await until('taille observée reprise', () => sizeInputs().join('×') === '500×900');
      await until('nouvelle taille rapportée', () => lastResize()?.width === 500 && lastResize()?.height === 900);

      // Plusieurs tailles dans le même tour : React les regroupe, la dernière part — au plus un envoi par image, sans
      // attendre la fin du geste (le player suit `App.Width` en continu, relevé)
      FakeResizeObserver.instances[0]?.resize(520, 900);
      FakeResizeObserver.instances[0]?.resize(540, 900);
      await until('dernière taille rapportée', () => lastResize()?.width === 540);
    } finally {
      (globalThis as Record<string, unknown>).ResizeObserver = real;
    }
  });
  it('SetFocus : le lot porte la cible, le front la pose (G1, G6)', async () => {
    const { socket } = await mount(START);
    await until('écran rendu', () => document.getElementById('txtNom') !== null);
    const target = () => (document.activeElement === document.body ? 'body' : document.activeElement?.id);

    // Le lot de démarrage joue déjà `SetFocus(txtNom)` (la fixture) ; un lot sans `focus` n'en pose plus
    await until('focus du démarrage posé', () => target() === 'txtNom');
    socket.emit({ ack: 1, busy: false, focus: 'btnAjouter' });
    await until('focus posé', () => target() === 'btnAjouter');

    // La même cible dans un lot suivant : le focus y retourne (un SetFocus qui suit un autre jeu)
    document.getElementById('lblTitre')?.focus();
    socket.emit({ ack: 2, busy: false, focus: 'btnAjouter' });
    await until('focus reposé', () => target() === 'btnAjouter');

    // Hors de l écran rendu : sans effet, pas d erreur (G4)
    socket.emit({ ack: 3, busy: false, focus: 'inconnu' });
    await wait();
    expect(target()).toBe('btnAjouter');
  });

  it('ListBox au clavier : option active (aria-activedescendant), Espace la choisit ou la retire', async () => {
    const { root, socket } = await mount(START);
    await until('écran rendu', () => root.querySelector('#lbxListe') !== null);
    const list = root.querySelector('#lbxListe') as HTMLElement;
    const key = (k: string) => list.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }));
    key('Home');
    await until('option active', () => list.getAttribute('aria-activedescendant') === 'lbxListe-option-0');
    key(' ');
    await until('choix envoyé', () => socket.sent.some((m) => 'pick' in m));
    // Choix multiple : la première ligne s'ajoute à la sélection (@2, @3)
    expect(socket.sent.find((m) => 'pick' in m)).toMatchObject({ pick: 'lbxListe', ids: ['@2', '@3', '@1'] });
  });

  it('DropDown au clavier : focus sur l option choisie, ↓ puis Entrée choisit la suivante (relevé DOM)', async () => {
    const { root, socket } = await mount(START);
    await until('écran rendu', () => root.querySelector('#ddClassique') !== null);
    (root.querySelector('#ddClassique') as HTMLElement).dispatchEvent(new MouseEvent('click', { bubbles: true }));
    await until('focus sur l option choisie', () => document.activeElement?.id === 'ddClassique-option-1');
    const panel = root.querySelector('#ddClassique [role="listbox"]') as HTMLElement;
    expect(panel.getAttribute('aria-activedescendant')).toBe('ddClassique-option-1');
    document.activeElement!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    await until('option suivante', () => document.activeElement?.id === 'ddClassique-option-2');
    document.activeElement!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    await until('choix envoyé', () => socket.sent.some((m) => 'pick' in m));
    expect(socket.sent.find((m) => 'pick' in m)).toMatchObject({ pick: 'ddClassique', ids: ['@3'] });
    await until('volet fermé, focus rendu au champ', () => document.activeElement?.id === 'ddClassique');
  });

  it('ciblés par SetFocus : les classiques atteignables portent tabindex 0', async () => {
    const { root } = await mount(START);
    await until('écran rendu', () => root.querySelector('#Accueil') !== null);
    expect((root.querySelector('#txtNom') as HTMLElement).tabIndex).toBe(0);
    expect((root.querySelector('#lblTitre') as HTMLElement).tabIndex).toBe(-1); // le moteur publie -1 : hors tabulation (A2)
    // les modernes n ont pas de TabIndex : rien n est posé, Fluent règle le focus (C1, C2)
    expect(root.querySelector('#btnModerne')?.hasAttribute('tabindex')).toBe(false);
  });
});

// Barre du lecteur vidéo (relevé L4) : volume en curseur, plein écran dans la sous-fenêtre, sous-titres au bouton, calque
// effacé après 3 s de lecture sans mouvement de souris et revenu au premier mouvement
describe('barre du lecteur vidéo', () => {
  async function video(props: Record<string, unknown> = {}) {
    await mount({ ...START, props: { ...START.props, ...props } } as Batch);
    await until('lecteur rendu', () => document.querySelector('#vidLecteur video') !== null);
    await wait(); // effets passifs : les écouteurs du lecteur
    const el = document.querySelector('#vidLecteur video') as HTMLVideoElement;
    const state = { currentTime: 0, duration: 13, paused: true, ended: false };
    for (const key of Object.keys(state) as (keyof typeof state)[]) Object.defineProperty(el, key, { get: () => state[key] });
    el.play = () => Promise.resolve();
    el.pause = () => {};
    const fire = (type: string) => el.dispatchEvent(new Event(type));
    const volume = () => document.querySelector('#vidLecteur [aria-label="Niveau du volume"]') as HTMLInputElement;
    const button = (label: string) => [...document.querySelectorAll('#vidLecteur button')].find((b) => b.getAttribute('aria-label') === label) as HTMLButtonElement | undefined;
    return { el, state, fire, volume, button };
  }

  it('volume : le bouton ouvre un curseur de 36 à 111, 50 au départ, muet à 0', async () => {
    const { el, volume, button } = await video();
    expect(volume().value).toBe('50');
    expect(el.volume).toBeCloseTo(0.5);
    expect(volume().style.visibility).toBe('hidden');
    const volumeButton = button('Activer/désactiver le contrôle du volume')!;
    expect(volumeButton.getAttribute('aria-expanded')).toBe('false');
    volumeButton.click();
    await until('curseur ouvert', () => volume().style.visibility === 'visible');
    expect(volumeButton.getAttribute('aria-expanded')).toBe('true');
    expect((volume().parentElement as HTMLElement).style.width).toBe('111px');
    const input = volume();
    Object.defineProperty(input, 'value', { value: '0', configurable: true, writable: true });
    input.dispatchEvent(new Event('change', { bubbles: true }));
    await wait();
    expect(el.muted).toBe(true);
  });

  it('plein écran : la sous-fenêtre est couverte, Échap en sort', async () => {
    const { button } = await video();
    const root = () => document.getElementById('vidLecteur') as HTMLElement;
    expect(root().style.position).toBe('relative');
    button('Plein écran')!.click();
    await until('plein écran', () => root().style.position === 'fixed');
    expect(button('Quitter le plein écran')).not.toBeUndefined();
    globalThis.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await until('sorti du plein écran', () => root().style.position === 'relative');
  });

  it('sous-titres : bouton pressé une fois activé', async () => {
    const { button } = await video({ 'vidLecteur.ClosedCaptionsUrl': 'https://example.com/sous-titres.vtt' });
    const captions = () => button('Légendes du bouton bascule')!;
    expect(captions().getAttribute('aria-pressed')).toBe('false');
    captions().click();
    await until('sous-titres activés', () => captions().getAttribute('aria-pressed') === 'true');
  });

  it('la barre s efface 3 s après le départ et revient au mouvement', async () => {
    const { state, fire } = await video();
    const controls = () => document.querySelector('.appmagic-video-playback-controls-container') as HTMLElement;
    expect(controls().style.opacity).toBe('1');
    state.paused = false;
    fire('play');
    await new Promise((resolve) => setTimeout(resolve, 3300)); // la barre s'efface 3 s après le départ
    expect(controls().style.opacity).toBe('0');
    (document.getElementById('vidLecteur') as HTMLElement).dispatchEvent(new MouseEvent('mousemove', { bubbles: true }));
    await until('barre revenue', () => controls().style.opacity === '1');
  });
});

// Lecteur Audio : l'état natif rapporté au moteur (Time, Duration, Paused) et les événements Power Apps (relevé du player)
describe('lecteur audio', () => {
  it('rapporte métadonnées, lecture, pause et fin ; à la fin, pas de Pause et Paused reste faux', async () => {
    const { socket } = await mount(START);
    await until('lecteur rendu', () => document.querySelector('#audLecteur audio') !== null);
    await wait(); // effets passifs : les écouteurs du lecteur
    const audio = document.querySelector('#audLecteur audio') as HTMLAudioElement;
    const state = { currentTime: 0, duration: 12, paused: true, ended: false };
    for (const key of Object.keys(state) as (keyof typeof state)[]) Object.defineProperty(audio, key, { get: () => state[key] });
    const fire = (type: string, change: Partial<typeof state>) => {
      Object.assign(state, change);
      audio.dispatchEvent(new Event(type));
    };
    const playback = () => socket.sent.filter((m) => 'playback' in m).map(({ seq: _, ...m }) => m);

    fire('loadedmetadata', {});
    fire('play', { paused: false });
    fire('pause', { currentTime: 3, paused: true });
    fire('play', { paused: false });
    fire('pause', { currentTime: 12, paused: true, ended: true });
    fire('ended', {});
    await until('cinq messages', () => playback().length === 5);
    expect(playback()).toEqual([
      { playback: 'audLecteur', time: 0, duration: 12, paused: true },
      { playback: 'audLecteur', time: 0, duration: 12, paused: false, event: 'Start' },
      { playback: 'audLecteur', time: 3, duration: 12, paused: true, event: 'Pause' },
      { playback: 'audLecteur', time: 3, duration: 12, paused: false, event: 'Start' },
      { playback: 'audLecteur', time: 12, duration: 12, paused: false, event: 'End' },
    ]);
  });
});

// Pilotage du lecteur Audio par JS (relevé du player) : StartTime, AutoStart (et son blocage), Loop, Start
describe('pilotage du lecteur audio', () => {
  async function player(props: Record<string, unknown>, play: () => Promise<void> = async () => {}) {
    const { root, socket } = await mount({ ...START, props: { ...START.props, ...props } } as Batch);
    await until('lecteur rendu', () => document.querySelector('#audLecteur audio') !== null);
    await wait(); // effets passifs : les écouteurs du lecteur
    const audio = document.querySelector('#audLecteur audio') as HTMLAudioElement;
    const state = { currentTime: 0, duration: 12, paused: true, ended: false };
    for (const key of Object.keys(state) as (keyof typeof state)[])
      Object.defineProperty(audio, key, { get: () => state[key], set: (v) => { (state as Record<string, unknown>)[key] = v; } });
    const calls: string[] = [];
    audio.play = () => { calls.push('play'); return play(); };
    audio.pause = () => { calls.push('pause'); };
    const fire = (type: string) => audio.dispatchEvent(new Event(type));
    const playback = () => socket.sent.filter((m) => 'playback' in m).map(({ seq: _, ...m }) => m);
    return { root, socket, state, calls, fire, playback };
  }

  it('StartTime : la tête à 2 s dès les métadonnées ; AutoStart : la lecture lancée ensuite', async () => {
    const { state, calls, fire } = await player({ 'audLecteur.StartTime': 2, 'audLecteur.AutoStart': true });
    fire('loadedmetadata');
    expect(state.currentTime).toBe(2);
    expect(calls).toEqual(['play']);
  });

  it('AutoStart bloqué : aucun événement, Paused faux, le bouton dit Interrompre', async () => {
    const { calls, fire, playback } = await player({ 'audLecteur.AutoStart': true }, () => Promise.reject(new Error('NotAllowedError')));
    fire('loadedmetadata');
    await until('blocage rapporté', () => playback().length === 2);
    expect(playback()[1]).toEqual({ playback: 'audLecteur', time: 0, duration: 12, paused: false });
    await until('bouton Interrompre', () => document.querySelector('#audLecteur button')?.getAttribute('aria-label') === 'Interrompre');
    (document.querySelector('#audLecteur button') as HTMLButtonElement).click();
    expect(calls).toEqual(['play', 'play']);
  });

  // Start vrai au chargement (relevé) : la lecture est tentée puis bloquée, l'état de lecture s'affiche sans OnStart
  it('Start vrai au chargement : lecture tentée, état de lecture affiché', async () => {
    const { calls, fire, playback } = await player({ 'audLecteur.Start': true }, () => Promise.reject(new Error('NotAllowedError')));
    fire('loadedmetadata');
    await until('blocage rapporté', () => playback().length === 2);
    expect(calls).toEqual(['play']);
    expect(playback().every((m) => !('event' in m))).toBe(true);
    await until('bouton Interrompre', () => document.querySelector('#audLecteur button')?.getAttribute('aria-label') === 'Interrompre');
  });

  it('Loop : à la fin, retour à 0 et relance', async () => {
    const { state, calls, fire } = await player({ 'audLecteur.Loop': true });
    Object.assign(state, { currentTime: 12, ended: true });
    fire('ended');
    expect(state.currentTime).toBe(0);
    expect(calls).toEqual(['play']);
  });

  it('Start : passage à vrai lance, passage à faux met en pause ; sa valeur au chargement ne fait rien', async () => {
    const { socket, calls } = await player({ 'audLecteur.Start': false });
    socket.emit({ ack: 0, busy: false, props: { 'audLecteur.Start': true } });
    await until('lecture', () => calls.length === 1);
    socket.emit({ ack: 0, busy: false, props: { 'audLecteur.Start': false } });
    await until('pause', () => calls.length === 2);
    expect(calls).toEqual(['play', 'pause']);
  });
});

// Bandeau d'un bouton de réalité mixte (relevé L11) : barre de message de l'hôte, texte en `role=alert` dans un seul span,
// sans lien (même le « Cliquez ici »), bouton « Fermer »
describe('bandeau de réalité mixte', () => {
  it('message en role=alert, sans lien, fermé par Fermer', async () => {
    const { socket } = await mount(START);
    await until('bouton MR rendu', () => document.getElementById('mrAffiche') !== null);
    socket.emit({
      ack: 0, busy: false,
      effects: [{
        kind: 'notify', type: 'Warning', once: true,
        value: 'Pour afficher cet objet dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations.',
      }],
    });
    const banner = () => document.querySelector('.notices .notice') as HTMLDivElement | null;
    await until('bandeau affiché', () => banner() !== null);
    expect(banner()!.getAttribute('role')).toBe('region');
    const text = banner()!.querySelector('.notice-text')!;
    expect(text.getAttribute('role')).toBe('alert');
    expect(text.getAttribute('aria-live')).toBe('assertive');
    expect(text.textContent).toContain('Cliquez ici');
    expect(banner()!.querySelector('a')).toBeNull();
    expect(banner()!.innerHTML).not.toContain('role="link"');
    [...banner()!.querySelectorAll('button')].find((b) => b.getAttribute('aria-label') === 'Fermer')!.click();
    await until('bandeau fermé', () => banner() === null);
  });
});
