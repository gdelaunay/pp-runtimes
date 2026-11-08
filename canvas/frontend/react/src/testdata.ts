import type { Batch, ScreenElement } from './protocol';

// Lot de démarrage tel que `pp-canvas dev engine/tests/fixtures/apps/Runtime` le publie (écran
// Accueil), réduit à ce que les tests regardent ; `live.test.tsx` vérifie que ces valeurs sont bien
// celles du runtime. Sert aux tests de projection et de DOM.
export const ELEMENTS: ScreenElement[] = [
  { name: 'Accueil', control: 'Screen', parent: null, component: null },
  { name: 'txtNom', control: 'Classic/TextInput', parent: 'Accueil', component: null },
  { name: 'btnAjouter', control: 'Classic/Button', parent: 'Accueil', component: null },
  { name: 'btnDetail', control: 'Classic/Button', parent: 'Accueil', component: null },
  { name: 'rectFond', control: 'Rectangle', parent: 'Accueil', component: null },
  { name: 'lblTitre', control: 'Label', parent: 'Accueil', component: null },
  { name: 'lblCache', control: 'Label', parent: 'Accueil', component: null },
  { name: 'galItems', control: 'Gallery', parent: 'Accueil', component: null },
  { name: 'cmpA', control: 'CanvasComponent', parent: 'Accueil', component: 'cmpCompteur' },
  { name: 'icoNom', control: 'Classic/Icon', parent: 'Accueil', component: null },
  { name: 'txtDiffere', control: 'Classic/TextInput', parent: 'Accueil', component: null },
];

// Deux contrôles de ce lot ne sont pas sur l'écran Accueil de la fixture (`galItems` vit sur Galeries) :
// ils servent à tester `Visible` faux et l'emprise d'un type non rendu. Le garde-fou de `live.test.tsx`
// les exclut de la comparaison.
export const SYNTHETIC = ['lblCache', 'galItems'];

export const COMPONENTS: Record<string, ScreenElement[]> = {
  cmpCompteur: [{ name: 'lblValeur', control: 'Label', parent: 'cmpCompteur', component: null }],
};

const geometry = (name: string, x: number, y: number, w: number, h: number) => ({
  [`${name}.X`]: x,
  [`${name}.Y`]: y,
  [`${name}.Width`]: w,
  [`${name}.Height`]: h,
});

export const PROPS: Record<string, unknown> = {
  'App.Width': 640,
  'App.Height': 1136,
  'Accueil.Fill': null,
  ...geometry('txtNom', 20, 20, 600, 60),
  'txtNom.Text': 'Nouvelle',
  'txtNom.DisplayMode': 'Edit',
  'txtNom.Visible': true,
  'txtNom.Mode': 'SingleLine',
  'txtNom.HintText': '',
  'txtNom.Fill': '#ffffffff',
  'txtNom.Color': '#000000ff',
  'txtNom.BorderColor': '#0c3b5eff',
  'txtNom.BorderThickness': 2,
  'txtNom.Font': 'Segoe UI',
  'txtNom.Size': 21,
  ...geometry('btnAjouter', 20, 90, 280, 60),
  'btnAjouter.Text': 'Ajouter',
  'btnAjouter.Fill': '#0f6cbdff',
  'btnAjouter.Color': '#ffffffff',
  'btnAjouter.Align': 'Center',
  'btnAjouter.DisplayMode': 'Edit',
  'btnAjouter.Visible': true,
  ...geometry('btnDetail', 320, 90, 280, 60),
  'btnDetail.Text': 'Bouton',
  'btnDetail.DisplayMode': 'Edit', // le cas `Disabled` est posé par le test qui le regarde
  'btnDetail.DisabledFill': '#f4f4f4ff',
  'btnDetail.Visible': true,
  ...geometry('rectFond', 20, 165, 600, 70),
  'rectFond.Fill': '#0f6cbdff',
  'rectFond.Visible': true,
  ...geometry('lblTitre', 30, 170, 580, 60),
  'lblTitre.Text': 'Tâches (2) — Ana — 1',
  'lblTitre.Color': '#000000ff',
  'lblTitre.Size': 21,
  'lblTitre.Font': 'Segoe UI',
  'lblTitre.Align': 'Left',
  'lblTitre.VerticalAlign': 'Middle',
  'lblTitre.Wrap': true,
  'lblTitre.AutoHeight': false,
  'lblTitre.Visible': true,
  'lblCache.Text': 'invisible',
  'lblCache.Visible': false,
  ...geometry('galItems', 20, 240, 600, 400),
  'galItems.Visible': true,
  ...geometry('cmpA', 20, 250, 290, 90),
  'cmpA.Visible': null, // une instance de composant publie Visible à null (non faux : rendu)
  ...geometry('cmpA/lblValeur', 0, 0, 170, 40),
  'cmpA/lblValeur.Text': '10',
  'cmpA/lblValeur.Wrap': true,
  'cmpA/lblValeur.AutoHeight': false,
  'cmpA/lblValeur.Visible': true,
  ...geometry('icoNom', 560, 470, 40, 40),
  'icoNom.Icon': 'Search',
  'icoNom.Color': '#0e4775ff',
  'icoNom.Rotation': 0,
  'icoNom.Visible': true,
  // saisie à DelayOutput vrai : le rythme d'envoi est une règle du front, pas du moteur
  ...geometry('txtDiffere', 20, 530, 600, 50),
  'txtDiffere.Text': '',
  'txtDiffere.Default': '',
  'txtDiffere.DelayOutput': true,
  'txtDiffere.HintText': 'saisie différée',
  'txtDiffere.Mode': 'SingleLine',
  'txtDiffere.DisplayMode': 'Edit',
  'txtDiffere.Visible': true,
  'txtDiffere.Fill': '#ffffffff',
  'txtDiffere.Color': '#000000ff',
  'txtDiffere.BorderColor': '#0c3b5eff',
  'txtDiffere.BorderThickness': 2,
  'txtDiffere.BorderStyle': 'Solid',
  'txtDiffere.Font': 'Segoe UI',
  'txtDiffere.Size': 21,
};

export const START: Batch = {
  ack: 0,
  busy: false,
  app: { mode: 'Fixed', width: 640, height: 1136, maintainAspectRatio: true, showStatusBar: false },
  screen: { name: 'Accueil', elements: ELEMENTS, components: COMPONENTS },
  props: PROPS as Batch['props'],
};
