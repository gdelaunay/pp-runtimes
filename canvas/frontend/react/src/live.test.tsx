import { describe, expect, it } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { App } from './App';
import { Client } from './client';
import { parseCellKey } from './keys';
import { RuntimeProvider } from './runtime';
import { Store } from './store';
import { COMPONENTS, ELEMENTS, PROPS, START, SYNTHETIC } from './testdata';

// Bout d'essai réel : un `Client` branché sur `pp-canvas-runtime dev` de la fixture `Runtime`, puis la
// projection du lot reçu et d'un clic. Sans `PP_DEV_WS`, le serveur de dev n'est pas lancé : la
// suite est en pause.
//
//   dotnet run --project ../../engine/src -- dev ../../engine/tests/bin/Debug/net10.0/fixtures/apps/Runtime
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
    expect(html).toContain('Écran Accueil');

    // Listes modernes : Items (« Table » nu) publié avec son schéma, les options se rendent ; la sélection par défaut s'affiche
    expect(html).toContain('Bleu'); // ddModerne.Default
    expect(html).toContain('id="cmbModerne"'); // Combobox fermé : ses options ne se rendent qu'ouvert
    expect(html).toContain('Oui'); // radModerne.Items
    expect(html).toContain('Onglet 1'); // tabModerne.Items

    // Choix dans une liste moderne : la ligne désignée par identité devient la sélection, affichée à son tour
    const ddRows = store.rowsOf('ddModerne')!;
    const ackPick = store.getStatus().ack;
    client.pick('ddModerne', [ddRows[2]!]);
    await waitFor('sélection ddModerne', () => store.getStatus().ack > ackPick && store.selectedOf('ddModerne')?.[0] === ddRows[2]);
    html = project(store, client);
    expect(html).toContain('Vert'); // la ligne choisie

    // Un clic part par le même chemin que `Select(btnDetail)` dans les tests, et change d'écran.
    const acked = store.getStatus().ack;
    client.select('btnDetail');
    await waitFor('navigation', () => store.getStatus().ack > acked && store.getStatus().screen?.name === 'Detail');
    html = project(store, client);
    expect(html).toContain('Écran Detail');
    expect(html).toContain('Écrire'); // lblTache = tache, le contexte passé par Navigate
    expect(html).toContain('id="tmrAuto"'); // Timer rendu (bouton), plus l'emprise d'un type non rendu

    client.close();
  }, 30_000);

  // Le lot figé des tests du front (`testdata.ts`) est recopié de ce que publie le runtime : il doit
  // coller, sinon les tests du front assertent une fiction. Sauf les contrôles écrits pour eux.
  it('le lot figé de testdata est celui du runtime', async () => {
    const store = new Store();
    const client = new Client(store, url as string);
    client.start();
    try {
      await waitFor('écran publié', () => store.getStatus().screen !== null);
      const real = (control: string | undefined) => !control || !SYNTHETIC.includes(control);

      // Arbre : chaque élément figé (type, parent, composant) tel que publié ; le lot figé n'en garde qu'une partie.
      const screen = store.getStatus().screen!;
      expect(screen.name).toBe(START.screen!.name);
      for (const element of ELEMENTS.filter((e) => real(e.name)))
        expect(screen.elements.find((e) => e.name === element.name), element.name).toEqual(element);
      for (const [component, elements] of Object.entries(COMPONENTS))
        for (const element of elements)
          expect(screen.components[component]?.find((e) => e.name === element.name), `${component}/${element.name}`).toEqual(element);

      // Valeurs et layout.
      const pinned = Object.entries(PROPS).filter(([key]) => real(parseCellKey(key)?.control));
      expect(pinned.length).toBeGreaterThan(60);
      for (const [key, value] of pinned) expect(store.get(key), key).toEqual(value);
      expect(store.getStatus().layout).toEqual(START.app);
      // Le thème de l'app a son champ : la rampe publiée est bien celle du moteur
      expect(store.getStatus().theme).toEqual(START.theme);
      // `SetFocus` de l'écran de démarrage : la cible arrive avec le lot
      expect(store.getStatus().focus?.target).toBe(START.focus);
    } finally {
      client.close();
    }
  }, 30_000);
});
