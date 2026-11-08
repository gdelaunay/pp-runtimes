import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { App } from './App';
import { Client } from './client';
import { parseCellKey } from './keys';
import { RuntimeProvider } from './runtime';
import { Store } from './store';
import { PROPS, START, SYNTHETIC } from './testdata';

// Bout d'essai réel : un `Client` branché sur `pp-canvas dev` de la fixture `Runtime`, puis la
// projection du lot reçu et d'un clic. Sans `PP_DEV_WS`, le serveur de dev n'est pas lancé : la
// suite est en pause.
//
//   dotnet run --project ../../engine/src -- dev ../../engine/tests/fixtures/apps/Runtime
//   PP_DEV_WS=ws://localhost:5180/ws npm run test:live        (bash)
//   $env:PP_DEV_WS='ws://localhost:5180/ws'; npm run test:live (PowerShell)
const url = process.env.PP_DEV_WS;

async function waitFor(label: string, done: () => boolean): Promise<void> {
  for (let i = 0; i < 100; i++) {
    if (done()) return;
    await new Promise((resolve) => setTimeout(resolve, 100));
  }
  throw new Error(`timeout : ${label}`);
}

const project = (store: Store, client: Client) =>
  renderToStaticMarkup(
    <RuntimeProvider runtime={{ store, client }}>
      <App />
    </RuntimeProvider>,
  );

describe.skipIf(!url)('bout d essai avec le runtime de dev', () => {
  it('publie l écran de départ, puis un autre après un clic', async () => {
    const store = new Store();
    const client = new Client(store, url as string);
    client.start();

    await waitFor('écran publié', () => store.getStatus().screen !== null);
    let html = project(store, client);
    expect(html).toContain('Tâches (2) — Ana — 1'); // lblTitre : formules nommées + contexte d'écran
    expect(html).toContain('value="Nouvelle"'); // txtNom.Default
    expect(html).toContain('Ajouter'); // btnAjouter.Text
    expect(html).toContain('10'); // l'instance cmpA de cmpCompteur, clé « cmpA/lblValeur.Text »
    expect(html).toContain('<svg'); // icoNom.Icon = Icon.Search
    expect(html).toContain('écran Accueil');

    // Un clic part par le même chemin que `Select(btnDetail)` dans les tests, et change d'écran.
    const acked = store.getStatus().ack;
    client.select('btnDetail');
    await waitFor('navigation', () => store.getStatus().ack > acked && store.getStatus().screen?.name === 'Detail');
    html = project(store, client);
    expect(html).toContain('écran Detail');
    expect(html).toContain('Écrire'); // lblTache = tache, le contexte passé par Navigate
    expect(html).toContain('tmrAuto · Timer'); // pas encore rendu : l'emprise le signale

    client.close();
  }, 30_000);

  // Le lot figé des tests du front (`testdata.ts`) est recopié de ce que publie le runtime : il doit
  // coller, sinon les tests du front assertent une fiction. Sauf les contrôles écrits pour eux.
  it('les valeurs figées de testdata sont celles du runtime', async () => {
    const store = new Store();
    const client = new Client(store, url as string);
    client.start();
    await waitFor('écran publié', () => store.getStatus().screen !== null);

    const pinned = Object.entries(PROPS).filter(([key]) => {
      const control = parseCellKey(key)?.control;
      return !control || !SYNTHETIC.includes(control);
    });
    expect(pinned.length).toBeGreaterThan(60);
    for (const [key, value] of pinned) expect(store.get(key), key).toEqual(value);
    expect(store.getStatus().layout).toEqual(START.app);

    client.close();
  }, 30_000);
});
