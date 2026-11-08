import { renderToStaticMarkup } from 'react-dom/server';
import { beforeEach, describe, expect, it } from 'vitest';
import { App } from './App';
import { Client } from './client';
import { RuntimeProvider } from './runtime';
import { Store } from './store';
import { ELEMENTS, START } from './testdata';

// Projection d'un lot du runtime, sans navigateur : `react-dom/server` sur le même arbre que
// l'application. Les valeurs sont celles que publie `pp-canvas dev` sur la fixture `Runtime`.
const store = new Store();
const runtime = { store, client: new Client(store, 'ws://localhost:1') }; // hors circuit : rien n'est envoyé

const html = () => renderToStaticMarkup(<RuntimeProvider runtime={runtime}><App /></RuntimeProvider>);

// Le chrome a ses propres icônes Fluent : celle de l'app se lit dans le contrôle qui la porte.
const appIcon = () => /id="icoNom"[\s\S]*?(<svg[^>]*>)/.exec(html())?.[1] ?? '';

beforeEach(() => store.apply(START));

describe('projection d un lot du runtime', () => {
  it('positionne chaque contrôle aux coordonnées publiées', () => {
    const out = html();
    expect(out).toContain('left:20px;top:90px'); // btnAjouter
    expect(out).toContain('width:600px'); // txtNom, rectFond
    expect(out).toContain('top:170px'); // lblTitre
    expect(out).toContain('id="btnAjouter"'); // le nom Power Apps est l'identifiant DOM
  });

  it('écran sans dimensions publiées : il occupe le viewport', () => {
    // Une boîte à hauteur 0 rogne tout sous un moteur de rendu vrai.
    const out = html();
    expect(out).toContain('width:100%');
    expect(out).toContain('height:100%');
  });

  it('rend les textes et les valeurs saisies', () => {
    const out = html();
    expect(out).toContain('Ajouter');
    expect(out).toContain('Tâches (2) — Ana — 1');
    expect(out).toContain('value="Nouvelle"');
    expect(out).toContain('10'); // lblValeur de l'instance cmpA
  });

  it('couleurs publiées', () => {
    const out = html();
    expect(out).toContain('background:rgb(15,108,189)'); // Fill du bouton et du rectangle
    expect(out).toContain('color:rgb(0,0,0)'); // Color du label
  });

  it('Visible faux : rien n est rendu', () => {
    expect(html()).not.toContain('invisible');
  });

  it('DisplayMode Disabled : contrôle inerte et ses couleurs', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnDetail.DisplayMode': 'Disabled' } });
    const out = html();
    expect(out).toContain('disabled');
    expect(out).toContain('cursor:pointer'); // le bouton classique garde `pointer`, relevé
    expect(out).toContain('rgb(244,244,244)'); // DisabledFill du bouton
  });

  it('DisplayMode View : inerte, couleurs normales, pas de bordure', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnDetail.DisplayMode': 'View', 'btnDetail.BorderThickness': 2 } });
    const out = html();
    expect(out).toContain('border-style:hidden');
    expect(out).not.toContain('not-allowed');
    expect(out).not.toContain('opacity');
  });

  it('champ en View : non éditable sans être disabled ; curseurs relevés', () => {
    expect(html()).toContain('cursor:text'); // txtNom en Edit
    store.apply({ ack: 0, busy: false, props: { 'txtNom.DisplayMode': 'View' } });
    const view = html();
    expect(view).toContain('readOnly=""');
    expect(view).not.toContain('disabled');
    expect(view).toContain('cursor:default');
    store.apply({ ack: 0, busy: false, props: { 'txtNom.DisplayMode': 'Disabled' } });
    expect(html()).toContain('disabled');
  });

  it('contrôle non encore rendu : une emprise, pas un trou', () => {
    expect(html()).toContain('galItems · Gallery');
  });

  it('type inconnu : signalé de la même façon', () => {
    store.apply({
      ack: 0,
      busy: false,
      screen: {
        name: 'Accueil',
        elements: [...ELEMENTS, { name: 'biz', control: null, parent: 'Accueil', component: null }],
        components: {},
      },
      props: { 'biz.X': 0, 'biz.Y': 0, 'biz.Visible': true },
    });
    expect(html()).toContain('biz · type inconnu');
  });

  it('icône classique : son équivalent Fluent, et son nom sinon', () => {
    expect(appIcon()).toContain('<svg'); // Search est cartographié
    store.apply({ ack: 0, busy: false, props: { 'icoNom.Icon': 'CameraAperture' } });
    expect(html()).toContain('CameraAperture');
  });

  it('icône : à la taille de sa boîte, pas à sa taille de dessin', () => {
    const svg = appIcon();
    expect(svg).toContain('width:40px'); // icoNom fait 40 × 40, marges à 0
    expect(svg).toContain('height:40px');
  });

  it('saisie différée : le champ est rendu avec son indication', () => {
    expect(html()).toContain('placeholder="saisie différée"');
  });

  it('écran sans Fill publié : fond blanc', () => {
    expect(html()).toContain('background:#ffffff');
  });

  it('la sous-fenêtre porte le layout publié au démarrage', () => {
    expect(html()).toContain('Fixe');
    expect(html()).toContain('640 × 1136');
    store.apply({
      ack: 0,
      busy: false,
      app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false },
    });
    expect(html()).toContain('Réactif');
    expect(html()).toContain('800 × 600');
  });

  it('label : fond et bordure', () => {
    store.apply({ ack: 0, busy: false, props: { 'lblTitre.Fill': '#ff000080', 'lblTitre.BorderThickness': 2, 'lblTitre.BorderColor': '#0000ffff' } });
    const out = html();
    expect(out).toMatch(/background:rgba\(255,0,0,0\.50/);
    expect(out).toContain('border-color:rgb(0,0,255);border-style:solid;border-width:2px');
  });

  it('valeur en erreur : affichée comme telle', () => {
    store.apply({ ack: 0, busy: false, props: { 'lblTitre.Text': { error: 'formule invalide' } } });
    expect(html()).toContain('formule invalide');
  });
});
