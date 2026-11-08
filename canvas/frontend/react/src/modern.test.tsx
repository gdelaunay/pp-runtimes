import { renderToStaticMarkup } from 'react-dom/server';
import { beforeEach, describe, expect, it } from 'vitest';
import { FluentProvider } from '@fluentui/react-components';
import { Client } from './client';
import { CurrentScreen } from './render';
import { RuntimeProvider } from './runtime';
import { Store } from './store';
import type { Batch, ScreenElement } from './protocol';

// POC étape 4.5 : la traduction des contrôles modernes en Fluent v9 se projette sans navigateur.
// On publie un écran sintétique portant les contrôles `Modern*` (les vrais sont dans la fixture
// `Tabulaire`, écran SQL_ECRITURES : `ModernButton` + `ModernText`) et on rend le même arbre que
// l'application. `FluentProvider` porte le thème (le fournisseur du chrome, `defaultTheme` ici).
const ELEMENTS: ScreenElement[] = [
  { name: 'Ecran', control: 'Screen', parent: null, component: null },
  { name: 'btnMod', control: 'ModernButton', parent: 'Ecran', component: null },
  { name: 'lblMod', control: 'ModernText', parent: 'Ecran', component: null },
  { name: 'txtMod', control: 'ModernTextInput', parent: 'Ecran', component: null },
  { name: 'chkMod', control: 'ModernCheckbox', parent: 'Ecran', component: null },
];

const PROPS: Record<string, unknown> = {
  'Ecran.Fill': null,
  'btnMod.X': 20, 'btnMod.Y': 20, 'btnMod.Width': 120, 'btnMod.Height': 40,
  'btnMod.Text': 'Envoyer',
  'btnMod.Appearance': 'Primary',
  'btnMod.DisplayMode': 'Edit',
  'btnMod.Visible': true,
  'lblMod.X': 160, 'lblMod.Y': 20, 'lblMod.Width': 300, 'lblMod.Height': 40,
  'lblMod.Text': 'Bonjour',
  'lblMod.Visible': true,
  'txtMod.X': 20, 'txtMod.Y': 80, 'txtMod.Width': 300, 'txtMod.Height': 32,
  'txtMod.Default': 'saisie',
  'txtMod.Placeholder': 'saisir…',
  'txtMod.DisplayMode': 'Edit',
  'txtMod.Visible': true,
  'chkMod.X': 20, 'chkMod.Y': 130, 'chkMod.Width': 200, 'chkMod.Height': 32,
  'chkMod.Label': 'Accepter',
  'chkMod.Default': true,
  'chkMod.DisplayMode': 'Edit',
  'chkMod.Visible': true,
};

const START: Batch = {
  ack: 0,
  busy: false,
  app: { mode: 'Fixed', width: 640, height: 1136, maintainAspectRatio: true, showStatusBar: false },
  screen: { name: 'Ecran', elements: ELEMENTS, components: {} },
  props: PROPS as Batch['props'],
};

const store = new Store();
const runtime = { store, client: new Client(store, 'ws://localhost:1') };

const html = () =>
  renderToStaticMarkup(
    <RuntimeProvider runtime={runtime}>
      <FluentProvider>
        <CurrentScreen />
      </FluentProvider>
    </RuntimeProvider>,
  );

beforeEach(() => store.apply(START));

describe('traduction moderne → Fluent v9 (POC 4.5)', () => {
  it('ModernButton se rend en bouton Fluent avec son texte', () => {
    const out = html();
    expect(out).toContain('id="btnMod"');
    expect(out).toContain('Envoyer');
    expect(out).toMatch(/<button[^>]*>/);
    expect(out).not.toContain('disabled'); // Edit : inerte non posé
  });

  it('ModernButton Disabled : inerte et curseur not-allowed (relevé des modernes)', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnMod.DisplayMode': 'Disabled' } });
    const out = html();
    expect(out).toContain('disabled');
    expect(out).toContain('not-allowed');
  });

  it('ModernText projette sa valeur', () => {
    expect(html()).toContain('Bonjour');
  });

  it('ModernTextInput porte la valeur publiée et son repli', () => {
    const out = html();
    expect(out).toContain('value="saisie"');
    expect(out).toContain('saisir…');
  });

  it('ModernCheckbox porte son libellé et son état', () => {
    const out = html();
    expect(out).toContain('Accepter');
    expect(out).toContain('checkbox'); // rôle Fluent
  });
});
