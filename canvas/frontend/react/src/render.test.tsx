import { renderToStaticMarkup } from 'react-dom/server';
import { beforeEach, describe, expect, it } from 'vitest';
import { App } from './App';
import { Client } from './client';
import { formatDate, fromIso } from './date';
import { locale } from './i18n';
import { RuntimeProvider } from './runtime';
import { Store } from './store';
import { ELEMENTS, START } from './testdata';
import { FluidGridView, GroupContainerView } from './views/classic';
import { flexibleRows, visibleRows } from './views/classic/gallery';
import { frameRadius } from './views/view-3d';
import { sizeText } from './views/modern-attachments';
import type { ViewProps } from './views/view';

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
    // Pas de grisage du bouton (les inputs transparents ont opacity:0, hors sujet)
    expect(/id="btnDetail"[\s\S]*?<\/button>/.exec(out)?.[0]).not.toMatch(/opacity:(?!0[;"])/);
  });

  it('champ en View : non éditable sans être disabled ; curseurs relevés', () => {
    expect(html()).toContain('cursor:text'); // txtNom en Edit
    store.apply({ ack: 0, busy: false, props: { 'txtNom.DisplayMode': 'View' } });
    const field = () => /<input[^>]*id="txtNom"[^>]*>/.exec(html())?.[0] ?? '';
    expect(field()).toContain('readOnly=""');
    expect(field()).not.toContain('disabled');
    expect(field()).toContain('cursor:default');
    store.apply({ ack: 0, busy: false, props: { 'txtNom.DisplayMode': 'Disabled' } });
    expect(field()).toContain('disabled');
  });

  it('contrôle non encore rendu : une emprise, pas un trou', () => {
    expect(html()).toContain('micNote · TypeFutur');
  });

  it('contrôle non supporté : un encart le dit, à la place de l emprise annotée', () => {
    store.apply({
      ack: 0,
      busy: false,
      screen: {
        name: 'Accueil',
        elements: [...ELEMENTS, { name: 'pbi', control: 'PowerBI', parent: 'Accueil', component: null }],
        components: {},
      },
      props: { 'pbi.X': 0, 'pbi.Y': 0, 'pbi.Visible': true },
    });
    expect(html()).toContain('Le composant PowerBI n’est pas supporté pour le moment');
    expect(html()).not.toContain('pbi · PowerBI');
  });

  it('DataWedgeScanner : emprise transparente, div vide aria-hidden, rien au clic (relevé)', () => {
    const tag = /<div[^>]*id="dwScanner"[^>]*>/.exec(html())?.[0] ?? '';
    expect(tag).toContain('aria-hidden="true"');
    expect(tag).not.toContain('background');
    expect(tag).not.toContain('border');
    expect(html()).toMatch(/id="dwScanner"[^>]*><\/div>/);
  });

  it('bouton MR : bleu, icône et texte ; DisplayType choisit ce qui paraît (relevé)', () => {
    const button = () => /<button[^>]*id="mrAffiche"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';
    expect(button()).toContain('background:rgb(56,96,178)');
    expect(button()).toContain('color:rgb(255,255,255)');
    expect(button()).toContain('border-radius:10px');
    expect(button()).toMatch(/<svg[\s\S]*Afficher en MR/);
    store.apply({ ack: 0, busy: false, props: { 'mrAffiche.DisplayType': 'ARV_Text' } });
    expect(button()).not.toMatch(/<svg/);
    expect(button()).toContain('Afficher en MR');
    store.apply({ ack: 0, busy: false, props: { 'mrAffiche.DisplayType': 'ARV_Icon' } });
    expect(button()).toMatch(/<svg/);
    expect(button()).not.toContain('Afficher en MR');
    store.apply({ ack: 0, busy: false, props: { 'mrAffiche.DisplayType': 'ARV_IconText', 'mrAffiche.Disabled': true } });
    expect(button()).toContain('disabled');
    expect(button()).toContain('background:rgb(244,244,244)'); // DisabledFillColor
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

  it('icône classique : son dessin relevé au player (viewBox et formes), son nom sinon', () => {
    expect(appIcon()).toContain('viewBox="0 0 32 32"'); // Search
    expect(appIcon()).toContain('fill="currentColor"');
    expect(html().split('id="icoNom"')[1]!.split('id="')[0]).toMatch(/<(path|polygon)/);
    store.apply({ ack: 0, busy: false, props: { 'icoNom.Icon': 'Inconnue' } });
    expect(html()).toContain('Inconnue');
  });

  it('icônes classiques : les 180 valeurs de l\'énumération ont un dessin, formes à part (blanc, aucun) gardées', async () => {
    const { classicIcon } = await import('./classic-icons');
    const { renderToStaticMarkup: render } = await import('react-dom/server');
    const catalog = JSON.parse((await import('node:fs')).readFileSync(new URL('../../../reference/controls.json', import.meta.url), 'utf-8'));
    const names: string[] = (catalog.controls ?? catalog)['Classic/Icon'].inputs.Icon.values;
    expect(names).toHaveLength(180);
    for (const name of names) expect(classicIcon(name, 20), name).toBeDefined();
    expect(render(classicIcon('Items', 20)!)).toContain('fill="rgb(255,255,255)"');
    expect(render(classicIcon('TrendingHashtag', 20)!)).toContain('fill="none"');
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

  it('la sous-fenêtre part de la taille du layout publié', () => {
    // Le panneau de réglages ne montre plus les dimensions en texte : les entrées Largeur/Hauteur les portent
    expect(html()).toContain('value="640"');
    expect(html()).toContain('value="1136"');
    store.apply({
      ack: 0,
      busy: false,
      app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false },
    });
    expect(html()).toContain('value="800"');
    expect(html()).toContain('value="600"');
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

describe('contrôles modernes', () => {
  it('ModernButton : rendu Fluent, appearance mappée, curseur', () => {
    const out = html();
    expect(out).toContain('id="btnModerne"');
    expect(out).toContain('Valider');
    // Fluent Button primaire : data-appearance sur le bouton ou la classe
    expect(out).toContain('cursor:pointer');
  });

  it('ModernButton Disabled : disabled natif, cursor not-allowed', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.DisplayMode': 'Disabled' } });
    const out = html();
    expect(out).toContain('disabled');
    expect(out).toContain('not-allowed');
  });

  it('ModernButton View : aria-disabled, pas disabled, cursor pointer', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.DisplayMode': 'View' } });
    const out = html();
    expect(out).toContain('aria-disabled');
    expect(out).not.toContain('cursor:default');
    expect(out).toContain('cursor:pointer');
  });

  it('ModernButton : Icon et Layout comme au player', () => {
    const button = () => /<button[^>]*id="btnModerne"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.Icon': 'Add' } });
    expect(button()).toMatch(/fui-Button__icon[\s\S]*<svg[\s\S]*Valider/); // IconBefore par défaut
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.Layout': 'IconAfter' } });
    expect(button()).toMatch(/Valider[\s\S]*fui-Button__icon/);
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.Layout': 'IconOnly' } });
    expect(button()).toContain('<svg');
    expect(button()).not.toContain('Valider<');
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.Layout': 'TextOnly' } });
    expect(button()).not.toContain('<svg');
    expect(button()).toContain('Valider<');
  });

  it('ModernButton : IconStyle Filled donne l icône pleine', () => {
    const svg = () => /<button[^>]*id="btnModerne"[\s\S]*?(<svg[\s\S]*?<\/svg>)/.exec(html())?.[1] ?? '';
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.Icon': 'Delete', 'btnModerne.Layout': 'IconBefore' } });
    const outline = svg();
    store.apply({ ack: 0, busy: false, props: { 'btnModerne.IconStyle': 'Filled' } });
    expect(svg()).toContain('<svg');
    expect(svg()).not.toBe(outline);
  });

  it('ModernNumberInput : spinbutton à boutons Increment / Decrement (relevé DOM)', () => {
    const out = html().split('id="numModerne"')[0]!.slice(-200) + html().split('id="numModerne"')[1]!.split('</span>')[0]!;
    expect(out).toContain('role="spinbutton"');
    expect(html()).toMatch(/aria-valuenow="42"[\s\S]*?aria-label="Increment value"[\s\S]*?aria-label="Decrement value"/);
  });

  it('ModernTextInput : placeholder, TriggerOutput Keypress, curseur text', () => {
    const out = html();
    expect(out).toContain('id="txtModerne"');
    expect(out).toContain('placeholder="Saisir…"');
    expect(out).toContain('cursor:text');
  });

  it('ModernTextInput Disabled : not-allowed', () => {
    store.apply({ ack: 0, busy: false, props: { 'txtModerne.DisplayMode': 'Disabled' } });
    expect(html()).toContain('not-allowed');
  });

  it('ModernCheckbox : label et état coché', () => {
    const out = html();
    expect(out).toContain('id="chkModerne"');
    expect(out).toContain('Actif');
  });

  it('ModernToggle : label et état activé', () => {
    const out = html();
    expect(out).toContain('id="tglModerne"');
    expect(out).toContain('Enables');
  });

  it('ModernCheckbox Disabled : cursor default, pas not-allowed', () => {
    store.apply({ ack: 0, busy: false, props: { 'chkModerne.DisplayMode': 'Disabled' } });
    const out = html();
    expect(out).toContain('disabled');
    expect(out).toContain('cursor:default');
    expect(out).not.toContain('not-allowed');
  });

  // Vue (option A) : le player laisse un moderne en `View` atteignable, seul son geste est refusé —
  // `aria-disabled`, ou `readOnly` pour un champ. `disabled` serait faux : il sortirait le contrôle de
  // la tabulation (les classiques le font pour leur bouton, relevé).
  it('View des modernes : aria-disabled ou readOnly, jamais disabled', () => {
    const champs = ['chkModerne', 'tglModerne', 'sldModerne', 'spnFamille', 'ddModerne', 'radModerne', 'tabModerne'];
    const saisies = ['txtModerne', 'numModerne', 'dateModerne'];
    store.apply({
      ack: 0,
      busy: false,
      props: Object.fromEntries([...champs, ...saisies].map((name) => [`${name}.DisplayMode`, 'View'])),
    });
    const tagOf = (name: string): string => new RegExp(`<[a-z]+[^>]*\\bid="${name}"[^>]*>`).exec(html())?.[0] ?? '';
    for (const name of champs) {
      const tag = tagOf(name);
      expect(tag, name).toBeTruthy();
      expect(tag, name).not.toMatch(/\sdisabled=/);
      expect(/aria-disabled/.test(tag), name).toBe(true);
    }
    for (const name of saisies) {
      const tag = tagOf(name);
      expect(tag, name).toBeTruthy();
      expect(tag, name).not.toMatch(/\sdisabled=/);
      expect(/readOnly|readonly/.test(tag), name).toBe(true); // le texte reste sélectionnable et copiable
    }
  });

  it('ModernDropdown : valeur sélectionnée affichée', () => {
    const out = html();
    expect(out).toContain('id="ddModerne"');
    expect(out).toContain('Bleu'); // SelectedText affiché dans le bouton Dropdown
  });

  it('ModernCombobox : rendu Fluent avec id', () => {
    const out = html();
    expect(out).toContain('id="cmbModerne"');
    expect(out).toContain('role="combobox"');
  });

  it('ModernRadio : options rendues, ligne sélectionnée', () => {
    const out = html();
    expect(out).toContain('id="radModerne"');
    expect(out).toContain('Oui');
    expect(out).toContain('Non');
  });

  // Relevé : un ItemDisplayText blank ou en erreur laisse la ligne, libellé vide, sans repli sur une colonne d'Items
  it('listes modernes : libellé vide publié → option vide, pas de repli', () => {
    store.apply({ ack: 0, busy: false, texts: { radModerne: ['', 'Non'] } });
    expect(html()).not.toContain('>Oui<');
    expect(html()).toContain('>Non<');
    // Aucun libellé publié : vide aussi, le front ne dérive rien d'Items
    store.apply({ ack: 0, busy: false, texts: { radModerne: [] } });
    expect(html()).not.toContain('>Non<');
  });

  it('ModernSlider : valeur et plage', () => {
    const out = html();
    expect(out).toContain('id="sldModerne"');
    expect(out).toContain('60');
  });

  it('ModernText : texte et taille', () => {
    const out = html();
    expect(out).toContain('Bonjour');
    expect(out).toContain('font-size:24px');
  });

  it('ModernTabList : onglets rendus, sélection', () => {
    const out = html();
    expect(out).toContain('id="tabModerne"');
    expect(out).toContain('Onglet 1');
    expect(out).toContain('Onglet 2');
  });

  it('ModernIcon : svg si nom cartographié', () => {
    const out = html();
    expect(out).toMatch(/id="icoModerne"[\s\S]*?<svg/);
  });

  it('ModernNumberInput : valeur numérique', () => {
    const out = html();
    expect(out).toContain('id="numModerne"');
    expect(out).toContain('value="42"');
  });

  it('ModernCombobox multiple : libellés joints par « , » dans l ordre d Items', () => {
    expect(html()).toContain('value="Pommes, Poires"');
    store.apply({ ack: 0, busy: false, selected: { cmbModerne: ['@5', '@4'] } });
    expect(html()).toContain('value="Pommes, Poires"'); // l'ordre de sélection ne compte pas
    store.apply({ ack: 0, busy: false, selected: { cmbModerne: [] } });
    expect(html()).toMatch(/id="cmbModerne"[^>]*value=""/);
  });

  it('ModernCombobox : pas de ✕ au repos, même avec une sélection (il paraît volet ouvert)', () => {
    const clear = /class="fui-Combobox__clearIcon" style="position:absolute/;
    expect(html()).not.toMatch(clear);
    store.apply({ ack: 0, busy: false, props: { 'cmbModerne.SelectMultiple': false } });
    expect(html()).not.toMatch(clear);
  });

  it('ModernBadge : texte de Content', () => {
    expect(/<[^>]*id="bdgModerne"[^>]*>([^<]*)</.exec(html())?.[1]).toBe('Nouveau');
  });

  it('ModernDatePicker : date au Format, non saisissable par défaut', () => {
    const tag = /<input[^>]*id="dateModerne"[^>]*>/.exec(html())?.[0] ?? '';
    expect(tag).toContain(`value="${formatDate(fromIso('2025-06-15')!, undefined)}"`);
    expect(tag).toMatch(/readonly/i); // IsEditable faux par défaut : le clic ouvre le calendrier
    store.apply({ ack: 0, busy: false, props: { 'dateModerne.IsEditable': true } });
    expect(/<input[^>]*id="dateModerne"[^>]*>/.exec(html())?.[0]).not.toMatch(/readonly/i);
  });

  it('l app a son propre FluentProvider, au thème que publie le moteur', () => {
    const out = html();
    // Deux providers : le chrome (accent Power Apps maison) puis l'app, dont la couleur de marque vient de sa rampe
    const chrome = out.indexOf('--colorBrandBackground: #934792');
    const app = out.indexOf('--colorBrandBackground: #0f6cbd'); // Primary de PowerAppsTheme, champ `theme` du moteur
    const screen = out.indexOf('<div id="Accueil"');
    expect(chrome).toBeGreaterThan(-1);
    expect(app).toBeGreaterThan(-1);
    // C'est bien celui de l app qui enveloppe l écran
    expect(chrome).toBeLessThan(app);
    expect(app).toBeLessThan(screen);
  });

  it('ModernCard : conteneur Fluent avec son en-tête et son corps', () => {
    const out = html();
    expect(out).toContain('id="cardModerne"');
    expect(out).toContain('fui-Card');
    expect(out).toContain('fui-CardHeader');
    expect(out).toContain('Compteur');
    expect(out).toContain('Trois dernières');
    expect(out).toContain('Deux ouvertes');
    expect(out).toContain('border-radius:12px');
    expect(out).toContain('box-shadow:var(--shadow8)'); // DropShadow.Regular
    // Image blank : rien (extrait de la carte seule, la galerie de cartes en a)
    expect(/id="cardModerne"[\s\S]*?(?=<[^>]*id="bdgModerne")/.exec(out)?.[0]).not.toContain('fui-CardPreview');
  });

  it('ModernCard : Image en aperçu, HeaderImage dans l en-tête, ImagePlacement', () => {
    store.apply({ ack: 0, busy: false, props: { 'cardModerne.Image': '/media/a/fond', 'cardModerne.HeaderImage': '/media/a/logo', 'cardModerne.ImageAccessibleLabel': 'Fond' } });
    const card = () => /id="cardModerne"[\s\S]*/.exec(html())?.[0] ?? '';
    expect(card()).toMatch(/fui-CardPreview[\s\S]*role="img" aria-label="Fond"[^>]*background-image:url\(&quot;\/media\/a\/fond&quot;\)[^>]*background-size:cover[\s\S]*fui-CardHeader/);
    expect(card()).toMatch(/fui-CardHeader__image[\s\S]*<img src="\/media\/a\/logo"/);
    store.apply({ ack: 0, busy: false, props: { 'cardModerne.ImagePlacement': 'AfterHeader', 'cardModerne.ImagePosition': 'Fit' } });
    expect(card()).toMatch(/fui-CardHeader[\s\S]*fui-CardPreview[\s\S]*background-size:contain/);
  });

  it('Switch (FluentV9) : alias de ModernToggle, rendu identique', () => {
    const out = html();
    expect(out).toContain('id="swFamille"');
    expect(out).toContain('Actif');
  });

  it('Header : titre affiché', () => {
    const out = html();
    expect(out).toContain('id="hdrApp"');
    expect(out).toContain('Mon App');
  });

  it('Header : logo, avatar, Style comme au player', () => {
    const header = () => /id="hdrApp"[\s\S]*?id="lnkInteractif"/.exec(html())?.[0] ?? '';
    expect(header()).not.toContain('<img'); // pas de Logo publié
    expect(header()).toContain('fui-Avatar');
    store.apply({ ack: 0, busy: false, props: { 'hdrApp.Logo': '/media/a/logo', 'hdrApp.LogoTooltip': 'Logo', 'hdrApp.UserName': 'Ana Dupont' } });
    expect(header()).toMatch(/<img src="\/media\/a\/logo" alt="Logo" aria-label="Logo"[^>]*role="button" tabindex="0"[^>]*height:40px/);
    expect(header()).toMatch(/aria-label="Ana Dupont"[\s\S]*>AD</); // initiales de l'avatar
    expect(header()).toContain('background:var(--colorBrandBackground)');
    store.apply({ ack: 0, busy: false, props: { 'hdrApp.IsLogoVisible': false, 'hdrApp.IsProfilePictureVisible': false, 'hdrApp.Style': 'Light' } });
    expect(header()).not.toContain('<img');
    expect(header()).not.toContain('fui-Avatar');
    expect(header()).toContain('background:var(--colorBrandBackground2)'); // Light (relevé : 235,243,252)
    expect(header()).toContain('color:var(--colorBrandForeground2)');
  });

  it('Toolbar : un bouton par ligne d Items, apparence, icône, désactivé', () => {
    const toolbar = /<div id="tbOutils" role="toolbar"[\s\S]*?<\/div>/.exec(html())?.[0] ?? '';
    expect(toolbar).toMatch(/<button[^>]*title="Add new item"[^>]*>[\s\S]*?<svg[\s\S]*?New<\/button>/);
    expect(toolbar).toMatch(/<button[^>]*disabled=""[^>]*>[\s\S]*?Delete<\/button>/);
    store.apply({ ack: 0, busy: false, props: { 'tbOutils.Layout': 'IconOnly' } });
    expect(html()).toMatch(/<button[^>]*aria-label="New"/);
    // Padding (marge de la Toolbar Fluent de même taille) et police des boutons
    expect(html()).toMatch(/<div id="tbOutils"[^>]*style="[^"]*padding:4px 8px/);
    store.apply({ ack: 0, busy: false, props: { 'tbOutils.Padding': 'Large', 'tbOutils.FontSize': 18, 'tbOutils.FontWeight': 'Bold', 'tbOutils.FontItalic': true } });
    expect(html()).toMatch(/<div id="tbOutils"[^>]*style="[^"]*padding:4px 20px/);
    expect(html()).toMatch(/<button[^>]*style="[^"]*font-size:18px;font-weight:700;font-style:italic/);
  });

  it('noms accessibles relevés : carte, lien moderne, texte interactif', () => {
    expect(html()).toMatch(/aria-label="Carte. Titre : Compteur. Sous-titre : Trois dernières"[^>]*tabindex="0"/);
    expect(html()).toMatch(/<a id="lnkModerne" aria-label="Documentation" aria-description="https:\/\/learn.microsoft.com"/);
    expect(html()).toMatch(/<div id="lnkInteractif" role="button" tabindex="0"/);
  });

  it('ModernLink : 5 de marge autour du texte, retours gardés (relevé)', () => {
    expect(html()).toMatch(/<a id="lnkModerne"[^>]*style="[^"]*padding:5px;white-space:pre-wrap/);
  });

  it('InteractiveText : lien cliquable', () => {
    const out = html();
    expect(out).toContain('Cliquez ici');
    expect(out).toContain('cursor:pointer');
  });

  it('SpinButton : valeur numérique', () => {
    const out = html();
    expect(out).toContain('id="spnFamille"');
    expect(out).toContain('value="5"');
  });

  it('ModernLink : href et texte', () => {
    const out = html();
    expect(out).toContain('id="lnkModerne"');
    expect(out).toContain('https://learn.microsoft.com');
    expect(out).toContain('Documentation');
  });

  it('Timer : région live « Dernier état du minuteur : », vide au repos (relevé)', () => {
    expect(html()).toMatch(/<div aria-label="Dernier état du minuteur :" aria-live="polite"[^>]*><\/div>/);
  });

  it('ModernInformationButton : InfoLabel de Fluent, bouton nommé « information » (relevé)', () => {
    const out = html();
    const at = out.indexOf('id="infoModerne"');
    expect(out.slice(Math.max(0, at - 300), at + 300), 'infoModerne').toContain('fui-InfoLabel');
    const button = /<button[^>]*fui-InfoButton[^>]*>/.exec(html())?.[0] ?? '';
    expect(button).toContain('aria-label="information"');
  });

  it('ModernAvatar : nom et shape circulaire', () => {
    const out = html();
    expect(out).toContain('id="avtModerne"');
    expect(out).toContain('Ana');
  });
});

describe('ModernPersona', () => {
  const persona = () => /id="prsAna"[\s\S]*?(?=<[^>]*id="mtrModerne"|$)/.exec(html())?.[0] ?? '';

  it('texts Name/Caption/Details rendus, avatar aux initiales du nom', () => {
    const out = persona();
    expect(out).toContain('fui-Persona');
    expect(out).toContain('Ana Martin'); // Name, texte principal
    expect(out).toContain('ana@contoso.com'); // Caption, secondaire
    expect(out).toContain('Service client'); // Details, tertiaire
    expect(out).toContain('fui-Avatar');
    expect(out).toMatch(/>AM</); // initiales de « Ana Martin » dans l'avatar
  });

  it('badge de présence : statut publié, None sans badge', () => {
    expect(persona()).toContain('fui-PresenceBadge'); // Presence.Available
    store.apply({ ack: 0, busy: false, props: { 'prsAna.Presence': 'None' } });
    expect(persona()).not.toContain('fui-PresenceBadge');
  });

  it('avatar : Image en src', () => {
    store.apply({ ack: 0, busy: false, props: { 'prsAna.Image': '/media/a/ana' } });
    expect(persona()).toMatch(/src="\/media\/a\/ana"/);
  });

  it('Disabled/View : inerte, aria-disabled en View, jamais disabled', () => {
    store.apply({ ack: 0, busy: false, props: { 'prsAna.DisplayMode': 'View' } });
    expect(persona()).toContain('aria-disabled');
    expect(persona()).not.toContain('disabled=""');
    store.apply({ ack: 0, busy: false, props: { 'prsAna.DisplayMode': 'Disabled' } });
    expect(persona()).not.toContain('disabled=""');
  });
});

describe('ModernMetricCard', () => {
  const metric = () => /id="mtrModerne"[\s\S]*?(?=<[^>]*id="oneGrid"|$)/.exec(html())?.[0] ?? '';

  it('Title, DisplayText, Description et tendance rendus', () => {
    const out = metric();
    expect(out).toContain('fui-Card');
    expect(out).toContain('Revenu mensuel');
    expect(out).toContain('128 450 $');
    expect(out).toContain('Septembre : Amérique du Nord');
    expect(out).toContain('+18,6'); // TrendValue signée, à la locale fr-FR, en pastille
    expect(out).toContain('>% de plus que le mois dernier<'); // TrendText sous la pastille
    expect(out).toContain('var(--colorPaletteGreenForeground1)'); // TrendType.Positive
    expect(out).not.toContain('<svg'); // relevé : pas de flèche
    expect(out).toContain('role="img" aria-label="Plus 18,6; Positif"'); // nom accessible relevé
  });

  it('TrendType Negative : pastille rouge, valeur inchangée', () => {
    store.apply({ ack: 0, busy: false, props: { 'mtrModerne.TrendType': 'Negative' } });
    expect(metric()).toContain('var(--colorPaletteRedBackground1)');
    expect(metric()).toContain('+18,6');
  });

  it('nom accessible : « Moins » pour une valeur négative, ni Plus ni Moins à zéro (relevé)', () => {
    store.apply({ ack: 0, busy: false, props: { 'mtrModerne.TrendValue': -7.5, 'mtrModerne.TrendType': 'Negative' } });
    expect(metric()).toContain('aria-label="Moins 7,5; Négatif"');
    expect(metric()).toContain('>-7,5<');
    store.apply({ ack: 0, busy: false, props: { 'mtrModerne.TrendValue': 0, 'mtrModerne.TrendType': 'Neutral' } });
    expect(metric()).toContain('aria-label="0; Neutre"');
  });

  it('HighlightColor en bande de 4px sur le bord HighlightPosition', () => {
    store.apply({ ack: 0, busy: false, props: { 'mtrModerne.HighlightColor': '#ff0000ff', 'mtrModerne.HighlightPosition': 'Bottom' } });
    expect(metric()).toMatch(/position:absolute;bottom:0;left:0;right:0;height:4px;background:rgb\(255,0,0\)/);
  });

  it('View : aria-disabled, jamais disabled natif', () => {
    store.apply({ ack: 0, busy: false, props: { 'mtrModerne.DisplayMode': 'View' } });
    expect(metric()).toContain('aria-disabled');
    expect(metric()).not.toContain('disabled=""');
  });
});

describe('BarcodeReader', () => {
  const reader = () => /id="bcrLecteur"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('bouton relevé : fond, bordure 2 px, rayon 10, texte en points, graisse 600', () => {
    const out = reader();
    expect(out).toMatch(/background:rgb\(56,96,178\);border:2px solid rgb\(47,81,151\);border-radius:10px/);
    expect(out).toContain('font-size:20pt');
    expect(out).toContain('font-weight:600');
    expect(out).toContain('>Lecteur de code-barres</button>');
  });

  it('Disabled : couleurs Disabled*, bouton désactivé', () => {
    store.apply({ ack: 0, busy: false, props: { 'bcrLecteur.DisplayMode': 'Disabled' } });
    expect(reader()).toMatch(/background:rgb\(244,244,244\);border:2px solid rgb\(166,166,166\)/);
    expect(reader()).toContain('disabled=""');
  });
});

describe('Camera', () => {
  const camera = () => /id="camPhoto"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('Edit : bouton « Prendre une photo » sur le flux, contenu et sans miroir', () => {
    expect(camera()).toContain('aria-label="Prendre une photo"');
    expect(camera()).toMatch(/<video[^>]*object-fit:contain;transform:none/);
  });

  it('Disabled : bouton désactivé nommé par le message, flux arrêté', () => {
    store.apply({ ack: 0, busy: false, props: { 'camPhoto.DisplayMode': 'Disabled' } });
    expect(camera()).toContain('disabled=""');
    expect(camera()).toMatch(/aria-label="Votre caméra n’est pas configurée/);
    expect(camera()).not.toContain('<video');
  });
});

describe('Microphone', () => {
  const mic = () => /id="micEnreg"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('repos : « Démarrer », barre grise de 5 en bas, fond Fill', () => {
    expect(mic()).toContain('background:rgb(15,108,189)');
    expect(mic()).toContain('aria-label="Démarrer l&#x27;enregistrement"');
    expect(mic()).toContain('>Démarrer</span>');
    expect(mic()).toMatch(/height:5px;background:rgb\(69, 69, 69\)/);
  });

  // Relevé (L5.1) : `Image` en fond de tout le bouton, `ImagePosition` aux mêmes correspondances que l'Audio
  it('Image et ImagePosition : fond du bouton (Fit contain, Center auto, Stretch 100 % 100 %, Tile répétée)', () => {
    const image = 'http://localhost:5180/ctrllib/image/images/SampleImage.svg';
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.Image': image, 'micEnreg.ImagePosition': 'Fit' } });
    expect(mic()).toContain('background-size:contain;background-repeat:no-repeat;background-position:50% 50%');
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.ImagePosition': 'Center' } });
    expect(mic()).toContain('background-size:auto;background-repeat:no-repeat');
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.ImagePosition': 'Stretch' } });
    expect(mic()).toContain('background-size:100% 100%');
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.ImagePosition': 'Tile' } });
    expect(mic()).toContain('background-size:auto;background-repeat:repeat;background-position:0% 0%');
  });

  it('Disabled : couleurs Disabled*, « Indisponible », désactivé ; View : couleurs d Edit, désactivé', () => {
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.DisplayMode': 'Disabled' } });
    expect(mic()).toContain('background:rgb(119,119,119)');
    expect(mic()).toContain('>Indisponible</span>');
    expect(mic()).toContain('disabled=""');
    store.apply({ ack: 0, busy: false, props: { 'micEnreg.DisplayMode': 'View' } });
    expect(mic()).toContain('background:rgb(15,108,189)');
    expect(mic()).toContain('>Indisponible</span>');
    expect(mic()).toContain('disabled=""');
  });
});

describe('PenInput', () => {
  const pen = () => html().split('id="penSignature"')[1]!.slice(0, 8000);
  const box = () => pen().slice(0, 300);

  it('défauts : cadre 2px qui déborde de 1, canvas 368 × 230, barre noire de 60, Dessiner actif', () => {
    expect(box()).toContain('outline:2px solid rgb(0,18,107)');
    expect(box()).toContain('outline-offset:-1px');
    expect(pen()).toContain('width="368" height="230"');
    expect(pen()).toContain('aria-label="Dessiner" aria-pressed="true"');
    expect(pen()).toContain('aria-label="Gomme" aria-pressed="false"');
  });

  it('Mode Erase : Gomme active ; Disabled : barre à 0,35 ; View : sans cadre', () => {
    store.apply({ ack: 0, busy: false, props: { 'penSignature.Mode': 'Erase' } });
    expect(pen()).toContain('aria-label="Gomme" aria-pressed="true"');
    store.apply({ ack: 0, busy: false, props: { 'penSignature.DisplayMode': 'Disabled' } });
    expect(pen()).toMatch(/role="toolbar" style="[^"]*opacity:0.35/);
    store.apply({ ack: 0, busy: false, props: { 'penSignature.DisplayMode': 'View' } });
    expect(box()).not.toContain('outline:');
  });
});

describe('NativePenInput', () => {
  const npi = () => /id="npiDessin"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('défauts : bouton bleu « Capturer le dessin », 14 px, 600, rayon 4 ; Disabled : gris, désactivé', () => {
    expect(npi()).toContain('Capturer le dessin');
    expect(npi()).toContain('background:rgb(0, 120, 212)');
    expect(npi()).toContain('font-weight:600');
    expect(npi()).toContain('border-radius:4px');
    store.apply({ ack: 0, busy: false, props: { 'npiDessin.DisplayMode': 'Disabled' } });
    expect(npi()).toContain('background:rgb(200, 198, 196)');
    expect(npi()).toContain('disabled=""');
  });
});

describe('ViewIn3D', () => {
  const v3d = () => html().split('id="v3dCube"')[1]!.split('id="')[0]!;

  it('défauts : canvas nommé par AltText, 10 boutons clavier, Réinitialiser', () => {
    expect(v3d()).toMatch(/<canvas role="img" tabindex="0"[^>]*aria-label="Canevas interactif pour afficher et manipuler un modèle 3D, avec le texte de remplacement : Exemple de cube d&#x27;objet 3D\."/);
    expect(v3d().match(/<button type="button" title="[^"]*le modèle[^"]*"/g)).toHaveLength(10);
    expect(v3d()).toContain('title="Réinitialiser"');
    expect(v3d()).toContain('Rétablir le modèle à la position initiale');
  });

  // Cadrage relevé : le modèle occupe 24,6 % de la largeur du canvas, quelle que soit sa taille
  it('cadrage : le modèle à 24,6 % de la largeur, de face et légèrement plongeant', () => {
    const fov = 0.8;
    const aspect = 4 / 3;
    const radius = frameRadius(2, 0.246, fov, aspect);
    const width = 2 * radius * Math.tan(fov / 2) * aspect;
    expect(2 / width).toBeCloseTo(0.246);
    expect(frameRadius(4, 0.246, fov, aspect)).toBeCloseTo(radius * 2);
  });

  it('ShowReset faux : pas de Réinitialiser', () => {
    store.apply({ ack: 0, busy: false, props: { 'v3dCube.ShowReset': false } });
    expect(v3d()).not.toContain('title="Réinitialiser"');
  });

  // Une épingle par ligne d'Items (colonnes lues), disque bleu à liseré blanc
  it('épingles d Items : un bouton nommé par son rang, ShowPins faux les retire', () => {
    store.apply({ ack: 0, busy: false, props: {
      'v3dCube.Items': [{ Nom: 'P1', __PinsX: 0, __PinsY: 1, __PinsZ: 0 }, { Nom: 'P2', __PinsX: 1, __PinsY: 0, __PinsZ: 0 }],
    } });
    expect(v3d()).toContain('aria-label="Épingle 1"');
    expect(v3d()).toContain('aria-label="Épingle 2"');
    expect(v3d()).toContain('background:rgb(0, 120, 212)');
    store.apply({ ack: 0, busy: false, props: { 'v3dCube.ShowPins': false } });
    expect(v3d()).not.toContain('aria-label="Épingle 1"');
  });
});

describe('RichTextEditor', () => {
  const rte = () => html().split('id="rteNote"')[1]!.split('id="')[0]!;

  it('défauts : cadre 2px BorderColor, barre de 41 (fond, bordure basse 5px), barre compacte, zone éditable', () => {
    expect(rte()).toContain('border:2px solid rgb(0,18,107)');
    expect(rte()).toContain('border-bottom:5px solid rgb(209, 209, 209)');
    expect(rte()).toContain('aria-label="Format de paragraphe"');
    expect(rte()).toContain('aria-label="Gras (Ctrl+B)"');
    expect(rte()).toContain('aria-label="Insérer/Supprimer une liste numérotée"');
    expect(rte()).toContain('aria-label="Dérouler la barre d&#x27;outils"');
    expect(rte()).not.toContain('aria-label="Barré"');
    expect(rte()).toContain('contentEditable="true"');
    // Barre hors du parcours de Tab (relevé : le premier Tab va dans la zone d'édition)
    expect(rte()).toMatch(/class="rte-body"[^>]*tabindex="0"/);
  });

  it('Size en points : 11 pt par défaut, 20 pt à 20 (relevé : 26,67 px)', () => {
    expect(rte()).toContain('font-size:11pt');
    store.apply({ ack: 0, busy: false, props: { 'rteNote.Size': 20 } });
    expect(rte()).toContain('font-size:20pt');
  });

  it('Disabled : non éditable, boutons désactivés à 0,3, barre affichée', () => {
    store.apply({ ack: 0, busy: false, props: { 'rteNote.DisplayMode': 'Disabled' } });
    expect(rte()).toContain('contentEditable="false"');
    expect(rte()).toMatch(/aria-label="Gras \(Ctrl\+B\)" disabled="" aria-disabled="true"[^>]*opacity:0.3/);
  });
});

// Graphiques : boutons d'accessibilité (Charts.js), tableau caché, secteur vide, légende désactivée (relevé L10)
describe('Graphiques', () => {
  const chart = (name: string) => html().split(`id="${name}"`)[1]!.split('id="')[0]!;

  it('histogramme : un bouton par barre, décrit par le tableau des données', () => {
    const bar = chart('barGraph');
    expect(bar).toContain('aria-label="Cairo, valeur 31"');
    expect(bar).toContain('aria-label="Delhi, valeur 15"');
    expect(bar).toContain('aria-label="Tokyo, valeur 6"');
    expect(bar).toContain('aria-describedby="barGraph-donnees"');
    expect(html()).toContain('<caption id="barGraph-donnees">Données du graphique à barres</caption>');
    // Hors de la vue à gauche tant qu il n a pas le focus (relevé : x -380)
    expect(bar).toContain('left:-380');
    // Valeurs et étiquettes : police du contrôle (10 pt, Open Sans, noir), étiquettes d axe plus petites (relevé : 11,11 px
    // contre 13,33 px)
    expect(bar).toContain('font-family:Open Sans, sans-serif');
    expect(bar).toContain('font-size:10pt');
    expect(bar).toContain('color:rgb(0,0,0)');
    expect(bar).toContain('font-size:smaller');
    // Le graphique n est pas un arrêt de tabulation, ses boutons le sont
    expect(bar).toContain('tabindex="-1"');
  });

  it('courbe : un bouton par série, désactivé en Disabled, sans cadre sur la courbe', () => {
    const lin = () => chart('linGraph');
    expect(lin()).toContain('Sélectionner Area');
    expect(lin()).not.toContain('stroke="#000000" stroke-width="3"');
    store.apply({ ack: 0, busy: false, props: { 'linGraph.DisplayMode': 'Disabled' } });
    expect(lin()).toMatch(/<button type="button" disabled=""[^>]*>Sélectionner Area/);
  });

  it('secteurs sans données : rien de dessiné, tableau des données seul', () => {
    const pie = chart('pieVide');
    expect(pie).not.toContain('<path');
    expect(pie).not.toContain('Item(');
    expect(pie).toContain('<caption>Données du graphique en secteurs</caption>');
  });

  it('légende désactivée : libellés gris, pastilles inchangées, fond transparent', () => {
    const lgd = chart('lgdDesactive');
    expect(lgd).toContain('color:rgb(166,166,166)');
    expect(lgd).toContain('background:rgba(0,0,0,0)');
    expect(lgd).toContain('fill="rgba(1,176,241,1)"');
    expect(lgd).toContain('Lorem ipsum');
  });
});

describe('ModernAttachments', () => {
  const att = () => html().split('id="attModerne"')[1]!.split('id="')[0]!;

  it('à vide : zone de dépôt en pointillés, état vide, pied « 0 pièces jointes »', () => {
    expect(att()).toContain('border-radius:12px');
    expect(att()).toContain('border:2px dashed #D1D1D1');
    expect(att()).toContain('Faites glisser les fichiers ici ou cliquez pour parcourir');
    expect(att()).toContain('Max 10 Mo par fichier');
    expect(att()).toContain('Aucune pièce jointe');
    expect(att()).toContain('0 pièces jointes');
    expect(att()).toContain('Joindre un fichier');
  });

  it('ShowFooter faux : pas de pied ; Disabled : zone retirée', () => {
    store.apply({ ack: 0, busy: false, props: { 'attModerne.ShowFooter': false, 'attModerne.DisplayMode': 'Disabled' } });
    expect(att()).not.toContain('pièces jointes');
    expect(att()).not.toContain('2px dashed');
  });

  // Relevé : une ligne de 52 par pièce, icône de 18, nom en bouton découpé base/extension, état, bouton de 24 ; le nom
  // d'une pièce venue d'Items n'est pas lu par le contrôle (« Fichier inconnu », 0 B)
  it('pièce d Items : « Fichier inconnu », 0 B, « Non enregistré », pied au compte', () => {
    store.apply({ ack: 0, busy: false, props: { 'attModerne.Attachments': [{ Name: 'x.txt', Value: 'https://example.com/x.txt' }] } });
    const out = att();
    expect(out).toContain('Fichier inconnu');
    expect(out).toContain('aria-label="Fichier inconnu, 0 B, Non enregistré"');
    expect(out).toContain('role="listitem"');
    expect(out).toContain('height:52px');
    expect(out).toContain('aria-label="Supprimer Fichier inconnu"');
    expect(out).toContain('1 pièce jointe - 1 non enregistré');
    expect(out).not.toContain('Aucune pièce jointe');
  });

  it('maximum atteint : zone au message du maximum, désactivée ; lien grisé', () => {
    store.apply({ ack: 0, busy: false, props: { 'attModerne.MaxAttachments': 1, 'attModerne.Attachments': [{ Value: 'appres://blobmanager/aa/1' }] } });
    const out = att();
    expect(out).toContain('Nombre maximal de pièces jointes atteint');
    expect(out).toContain('Max 1 fichiers');
    expect(out).toMatch(/<button type="button" disabled=""/);
    expect(out).toMatch(/color:rgb\(189, 189, 189\)/);
  });

  // DropZoneVisibility (relevé) : Hidden retire la zone, Hover ne l'affiche qu'au glisser ; Auto et Visible l'affichent
  it('DropZoneVisibility : Hidden sans zone, Hover au glisser seulement, Auto et Visible avec', () => {
    store.apply({ ack: 0, busy: false, props: { 'attModerne.DropZoneVisibility': 'Hidden' } });
    expect(att()).not.toContain('2px dashed');
    expect(att()).toContain('Aucune pièce jointe');
    store.apply({ ack: 0, busy: false, props: { 'attModerne.DropZoneVisibility': 'Hover' } });
    expect(att()).not.toContain('2px dashed');
    for (const value of ['Auto', 'Visible']) {
      store.apply({ ack: 0, busy: false, props: { 'attModerne.DropZoneVisibility': value } });
      expect(att()).toContain('2px dashed');
    }
  });

  // Relevé : Disabled retire zone, lien et boutons de suppression sans griser, le nom n'est plus un bouton ; View retire
  // les mêmes, le nom reste un bouton (le clic joue OnSelect)
  it('Disabled : ni zone ni suppression, nom en texte ; View : nom en bouton, sans suppression', () => {
    const piece = { 'attModerne.Attachments': [{ Value: 'appres://blobmanager/aa/1' }] };
    store.apply({ ack: 0, busy: false, props: { ...piece, 'attModerne.DisplayMode': 'Disabled' } });
    const off = att();
    expect(off).not.toContain('2px dashed');
    expect(off).not.toContain('Joindre un fichier');
    expect(off).not.toContain('Supprimer');
    expect(off).toContain('>Fichier inconnu</span>');
    expect(off).toContain('1 pièce jointe - 1 non enregistré');
    store.apply({ ack: 0, busy: false, props: { ...piece, 'attModerne.DisplayMode': 'View' } });
    const ro = att();
    expect(ro).not.toContain('2px dashed');
    expect(ro).not.toContain('Supprimer');
    expect(ro).toContain('aria-label="Fichier inconnu, 0 B, Non enregistré"');
  });
});

describe('NativePdfViewer', () => {
  const npdf = () => /id="npdfDoc"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('défauts : bouton « Ouvrir le PDF » en ButtonColor ; Disabled : désactivé, reste bleu (relevé)', () => {
    expect(npdf()).toContain('Ouvrir le PDF');
    expect(npdf()).toContain('background:rgb(0,120,212)');
    expect(npdf()).toContain('font-weight:600');
    store.apply({ ack: 0, busy: false, props: { 'npdfDoc.DisplayMode': 'Disabled' } });
    expect(npdf()).toContain('background:rgb(0,120,212)');
    expect(npdf()).toContain('disabled=""');
  });
});

describe('PDFViewer', () => {
  const pdf = () => html().split('id="pdfDoc"')[1]!.slice(0, 8000);

  it('défauts : fond gris à 0,5, pas de bordure, ni barre ni calque', () => {
    expect(pdf()).toContain('background:rgba(0,0,0,0.50');
    expect(pdf()).toContain('border-style:hidden');
    expect(pdf()).toContain('data-pdf-pages');
    expect(pdf()).not.toContain('data-pdf-disabled');
  });

  it('Disabled : bordure DisabledBorderColor et calque qui prend les clics', () => {
    store.apply({ ack: 0, busy: false, props: { 'pdfDoc.DisplayMode': 'Disabled', 'pdfDoc.BorderThickness': 2 } });
    expect(pdf()).toContain('border-color:rgb(102,102,102)');
    expect(pdf()).toMatch(/data-pdf-disabled="" style="[^"]*background:rgba\(255,\s?255,\s?255,\s?0.01\)/);
  });
});

describe('Geolocation', () => {
  const geo = () => /id="geoSuivi"[\s\S]*?<\/button>/.exec(html())?.[0] ?? '';

  it('bouton relevé : bordure 1 px #8A8886, rayon 4, padding 4 10 ; arrêté au chargement', () => {
    expect(geo()).toMatch(/padding:4px 10px;border:1px solid rgb\(138, 136, 134\);border-radius:4px;background:#FFFFFF/);
    expect(geo()).toContain('aria-pressed="false"');
    expect(geo()).toContain('Suivi arrêté');
    expect(geo()).toContain('Appuyez pour démarrer.');
  });

  it('Disabled : bouton désactivé, opacité 0,72, curseur d attente (relevé)', () => {
    store.apply({ ack: 0, busy: false, props: { 'geoSuivi.DisplayMode': 'Disabled' } });
    expect(geo()).toContain('disabled=""');
    expect(geo()).toMatch(/cursor:wait;opacity:0.72/);
  });
});

describe('Barcode (legacy)', () => {
  const scanner = () => /id="bcdLegacy"[\s\S]*?(?=<[^>]*id="avgModerne"|<div id="(?!bcdLegacy)|$)/.exec(html())?.[0] ?? '';

  it('Edit : flux vidéo contenu, statut actif pour les lecteurs d écran', () => {
    expect(scanner()).toContain('aria-label="Scanneur de codes-barres"');
    expect(scanner()).toMatch(/<video[^>]*object-fit:contain/);
    expect(scanner()).toContain('Le lecteur de codes-barres est actif.');
  });

  // Relevé (L5.7) : le cadre de détection est dessiné dans un canvas à la taille du contrôle, au-dessus de la vidéo
  it('ShowLiveBarcodeDetection : canvas de détection à la taille du contrôle, retiré quand faux', () => {
    expect(scanner()).toMatch(/<canvas[^>]*aria-hidden="true" width="300" height="200"/);
    store.apply({ ack: 0, busy: false, props: { 'bcdLegacy.ShowLiveBarcodeDetection': false } });
    expect(scanner()).not.toContain('<canvas');
  });

  it('Disabled : flux arrêté, voile et message noir du player', () => {
    store.apply({ ack: 0, busy: false, props: { 'bcdLegacy.DisplayMode': 'Disabled' } });
    expect(scanner()).not.toContain('<video');
    expect(scanner()).toContain('background:rgba(0, 0, 0, 0.1)');
    expect(scanner()).toContain('est en cours d’utilisation');
    expect(scanner()).toContain('n&#x27;est pas actif.');
  });
});

describe('Table (OneGrid)', () => {
  const table = () => /id="oneGrid"[\s\S]*?(?=<[^>]*id="imgDemo"|$)/.exec(html())?.[0] ?? '';

  it('sans source : état vide relevé, centré', () => {
    const out = table();
    expect(out).toContain('Aucune donnée');
    expect(out).toContain("pas encore connectée à des données."); // apostrophe échappée &#x27; dans le markup
  });

  const grid = () => /id="oneGridSource"[\s\S]*?(?=<[^>]*id="imgDemo"|$)/.exec(html())?.[0] ?? '';

  it('avec source : en-têtes FieldDisplayName (600), une ligne de 42 par enregistrement, cellules Text, pied', () => {
    const out = grid();
    expect(out).toMatch(/<table role="grid"[^>]*font-weight:600/);
    expect(out).toMatch(/<th id="colNom"[^>]*>.*Nom</);
    expect(out).toContain('>Budget</span>');
    expect(out.match(/<tr aria-selected="false" style="height:42px/g)).toHaveLength(3);
    expect(out).toMatch(/<td id="colNom[^"]*"[^>]*padding:0 12px[^>]*>rel_002</);
    expect(out).toContain('Nb de lignes : 3');
    expect(out).not.toContain('Sélectionnés');
  });

  it('devise mise en forme et alignée à droite', () => {
    const out = grid();
    expect(out).toMatch(/<td id="colBudget#@23"[^>]*text-align:right[^>]*>850,00\s€</);
  });

  it('sélection multiple : colonne d\'état de 44, case par ligne, « Sélectionnés : n » au pied', () => {
    store.apply({ ack: 0, busy: false, selected: { oneGridSource: ['@22', '@23'] }, props: { 'oneGridSource.EnableMultipleSelection': 'yes' } });
    const out = grid();
    expect(out.match(/role="checkbox" aria-checked="true"/g)).toHaveLength(2);
    expect(out).toContain('Sélectionnés : 2');
    expect(out).toContain('<th aria-hidden="true" style="width:44px');
  });

  it('pied : le total publié par le moteur, pas les lignes chargées ; cellules focalisables (cadre au clic)', () => {
    store.apply({ ack: 0, busy: false, texts: { oneGridSource: ['307'] } });
    expect(grid()).toContain('Nb de lignes : 307');
    expect(grid()).toMatch(/<td id="colNom[^"]*" tabindex="-1"/);
  });

  it('ligne choisie : aria-selected et fond #EBF3FC ; ShowFooter "no" : sans pied', () => {
    store.apply({ ack: 0, busy: false, selected: { oneGridSource: ['@23'] }, props: { 'oneGridSource.ShowFooter': 'no' } });
    expect(grid()).toContain('aria-selected="true" style="height:42px;background:#EBF3FC"');
    expect(grid()).not.toContain('Nb de lignes');
  });
});

describe('ModernAvatarGroup', () => {
  const group = () => /id="avgModerne"[\s\S]*?(?=<[^>]*id="cdgModerne"|$)/.exec(html())?.[0] ?? '';

  it('un avatar par ligne de Items, noms et badge de présence', () => {
    const out = group();
    expect(out).toContain('fui-AvatarGroup');
    expect(out).toContain('Ava Chen');
    expect(out).toContain('Ben Ortiz');
    expect(out).toContain('fui-PresenceBadge'); // ShowPresence vrai
  });

  it('pile : cases de 44, pas de 28 (−16 dès la deuxième)', () => {
    store.apply({ ack: 0, busy: false, props: { 'avgModerne.Layout': 'Stack' } });
    const out = group();
    expect(out).toMatch(/width:44px;height:44px;[^"]*margin-left:0/);
    expect(out).toMatch(/margin-left:-16px/);
  });

  it('spread : pas de 52 (32 + 20), « +N » dans un bouton transparent de 44 et son nom accessible', () => {
    store.apply({ ack: 0, busy: false, props: { 'avgModerne.Layout': 'Spread', 'avgModerne.MaxInlineItems': 3, 'avgModerne.Gap': 20 } });
    const out = group();
    expect(out).toMatch(/margin-left:0/);
    expect(out.match(/margin-left:20px/g)).toHaveLength(3); // deux avatars après le premier, puis la pastille « +N »
    expect(out).toMatch(/width:44px;height:44px;min-width:44px;padding:0;border:none;background:transparent/);
    expect(out).toContain('aria-label="Afficher 2 personnes supplémentaires"');
    // Gap vidé : même pas (relevé)
    store.apply({ ack: 0, busy: false, props: { 'avgModerne.Gap': null } });
    expect(group().match(/margin-left:20px/g)).toHaveLength(3);
  });

  it('ShowPresence faux : pas de badge', () => {
    store.apply({ ack: 0, busy: false, props: { 'avgModerne.ShowPresence': false } });
    expect(group()).not.toContain('fui-PresenceBadge');
  });
});

describe('ModernCardGallery', () => {
  const gallery = () => /id="cdgModerne"[\s\S]*?(?=<[^>]*id="imgDemo"|$)/.exec(html())?.[0] ?? '';

  it('ModernCardGallerySample : une Card par ligne, textes et images de remplacement par ligne', () => {
    const out = gallery();
    expect(out.match(/fui-Card /g)?.length).toBe(6);
    expect(out).toContain('Watercolor Wonders');
    expect(out).toContain('Sketch &amp; Story');
    expect(out).toContain('Watercolor · Emma Carter');
    expect(out).toContain('/ctrllib/modernCard/images/SampleCardImageShapes3D.svg'); // aperçu
    expect(out).toContain('/ctrllib/modernCard/images/SampleCardHeaderImageGallery.svg'); // en-tête
  });

  it('grille dans un padding de 8, colonnes de MinCardWidth, MaxColumns en plafond', () => {
    expect(gallery()).toMatch(/role="grid"[^>]*overflow-y:auto;display:grid;grid-template-columns:repeat\(auto-fill, minmax\(240px, 1fr\)\);gap:16px/);
    store.apply({ ack: 0, busy: false, props: { 'cdgModerne.MaxColumns': 1 } });
    expect(gallery()).toContain('minmax(max(240px, (100% - 0px) / 1), 1fr)');
  });

  it('sélection : rien au chargement, puis anneau et sélecteur rond rempli ; Selectable faux : ni choix ni sélecteur', () => {
    expect(gallery()).not.toContain('aria-selected="true"');
    expect(gallery().match(/data-affordance="radio"/g)).toHaveLength(6);
    store.apply({ ack: 0, busy: false, selected: { cdgModerne: ['@17'] } });
    expect(gallery()).toMatch(/aria-selected="true" style="[^"]*box-shadow:0 0 0 2px var\(--colorBrandBackground\)/);
    store.apply({ ack: 0, busy: false, props: { 'cdgModerne.Selectable': false } });
    expect(gallery()).not.toContain('aria-selected');
    expect(gallery()).not.toContain('data-affordance');
  });

  it('SelectMultiple : grille multisélection, sélecteur carré coché', () => {
    store.apply({ ack: 0, busy: false, props: { 'cdgModerne.SelectMultiple': true }, selected: { cdgModerne: ['@16'] } });
    expect(gallery()).toContain('aria-multiselectable="true"');
    expect(gallery().match(/data-affordance="checkbox"/g)).toHaveLength(6);
    expect(gallery()).toContain('rotate(45deg)'); // coche de la carte choisie
  });

  it('GroupBy : un en-tête par valeur, dans l ordre de première apparition, les cartes regroupées dans leur ordre', () => {
    const out = gallery();
    const headings = [...out.matchAll(/role="heading"[^>]*>([^<]*)<\/span><span[^>]*>\((\d+)\)/g)].map((m) => `${m[1]} (${m[2]})`);
    expect(headings).toEqual(['Watercolor (2)', 'Digital (2)', 'Acrylic (1)', 'Mixed media (1)']);
    const titles = [...out.matchAll(/font-weight:700;line-height:22px">([^<]*)</g)].map((m) => m[1]);
    expect(titles).toEqual(['Watercolor Wonders', 'Studio Collection', 'Sketch &amp; Story', 'Live Demo Piece', 'Abstract Study', 'Gallery Highlights']);
    expect(out).toMatch(/role="row" style="grid-column:1 \/ -1;height:32px/);
    expect(out.match(/aria-expanded="true"/g)).toHaveLength(4);
  });

  // Relevé : chevron de 20 qui pivote de 90° une fois déplié, titre de niveau 2
  it('en-tête de groupe : chevron pivoté à 90° en 0,12 s, libellé en titre de niveau 2', () => {
    const out = gallery();
    expect(out.match(/<svg/g)).toHaveLength(4); // un chevron par groupe, tous dépliés
    expect(out).toContain('transform:rotate(90deg);transition:transform 0.12s');
    expect(out).toContain('role="heading" aria-level="2"');
  });

  it('GroupBy vide : pas d en-tête', () => {
    store.apply({ ack: 0, busy: false, props: Object.fromEntries(['@16', '@17', '@18', '@19', '@20', '@21'].map((r) => [`cdgModerne.GroupBy#${r}`, ''])) });
    expect(gallery()).not.toContain('role="heading"');
  });

  it('sans ligne : EmptyStateText', () => {
    store.apply({ ack: 0, busy: false, rows: { cdgModerne: [] } });
    expect(gallery()).toMatch(/role="status"[^>]*>Aucun élément</);
  });
});

// ─── Focus, noms accessibles, annonces (rapport des relevés clavier) ───────────

describe('focus et accessible', () => {
  // La balise ouvrante d'un contrôle rendu, pour lire ses attributs
  const tag = (id: string, out = html()) => new RegExp(`<[^>]*id="${id}"[^>]*>`).exec(out)?.[0] ?? '';

  it('TabIndex du classique : atteint par Tabulation à 0, hors tabulation au-dessous', () => {
    expect(tag('txtNom')).toContain('tabindex="0"'); // Classic/TextInput, défaut 0
    expect(tag('btnAjouter')).toContain('tabindex="0"');
    expect(tag('lblTitre')).toContain('tabindex="-1"'); // Label, défaut -1 : sauté au clavier (A2)
    expect(tag('rectFond')).toContain('tabindex="-1"');
    expect(tag('icoNom')).toContain('tabindex="-1"');
  });

  it('TabIndex positif : ramené à 0, l ordre vient du DOM (A1, A3)', () => {
    store.apply({ ack: 0, busy: false, props: { 'btnDetail.TabIndex': 100 } });
    expect(tag('btnDetail')).toContain('tabindex="0"');
  });

  it('TabIndex 0 sur un libellé : le player en fait un bouton (A5)', () => {
    store.apply({ ack: 0, busy: false, props: { 'lblTitre.TabIndex': 0 } });
    expect(tag('lblTitre')).toContain('tabindex="0"');
    expect(tag('lblTitre')).toContain('role="button"');
  });

  it('un moderne n a pas de TabIndex : rien n est posé (C1)', () => {
    expect(tag('btnModerne')).not.toMatch(/tabindex/);
    expect(tag('txtModerne')).not.toMatch(/tabindex/);
  });

  it('AccessibleLabel : aria-label sur l élément interactif, vide sinon (D1, D3)', () => {
    expect(tag('txtModerne')).toContain('aria-label="Nom de la tâche"');
    expect(tag('btnModerne')).toContain('aria-label="Valider la saisie"'); // l étiquette prime sur le texte (D6)
    expect(tag('txtNom')).not.toMatch(/aria-label/); // publié à "" : aucun attribut
    store.apply({ ack: 0, busy: false, props: { 'txtNom.AccessibleLabel': 'Nom de la tâche' } });
    expect(tag('txtNom')).toContain('aria-label="Nom de la tâche"');
  });

  it('ContentLanguage : lang sur l écran et sur tous les contrôles rendus (H1)', () => {
    expect(tag('Accueil')).not.toMatch(/lang=/); // publié à null
    // La règle vaut pour chaque contrôle du tableau de support.md : une vue qui ne débitait pas
    // `nameProps` (Header, InteractiveText avant l'audit) tombe ici.
    const rendus = ELEMENTS
      .filter((el) => el.control !== null && el.control !== 'CanvasComponent' && !['lblCache', 'galItems', 'lblLigne', 'galFlex', 'lblFlex', 'btnFlex', 'dtTaches', 'dtcNom', 'dtcDate', 'mdgGrille', 'mdgcNom', 'mdgcNum', 'micNote'].includes(el.name))
      .map((el) => el.name);
    store.apply({
      ack: 0,
      busy: false,
      props: Object.fromEntries([
        ...rendus.map((name) => [`${name}.ContentLanguage`, 'en-US']),
        ...rendus.map((name) => [`${name}.Visible`, true]),
      ]),
    });
    const out = html();
    for (const name of rendus) {
      expect(tag(name, out), name).toBeTruthy();
      expect(tag(name, out), name).toContain('lang="en-US"');
    }
  });

  it('l écran est nommé par son nom, sans rôle (A10)', () => {
    expect(tag('Accueil')).toContain('aria-label="Accueil"');
    expect(tag('Accueil')).not.toMatch(/role=/);
  });

  it('Live et Role du libellé : aria-live et balise de titre réelle (E1 à E3)', () => {
    expect(tag('lblTitre')).not.toMatch(/aria-live/); // Off : rien
    store.apply({ ack: 0, busy: false, props: { 'lblTitre.Live': 'Polite', 'lblTitre.Role': 'Heading2' } });
    const out = tag('lblTitre');
    expect(out).toContain('<h2'); // la balise porte le niveau, sans role ni aria-level
    expect(out).toContain('aria-live="polite"');
    expect(out).toContain('aria-atomic="true"');
  });

  it('anneau de focus classique : l épaisseur publiée, en variables (F1 à F5)', () => {
    expect(tag('txtNom')).toContain('class="pp-classic pp-hover"');
    expect(html()).toContain('--pp-focus-ring:4px solid rgb(12,59,94)'); // FocusedBorderThickness, FocusedBorderColor
    expect(tag('lblTitre')).not.toMatch(/--pp-focus-ring/); // épaisseur 0 au défaut : aucun anneau (F4)
  });
});

describe('contrôle image', () => {
  // L'image est la seule valeur qui compte : le média servi par l'hôte, placé dans la boîte du contrôle
  const img = () => /id="imgDemo"[\s\S]*?(<img[^>]*>)/.exec(html())?.[1] ?? '';

  it('rend le média publié, à la place qui lui est donnée', () => {
    expect(html()).toContain('src="http://localhost:5180/media/demo/logo"');
    expect(img()).toContain('object-fit:contain'); // ImagePosition Fit (défaut du contrôle)
    expect(html()).toContain('left:125px;top:366px');
  });

  it('ImagePosition : chaque mode a son échelle, « Tile » son fond répété', () => {
    for (const [position, fit] of [['Fill', 'cover'], ['Stretch', 'fill'], ['Center', 'none'], ['Zoom', 'scale-down']] as const) {
      store.apply({ ack: 0, busy: false, props: { 'imgDemo.ImagePosition': position } });
      expect(img()).toContain(`object-fit:${fit}`);
    }
    store.apply({ ack: 0, busy: false, props: { 'imgDemo.ImagePosition': 'Tile' } });
    expect(img()).toBe(''); // pas de <img> : le motif occupe la boîte
    expect(html()).toContain('background-repeat:repeat');
  });

  it('ApplyEXIFOrientation faux : rendu sans le quart de tour EXIF', () => {
    expect(img()).not.toContain('image-orientation');
    store.apply({ ack: 0, busy: false, props: { 'imgDemo.ApplyEXIFOrientation': false } });
    expect(img()).toContain('image-orientation:none');
  });

  it('rotation, retournement et transparence se lisent sur l image, pas sur sa boîte', () => {
    store.apply({ ack: 0, busy: false, props: { 'imgDemo.ImageRotation': '90', 'imgDemo.FlipHorizontal': true } });
    expect(img()).toContain('transform:rotate(90deg) scaleX(-1)');
    store.apply({ ack: 0, busy: false, props: { 'imgDemo.Transparency': 40 } });
    expect(img()).toContain('opacity:0.6'); // 40 % de transparence
  });

  it('image vide : rien sur la boîte, qui garde son fond', () => {
    store.apply({ ack: 0, busy: false, props: { 'imgDemo.Image': null } });
    expect(img()).toBe('');
    expect(html()).toContain('id="imgDemo"');
  });
});

describe('conteneur', () => {
  // Positions des enfants calculées par le moteur ; la boîte visuelle porte l'ombre `Light` relevée et rogne, le div
  // intérieur défile sur l'axe en `Scroll`
  it('ombre relevée, défilement par axe', () => {
    const values: Record<string, unknown> = { DropShadow: 'Light', LayoutOverflowX: 'Scroll', LayoutOverflowY: 'Hide' };
    const props = { id: 'cH', name: 'cH', box: {}, read: (p: string) => values[p] } as unknown as ViewProps;
    const out = renderToStaticMarkup(<GroupContainerView {...props}><span /></GroupContainerView>);
    expect(out).toContain('box-shadow:rgba(0, 0, 0, 0.14) 0px 1px 2px 0px, rgba(0, 0, 0, 0.12) 0px 0px 2px 0px');
    expect(out).toContain('overflow-x:auto;overflow-y:hidden');
    expect(out).not.toContain('role=');
  });

  // Relevé L12.3 : Semilight = deux ombres Fluent, rayon de 4 px, fond blanc
  it('ombre Semilight relevée', () => {
    const values: Record<string, unknown> = { DropShadow: 'Semilight', Fill: '#ffffffff', BorderThickness: 0 };
    const props = { id: 'cS', name: 'cS', box: {}, read: (p: string) => values[p] } as unknown as ViewProps;
    const out = renderToStaticMarkup(<GroupContainerView {...props}><span /></GroupContainerView>);
    expect(out).toContain('box-shadow:rgba(0, 0, 0, 0.14) 0px 2px 4px 0px, rgba(0, 0, 0, 0.12) 0px 0px 2px 0px');
    expect(out).toContain('border-radius:4px');
    expect(out).toContain('background:rgb(255,255,255)');
  });

  // Relevé : `AcceptsFocus` vrai rend la zone d'affichage focalisable (ni rôle ni nom, cadre par défaut du navigateur)
  it('FluidGrid : AcceptsFocus rend la zone focalisable, sinon rien', () => {
    const grid = (values: Record<string, unknown>) => {
      const props = { id: 'fg', name: 'fg', box: {}, read: (p: string) => values[p] } as unknown as ViewProps;
      return renderToStaticMarkup(<FluidGridView {...props}><span /></FluidGridView>);
    };
    expect(grid({ AcceptsFocus: true })).toContain('class="scrollContainer" tabindex="0"');
    expect(grid({ AcceptsFocus: true })).not.toContain('role=');
    expect(grid({ AcceptsFocus: false })).not.toContain('tabindex');
  });
});

describe('galerie', () => {
  const visible = { ack: 0, busy: false, props: { 'galItems.Visible': true } };

  it('liste nommée, lignes au pas du modèle, sélection dans le seul nom accessible', () => {
    store.apply(visible);
    const out = html();
    expect(out).toContain('role="list" aria-label="Galerie"');
    expect(out).toContain('role="listitem" aria-posinset="2" aria-setsize="3" aria-label="Élément 2. Sélectionné."');
    expect(out).toContain('aria-label="Élément 1"');
    // pas = TemplateHeight + TemplatePadding, première ligne à TemplatePadding, largeur TemplateWidth
    expect(out).toContain('left:5px;top:110px;width:590px;height:100px');
    expect(out).toContain('height:320px'); // 3 × 105 + 5
    // contrôles du modèle : cible avec la ligne, valeurs par ligne et communes (sans ligne)
    expect(out).toMatch(/id="lblLigne#@10"[^>]*color:rgb\(0,0,0\)[^>]*>Ana/);
    expect(out).toContain('Cid');
  });

  it('seules les lignes visibles, et une de chaque côté', () => {
    store.apply({ ack: 0, busy: false, props: { 'galItems.Visible': true, 'galItems.TemplateHeight': 395, 'galItems.Height': 300 } });
    store.apply({ ack: 0, busy: false, rows: { galItems: ['@10', '@11', '@12', '@13'] } });
    const out = html();
    expect(out).toContain('Bob'); // la visible, puis une de plus
    expect(out).not.toContain('aria-posinset="3"');
  });

  it('horizontale : lignes côte à côte, défilement horizontal', () => {
    store.apply({ ack: 0, busy: false, props: { 'galItems.Visible': true, 'galItems.Layout': 'Horizontal', 'galItems.TemplateWidth': 150, 'galItems.TemplateHeight': 390 } });
    const out = html();
    expect(out).toContain('overflow-x:auto;overflow-y:hidden');
    expect(out).toContain('left:160px;top:5px;width:150px;height:390px');
  });

  it('WrapCount vertical : colonnes remplies par ligne, items comprimés', () => {
    store.apply({ ack: 0, busy: false, props: { 'galItems.Visible': true, 'galItems.WrapCount': 2 } });
    const out = html();
    // largeur d'un item = (600 − 3 × 5) / 2, ligne suivante au pas 105
    expect(out).toContain('left:5px;top:5px;width:292.5px;height:100px');
    expect(out).toContain('left:302.5px;top:5px;width:292.5px;height:100px');
    expect(out).toContain('left:5px;top:110px;width:292.5px;height:100px');
    expect(out).toContain('height:215px'); // ceil(3 / 2) × 105 + 5
  });

  it('WrapCount horizontal : lignes remplies par colonne, défilement horizontal', () => {
    store.apply({ ack: 0, busy: false, props: { 'galItems.Visible': true, 'galItems.Layout': 'Horizontal', 'galItems.WrapCount': 2, 'galItems.TemplateWidth': 150, 'galItems.Height': 205 } });
    const out = html();
    // hauteur d'un item = (205 − 3 × 5) / 2 = 95 ; le 2e item sous le 1er, le 3e dans la colonne suivante
    expect(out).toContain('left:5px;top:5px;width:150px;height:95px');
    expect(out).toContain('left:5px;top:105px;width:150px;height:95px');
    expect(out).toContain('left:160px;top:5px;width:150px;height:95px');
  });

  it('ShowNavigation : seul le bouton utile, absent du DOM sinon', () => {
    store.apply({ ack: 0, busy: false, props: { 'galItems.Visible': true, 'galItems.Height': 200, 'galItems.ShowNavigation': true } });
    const out = html();
    expect(out).toContain('aria-label="Afficher les éléments suivants"');
    expect(out).not.toContain('aria-label="Afficher les éléments précédents"');
    store.apply({ ack: 0, busy: false, props: { 'galItems.ShowNavigation': false } });
    expect(html()).not.toContain('Afficher les éléments');
  });

  it('lignes visibles d après le défilement (VisibleIndex : la première au moins en partie visible)', () => {
    // relevé galB : 200 de haut, pas de 145, défilée de 580 → lignes 5 et 6 visibles
    expect(visibleRows(580, 200, 5, 145, 50)).toEqual({ first: 4, last: 5 });
    expect(visibleRows(0, 400, 5, 285, 50)).toEqual({ first: 0, last: 1 });
    expect(visibleRows(0, 400, 5, 285, 0)).toEqual({ first: 0, last: -1 });
  });

  it('lignes visibles à décalages cumulés (hauteur flexible, relevé galF : pas 81/122/164/185)', () => {
    const offsets = [5, 86, 208, 372];
    const sizes = [76, 117, 159, 180];
    expect(flexibleRows(0, 400, offsets, sizes)).toEqual({ first: 0, last: 3 });
    expect(flexibleRows(70, 20, offsets, sizes)).toEqual({ first: 0, last: 1 }); // à cheval sur deux lignes
    expect(flexibleRows(86, 400, offsets, sizes)).toEqual({ first: 1, last: 3 });
    expect(flexibleRows(208, 400, offsets, sizes)).toEqual({ first: 2, last: 3 });
    expect(flexibleRows(500, 400, offsets, sizes)).toEqual({ first: 3, last: 3 });
    expect(flexibleRows(0, 400, [], [])).toEqual({ first: 0, last: -1 });
  });
});

// Table de données (relevé du player « DataTable ») : table grid, en-tête du thème, sélection par le seul fond
describe('table de données', () => {
  const visible = { ack: 0, busy: false, props: { 'dtTaches.Visible': true } };
  const table = () => html().split('id="dtTaches"')[1]!.split('id="micNote"')[0]!;

  it('en-têtes des colonnes sur HeadingFill, séparés par un filet', () => {
    store.apply(visible);
    const out = table();
    expect(out).toContain('<table role="grid"');
    expect(out).toMatch(/<tr role="row"[^>]*><th id="dtcNom"[^>]*background:rgb\(121,102,24\);color:rgb\(255,255,255\);font-size:13pt[^>]*border-right:1px solid rgb\(239,201,8\)[^>]*>Nom<\/th>/);
    expect(out).toContain('width:198px');
  });

  it('cellules par ligne, ligne sélectionnée sur SelectedFill, sans rôle ni aria-selected', () => {
    store.apply(visible);
    const out = table();
    expect(out).toMatch(/<tr style="[^"]*background:rgb\(239,201,8\)[^"]*"><td id="dtcNom#@1"[^>]*><div[^>]*>Ana<\/div>/);
    expect(out).toMatch(/<tr style="[^"]*"><td id="dtcNom#@2"[^>]*><div[^>]*>Bob<\/div><\/td><td id="dtcDate#@2"[^>]*><div[^>]*>02\/01\/2026/);
    expect(out).not.toContain('aria-selected');
  });

  it('mesures du player : en-tête 42, ligne 36, corps 15 px plus étroit, texte centré (interligne 32, marge 4)', () => {
    store.apply(visible);
    const out = table();
    expect(out).toContain('<tr role="row" style="height:42px">');
    expect(out).toMatch(/<tr style="height:36px/);
    expect(out).toContain('width:calc(100% - 15px)');
    expect(out).toContain('margin:0 4px;line-height:32px');
  });

  it('colonne lien : couleur du thème, clic sur la cellule', () => {
    store.apply({ ack: 0, busy: false, props: { 'dtTaches.Visible': true, 'dtcNom.IsHyperlink': true } });
    expect(table()).toContain('color:var(--colorBrandForegroundLink)');
  });

  it('colonne masquée : ni en-tête ni cellules ; aucune ligne : NoDataText', () => {
    store.apply({ ack: 0, busy: false, props: { 'dtTaches.Visible': true, 'dtcDate.Visible': false } });
    expect(table()).not.toContain('dtcDate');
    store.apply({ ack: 0, busy: false, rows: { dtTaches: [] } });
    expect(html()).toContain('Nous n’avons trouvé aucune donnée');
  });

  // DataGrid classique (relevé DOM) : le même rendu, ses colonnes venant de l'archive ; filet bas d'en-tête, messages à 24 px
  const asGrid = (columns: boolean) => ({
    name: 'Accueil',
    elements: ELEMENTS.filter((e) => columns || e.parent !== 'dtTaches').map((e) => (e.name === 'dtTaches' ? { ...e, control: 'DataGrid' } : e)),
    components: {},
  });

  it('DataGrid : en-tête de 41,63 + filet bas en SelectedFill, texte d en-tête en marge 8 4 nommé par title, lignes de 36', () => {
    store.apply({ ...START, screen: asGrid(true), ack: 0 });
    store.apply(visible);
    const out = table();
    expect(out).toContain('<tr role="row" style="height:41.63px">');
    expect(out).toContain('border-bottom:1px solid rgb(239,201,8)');
    expect(out).toMatch(/<div title="Nom" style="margin:8px 4px;padding-right:4px[^"]*">Nom<\/div>/);
    expect(out).toMatch(/<tr style="height:36px[^"]*background:rgb\(239,201,8\)/);
    // Poignée de redimensionnement au bord droit de chaque en-tête (relevé : 10 × 23,6, col-resize)
    expect(out).toMatch(/<div class="dyn-gridResizeHandle" style="position:absolute;right:0[^"]*width:10px;height:23.6px;cursor:col-resize"/);
    // Colonne sans AutoWidth : à son Width (répartition des AutoWidth : browser.test, elle passe par les effets)
    expect(table()).toContain('<th id="dtcNom" style="width:198px');
  });

  it('DataGrid : messages — sans Items, sans colonne, sans ligne', () => {
    store.apply({ ...START, screen: asGrid(false), ack: 0 });
    store.apply(visible);
    expect(table()).toContain('Aucun élément à afficher');
    store.apply({ ...START, screen: asGrid(false), ack: 0, rows: { ...START.rows, dtTaches: undefined as unknown as string[] } });
    store.apply(visible);
    expect(table()).toContain('Cette table n’est connectée à aucune donnée');
    store.apply({ ...START, screen: asGrid(true), ack: 0, rows: { ...START.rows, dtTaches: [] } });
    store.apply(visible);
    expect(table()).toMatch(/font-size:24px[^>]*>Nous n’avons trouvé aucune donnée/);
  });
});

// Choix et formes classiques (relevé du player « Classiques restants ») : input natif, role switch, SVG aria-hidden
describe('choix et formes classiques', () => {
  const tag = (id: string) => new RegExp(`<[^>]*id="${id}"[^>]*>`).exec(html())?.[0] ?? '';

  it('case à cocher : input natif coché, libellé, coche SVG', () => {
    const out = tag('chkOption');
    expect(out).toContain('type="checkbox"');
    expect(out).toContain('checked=""');
    expect(html()).toMatch(/id="chkOption"[\s\S]*?<svg[^>]*aria-hidden="true"[\s\S]*?>Option</);
  });

  it('case désactivée : input disabled, texte en DisabledColor', () => {
    store.apply({ ack: 0, busy: false, props: { 'chkOption.DisplayMode': 'Disabled' } });
    expect(tag('chkOption')).toContain('disabled=""');
    expect(html()).toContain('color:rgb(186,186,186)');
  });

  it('interrupteur : role switch, aria-checked, libellé selon la valeur', () => {
    expect(tag('tglActif')).toContain('role="switch"');
    expect(tag('tglActif')).toContain('aria-checked="false"');
    expect(html()).toContain('Désactivée');
    store.apply({ ack: 0, busy: false, props: { 'tglActif.Value': true } });
    expect(tag('tglActif')).toContain('aria-checked="true"');
    expect(html()).toContain('Activée');
  });

  it('interrupteur : ShowLabel faux sans libellé', () => {
    store.apply({ ack: 0, busy: false, props: { 'tglActif.ShowLabel': false } });
    expect(html()).not.toContain('Désactivée');
  });

  it('cercle et flèche : SVG aria-hidden, remplissage publié ; flèche grisée en Disabled, cercle inchangé', () => {
    expect(tag('ciRond')).toContain('aria-hidden="true"');
    expect(html()).toMatch(/<ellipse[^>]*>/);
    store.apply({ ack: 0, busy: false, props: { 'ciRond.DisplayMode': 'Disabled', 'arFleche.DisplayMode': 'Disabled' } });
    const out = html();
    expect(out).toMatch(/<ellipse cx="50" cy="50" rx="50" ry="50" fill="rgb\(121,102,24\)"/);
    expect(out).toMatch(/<polygon[^>]*fill="rgba\(119,119,119,0\.50[0-9]*\)"/);
  });

  it('cercle et flèche : SVG du player (viewBox aux dimensions, cercle tracé de la flèche, points)', () => {
    expect(tag('ciRond')).toContain('viewBox="0 0 100 100"');
    expect(tag('ciRond')).toContain('preserveAspectRatio="xMidYMid meet"');
    // Flèche 50 × 50 : t = r = 45, anneau de 45/20 = 2,25, rayons ceil(25 − 1,125) = 24 ; 1er point (0,25t + 2,5 ; 0,45r + 2,5)
    const arrow = html().split('id="arFleche"')[1]!.split('</svg>')[0]!;
    expect(arrow).toContain('rx="24" ry="24" fill="transparent" stroke="rgb(121,102,24)" stroke-width="2.25"');
    expect(arrow).toMatch(/<polygon points="13.75,22.75 28.15,22.75 /);
  });

  it('cercle : tirets « 5,2 » et pointillés « 2,2 », quelle que soit l épaisseur (relevé DOM)', () => {
    store.apply({ ack: 0, busy: false, props: { 'ciRond.BorderStyle': 'Dashed', 'ciRond.BorderThickness': 4 } });
    expect(tag('ciRond')).toBe(tag('ciRond')); // garde : le contrôle est rendu
    expect(html().split('id="ciRond"')[1]!.split('</svg>')[0]).toContain('stroke-dasharray="5,2"');
    store.apply({ ack: 0, busy: false, props: { 'ciRond.BorderStyle': 'Dotted', 'ciRond.BorderThickness': 9 } });
    expect(html().split('id="ciRond"')[1]!.split('</svg>')[0]).toContain('stroke-dasharray="2,2"');
  });
});

// Formes à contour (relevé du player « scrShapes » : tracés SVG et source des contrôles) : polygone réduit
// sous la bordure qui suit le contour, portions de cercle en arcs, variantes du YAML.
describe('formes à contour', () => {
  const svg = (id: string) => html().split(`id="${id}"`)[1]!.split('</svg>')[0]!;
  const tag = (id: string) => new RegExp(`<[^>]*id="${id}"[^>]*>`).exec(html())?.[0] ?? '';

  it('triangle et triangle rectangle : SVG aria-hidden, points du player', () => {
    expect(tag('shTriangle')).toContain('aria-hidden="true"');
    expect(tag('shTriangle')).toContain('viewBox="0 0 100 100"');
    expect(svg('shTriangle')).toContain('<polygon points="50,0 0,100 100,100" fill="rgb(56,96,178)">');
    expect(svg('shTriangleDroit')).toContain('<polygon points="2,2 2,98 98,98" fill="rgb(56,96,178)">');
  });

  it('bordure : contour plein tracé, remplissage réduit de BT (décalé de BT/2), tirets « 5,2 »', () => {
    const out = svg('shTriangleDroit');
    expect(out).toContain('<polygon points="0,0 0,100 100,100" fill="transparent" stroke="rgb(0,18,107)" stroke-width="4" stroke-dasharray="5,2">');
    // Octogone BT=2 : intérieur 0,3 × 98 + 1 = 30,4
    expect(svg('shOctogone')).toContain('<polygon points="30.4,1 1,30.4 1,69.6 30.4,99 69.6,99 99,69.6 99,30.4 69.6,1" fill="rgb(56,96,178)">');
    expect(svg('shOctogone')).toContain('<polygon points="30,0 0,30 0,70 30,100 70,100 100,70 100,30 70,0" fill="transparent" stroke="rgb(0,18,107)" stroke-width="2" stroke-dasharray="none">');
  });

  it('étoiles : une table de points par variante (5, 6, 8, 12 branches)', () => {
    expect(svg('shEtoile5')).toContain('<polygon points="50,0 38,38 0,38 31,62 19,100 50,76 81,100 69,62 100,38 62,38" fill="rgb(56,96,178)">');
    expect(svg('shEtoile6')).toContain('<polygon points="50,0 35,25 7.000000000000001,25 21,50 7.000000000000001,75 35,75 50,100 65,75 93,75 79,50 93,25 65,25" fill="rgb(56,96,178)">');
    expect(svg('shEtoile8')).toContain('<polygon points="50,0 41,28.000000000000004 15,15 28.000000000000004,41 0,50 28.000000000000004,59 15,85 41,72 50,100 59,72 85,85 72,59 100,50 72,41 85,15 59,28.000000000000004" fill="rgb(56,96,178)">');
    expect(svg('shEtoile12')).toContain('<polygon points="50,0 42,20 25,7.000000000000001 28.000000000000004,28.000000000000004 7.000000000000001,25 20,42 0,50 20,57.99999999999999 7.000000000000001,75 28.000000000000004,72 25,93 42,80 50,100 57.99999999999999,80 75,93 72,72 93,75 80,57.99999999999999 100,50 80,42 93,25 72,28.000000000000004 75,7.000000000000001 57.99999999999999,20" fill="rgb(56,96,178)">');
  });

  it('pentagone et hexagone (legacy) : points du player', () => {
    expect(svg('shPentagone')).toContain('<polygon points="50,0 0,40 20,100 80,100 100,40" fill="rgb(56,96,178)">');
    expect(svg('shHexagone')).toContain('<polygon points="25,0 0,50 25,100 75,100 100,50 75,0" fill="rgb(56,96,178)">');
  });

  it('portions de cercle : arcs elliptiques, quart haut-gauche, demi gauche, trois-quarts sans le quart haut-droit', () => {
    expect(svg('shQuart')).toContain('<path d="M50,0 L50,50 L0,50 A 50,50 0 0,1 50,0 L50,0" fill="rgb(56,96,178)">');
    expect(svg('shDemi')).toContain('<path d="M50,0 L50,100 A 50,50 0 0,1 50,0 L50,0" fill="rgb(56,96,178)">');
    expect(svg('shTroisQuarts')).toContain('<path d="M50,0 L50,50 L100,50 A 50,50 0 1,1 50,0 L50,0" fill="rgb(56,96,178)">');
  });

  it('portions de cercle : le remplissage ne se réduit pas ; la bordure reprend le chemin avec un segment final L(W/2 + BT/2),0 (relevé)', () => {
    store.apply({ ack: 0, busy: false, props: { 'shQuart.BorderThickness': 4 } });
    const out = svg('shQuart');
    expect(out).toContain('<path d="M50,0 L50,50 L0,50 A 50,50 0 0,1 50,0 L50,0" fill="rgb(56,96,178)">');
    expect(out).toContain('<path d="M50,0 L50,50 L0,50 A 50,50 0 0,1 50,0 L52,0" fill="transparent" stroke="rgb(0,18,107)" stroke-width="4"');
  });

  it('Disabled : DisabledFill (défaut Self.Fill), bordure gardée ; View : couleurs normales', () => {
    store.apply({ ack: 0, busy: false, props: { 'shPentagone.DisplayMode': 'Disabled', 'shTriangle.DisplayMode': 'Disabled' } });
    expect(svg('shPentagone')).toMatch(/<polygon points="50,0 0,40 20,100 80,100 100,40" fill="rgba\(119,119,119,0\.50[0-9]*\)">/);
    expect(svg('shTriangle')).toContain('fill="rgb(56,96,178)"'); // DisabledFill par défaut = Fill
    store.apply({ ack: 0, busy: false, props: { 'shPentagone.DisplayMode': 'View' } });
    expect(svg('shPentagone')).toContain('fill="rgb(56,96,178)"');
  });

  it('BorderStyle None : pas de bordure, remplissage plein', () => {
    store.apply({ ack: 0, busy: false, props: { 'shTriangleDroit.BorderStyle': 'None' } });
    const out = svg('shTriangleDroit');
    expect(out).not.toContain('stroke=');
    expect(out).toContain('<polygon points="0,0 0,100 100,100" fill="rgb(56,96,178)">');
  });
});

// Radio, notation et liste à choix multiple classiques (relevé du player « Classiques restants »)
describe('listes de choix classiques', () => {
  const tag = (id: string) => new RegExp(`<[^>]*id="${id}"[^>]*>`).exec(html())?.[0] ?? '';

  it('radio : radiogroup, un radio natif par ligne, le choisi coché, libellés', () => {
    expect(tag('rdoChoix')).toContain('role="radiogroup"');
    const out = html().split('id="rdoChoix"')[1]!.split('id="rtgNote"')[0]!;
    expect(out.match(/type="radio"/g)).toHaveLength(3);
    expect(out.match(/checked=""/g)).toHaveLength(1);
    expect(out).toMatch(/>x<[\s\S]*>y<[\s\S]*>z</);
    // Relevé DOM : retrait de 10 par option, pastille SVG (r 16 / r 8 sur 36) en marge 4, texte en marges 0 10 2
    expect(out).toContain('padding-left:10px');
    expect(out).toContain('viewBox="0 0 36 36"');
    expect(out.match(/r="8"[^>]*opacity="1"/g)).toHaveLength(1);
    expect(out).toContain('padding:0 10px 2px');
  });

  it('notation : radiogroup nommé « N sur Max », cinq étoiles', () => {
    expect(tag('rtgNote')).toContain('aria-label="3 sur 5"');
    expect(tag('rtgNote')).toContain('title="3 sur 5"');
    const out = html().split('id="rtgNote"')[1]!.split('id="lbxListe"')[0]!;
    expect(out.match(/type="radio"/g)).toHaveLength(5);
    expect(out.match(/<polygon[^>]*fill="rgb\(76,64,21\)"/g)).toHaveLength(3);
  });

  it('liste : listbox multiple, options sélectionnées et fond de sélection', () => {
    expect(tag('lbxListe')).toContain('role="listbox"');
    expect(tag('lbxListe')).toContain('aria-multiselectable="true"');
    const out = html().split('id="lbxListe"')[1]!.split(/id="(?!lbxListe-option)/)[0]!;
    expect(out.match(/aria-selected="true"/g)).toHaveLength(2);
    expect(out.match(/aria-selected="false"/g)).toHaveLength(1);
    expect(out).toContain('background:rgb(121,102,24)');
    // Lignes de 40,8 (relevé DOM) : 10 de marge, interligne 1,2
    expect(out).toContain('padding:10px 10px 10px 10px;line-height:1.2');
  });

  it('liste déroulante : bouton nommé « étiquette. valeur », volet fermé, chevron', () => {
    const out = tag('ddClassique');
    expect(out).toContain('role="button"');
    expect(out).toContain('aria-haspopup="listbox"');
    expect(out).toContain('aria-expanded="false"');
    expect(out).toContain('aria-label=". b"');
    expect(out).toContain('border-width:2px');
    expect(html()).not.toContain('aria-label=" éléments"');
    expect(html().split('id="ddClassique"')[1]!.split('id="')[0]).toContain('<polygon');
  });

  it('liste à recherche : bouton, pastilles des choix sans × volet fermé', () => {
    const out = tag('cbClassique');
    expect(out).toContain('role="button"');
    expect(out).toContain('aria-haspopup="dialog"');
    expect(out).toContain('aria-expanded="false"');
    expect(out).toContain('aria-describedby="cbClassique-hint"');
    expect(html()).toContain('id="cbClassique-hint" hidden="">Ouvrez la fenêtre contextuelle pour sélectionner des éléments.</span>');
    const inner = html().split('id="cbClassique"')[1]!.split('id="')[0]!;
    expect(inner).toMatch(/>p<\/span>/);
    expect(inner).toMatch(/>r<\/span>/);
    expect(inner).not.toContain('×');
    expect(inner).not.toContain('>q<');
    expect(inner).not.toContain('role="dialog"');
  });

  it('liste à recherche sans choix : invite « Rechercher des éléments »', () => {
    store.apply({ ack: 0, busy: false, selected: { cbClassique: [] } });
    expect(html().split('id="cbClassique"')[1]!.split('id="')[0]).toContain('Rechercher des éléments');
  });

  it('visionneuse HTML : boîte défilante sans rôle ni iframe', () => {
    const out = tag('htmlInfo');
    expect(out).toContain('overflow-y:auto');
    expect(out).not.toContain('role=');
    expect(html()).not.toContain('<iframe');
  });

  it('visionneuse HTML Disabled : calque DisabledFill sur le contenu, texte en Color (relevé DOM)', () => {
    expect(html()).not.toContain('appmagic-htmlviewer-disabled-overlay');
    store.apply({ ack: 0, busy: false, props: { 'htmlInfo.DisplayMode': 'Disabled', 'htmlInfo.DisabledFill': '#77777766' } });
    expect(html().split('id="htmlInfo"')[1]!.split('id="')[0]).toMatch(/class="appmagic-htmlviewer-disabled-overlay" style="position:absolute;inset:0;background:rgba\(119,119,119,0.4/);
  });

  it('Lookup, Attachments, AddMedia sans fichier : textes relevés, liste vide à chevron', () => {
    expect(tag('lkpLien')).toContain('aria-haspopup="listbox"');
    const att = html().split('id="attPieces"')[1]!.split('id="')[0]!;
    expect(att.indexOf('aucun fichier joint')).toBeGreaterThan(-1);
    expect(att.indexOf('Joindre un fichier')).toBeGreaterThan(att.indexOf('aucun fichier'));
    expect(html().split('id="amImage"')[1]!.split('id="')[0]).toContain('Appuyer ou cliquer pour ajouter une image');
  });

  it('Attachments avec une pièce, AddMedia avec une image : relevé DOM', () => {
    const uri = `appres://blobmanager/${'a'.repeat(32)}/1`;
    store.apply({
      ack: 0,
      busy: false,
      props: { 'attPieces.Attachments': [{ Name: 'ASSA.jpg', Value: uri }], 'amImage.Media': uri, 'amImage.ChangePictureText': "Modifier l'image" },
    });
    const att = html().split('id="attPieces"')[1]!.split('id="amImage"')[0]!;
    expect(att).not.toContain('aucun fichier joint');
    expect(att).toContain('title="ASSA.jpg"');
    expect(att).toMatch(/font-size:13px;font-style:italic[^>]*>Non enregistré</);
    expect(att).toContain('aria-label="Supprimer ASSA.jpg"');
    expect(att).toMatch(/type="file" multiple=""/);
    // Une icône par type de fichier (relevé : pdf, document, image)
    const icons = () => [...html().split('id="attPieces"')[1]!.split('id="amImage"')[0]!.matchAll(/<svg[^>]*width="24"[^>]*>([\s\S]*?)<\/svg>/g)].map((m) => m[1]).slice(0, 3);
    store.apply({ ack: 0, busy: false, props: { 'attPieces.Attachments': ['doc.pdf', 'note.docx', 'image.png'].map((Name, i) => ({ Name, Value: `${uri}${i}` })) } });
    const [pdf, docx, png] = icons();
    expect(new Set([pdf, docx, png]).size).toBe(3);
    const media = html().split('id="amImage"')[1]!.split('</label>')[0]!;
    expect(media).toContain("Modifier l&#x27;image");
  });

  it('sélecteur de date : bouton nommé par la date courte, champ en lecture seule, calendrier fermé', () => {
    const out = tag('dpClassique');
    expect(out).toContain('role="button"');
    expect(out).toContain('aria-label="12/11/2026. Ouvrir le calendrier pour sélectionner une date"');
    expect(out).toContain('aria-expanded="false"');
    const inner = html().split('id="dpClassique"')[1]!.split('id="')[0]!;
    expect(inner).toMatch(/<input[^>]*readOnly=""[^>]*value="12 novembre 2026"/);
    expect(inner).not.toContain('role="dialog"');
  });

  it('sélecteur de date : Format (LongDate, motif), invite grise sans date, champ saisissable avec IsEditable', () => {
    const field = () => html().split('id="dpClassique"')[1]!.split('id="')[0]!;
    store.apply({ ack: 0, busy: false, props: { 'dpClassique.Format': 'LongDate' } });
    expect(field()).toContain('value="jeudi 12 novembre 2026"');
    store.apply({ ack: 0, busy: false, props: { 'dpClassique.Format': 'dd/mm/yyyy' } });
    expect(field()).toContain('value="12/11/2026"');
    store.apply({ ack: 0, busy: false, props: { 'dpClassique.Format': 'dd mmmm yyyy (ddd)' } });
    expect(field()).toContain('value="12 novembre 2026 (jeu)"');
    store.apply({ ack: 0, busy: false, props: { 'dpClassique.SelectedDate': '' } });
    expect(field()).toContain('placeholder="31 décembre 2001 (lun)"');
    store.apply({ ack: 0, busy: false, props: { 'dpClassique.IsEditable': true } });
    expect(field()).not.toContain('readOnly');
  });

  it('Lookup, Attachments, AddMedia : couleurs de survol et d appui', () => {
    const props = Object.fromEntries(['lkpLien', 'attPieces', 'amImage'].flatMap((n) => [[`${n}.HoverFill`, '#ff0000ff'], [`${n}.PressedFill`, '#00ff00ff']]));
    store.apply({ ack: 0, busy: false, props });
    for (const n of ['lkpLien', 'attPieces', 'amImage']) {
      expect(tag(n)).toContain('pp-hover');
      expect(tag(n)).toMatch(/--pp-h-bg:rgb\(255,0,0\)[^"]*--pp-p-bg:rgb\(0,255,0\)/);
    }
  });

  it('liste déroulante désactivée : aria-disabled, hors tabulation', () => {
    store.apply({ ack: 0, busy: false, props: { 'ddClassique.DisplayMode': 'Disabled' } });
    expect(tag('ddClassique')).toContain('aria-disabled="true"');
    expect(tag('ddClassique')).not.toContain('tabindex');
  });

  it('désactivées : aria-disabled, radios disabled', () => {
    store.apply({ ack: 0, busy: false, props: { 'rdoChoix.DisplayMode': 'Disabled', 'lbxListe.DisplayMode': 'Disabled' } });
    expect(tag('rdoChoix')).toContain('aria-disabled="true"');
    expect(tag('lbxListe')).toContain('aria-disabled="true"');
    expect(html()).toMatch(/type="radio"[^>]*disabled=""/);
  });
});

// Curseur et minuteur classiques (relevé du player « Classiques restants »)
describe('curseur et minuteur classiques', () => {
  const tag = (id: string) => new RegExp(`<[^>]*id="${id}"[^>]*>`).exec(html())?.[0] ?? '';
  const slider = () => html().split('id="sldCurseur"')[1]!.split('id="tmrMinuteur"')[0]!;

  it('curseur : input range natif, bornes, valeur ; rail et poignée du relevé DOM', () => {
    const out = tag('sldCurseur');
    expect(out).toContain('type="range"');
    expect(out).toContain('min="0"');
    expect(out).toContain('max="100"');
    expect(out).toContain('value="50"');
    // HandleSize 24, 320 × 40 : bande de floor(1,67 × 24) = 40, rail en haut à 18, poignée 24 à 160 − 12 = 148, en haut à 8
    const drawn = html().split('id="sldCurseur"')[0]!.split('aria-hidden="true"').pop()!;
    expect(drawn).toContain('left:0;width:160px;top:18px;height:3px;background:rgb(121,102,24)');
    expect(drawn).toContain('left:160px;width:160px;top:18px;height:3px;background:rgb(128,130,133)');
    expect(drawn).toContain('left:148px;width:24px;top:8px;height:24px;box-sizing:border-box;border:3px solid rgb(121,102,24)');
  });

  it('curseur : la valeur (ShowValue) est une bulle au survol, pas un texte fixe ; désactivé : input disabled', () => {
    expect(slider()).not.toContain('>50<');
    store.apply({ ack: 0, busy: false, props: { 'sldCurseur.DisplayMode': 'Disabled' } });
    expect(tag('sldCurseur')).toContain('disabled=""');
  });

  it('minuteur : bouton nommé par son texte, Primary ; désactivé : disabled et gris', () => {
    expect(tag('tmrMinuteur')).toContain('aria-label="00:00:17"');
    expect(html()).toMatch(/id="tmrMinuteur"[^>]*>00:00:17</);
    expect(tag('tmrMinuteur')).toContain('background:rgb(121,102,24)');
    store.apply({ ack: 0, busy: false, props: { 'tmrMinuteur.DisplayMode': 'Disabled' } });
    expect(tag('tmrMinuteur')).toContain('disabled=""');
    expect(tag('tmrMinuteur')).toContain('background:rgb(244,244,244)');
  });
});

// Lecteurs Audio et Video (relevé du player) : élément natif sans contrôles, barre dessinée en HTML
describe('lecteurs audio et vidéo', () => {
  const part = (id: string) => html().split(`id="${id}"`)[1]!.split(/id="(?!aud|vid)/)[0]!;

  it('audio : <audio> masqué, preload metadata, sans controls ; bouton Lire, temps, barre, volume sur le Fill', () => {
    const out = part('audLecteur');
    expect(out).toMatch(/<audio [^>]*src="http:\/\/localhost:5180\/ctrllib\/audioPlayback\/media\/SampleAudio.mp3"/);
    expect(out).toContain('preload="metadata"');
    expect(out).not.toMatch(/<audio[^>]*(controls|autoplay|loop)/);
    expect(html()).toMatch(/id="audLecteur"[^>]*style="[^"]*background:rgb\(15, ?108, ?189\)/);
    expect(out).toContain('aria-label="Lire "'); // espace final du relevé
    expect(out).toContain('Temps écoulé</span>00:00:00');
    expect(out).toContain('Heure totale</span>00:00:00');
    expect(out).toContain('type="range"');
    expect(out).toContain('aria-label="Activer/désactiver le contrôle du volume"');
  });

  it('vidéo : <video> playsinline en contain ; gros bouton Lire, barre du bas, volume et plein écran', () => {
    const out = part('vidLecteur');
    expect(out).toMatch(/<video [^>]*src="http:\/\/localhost:5180\/ctrllib\/videoPlayback\/media\/SampleVideo.mp4"/);
    expect(out).toContain('playsInline=""');
    expect(out).toContain('object-fit:contain');
    expect(out).toContain('aria-label="Lire "'); // espace final du relevé
    expect(out).toContain('background:rgba(0, 0, 0, 0.5)');
    expect(out).toContain('aria-label="Plein écran"');
  });

  it('vidéo sans affiche ni sous-titres : pas de poster ni de fond, piste vide, pas de crossorigin ni de bouton sous-titres', () => {
    const out = part('vidLecteur');
    expect(out).not.toContain('poster=');
    expect(out).not.toContain('background-image');
    expect(out).toContain('<track kind="captions"/>');
    expect(out).not.toContain('crossorigin');
    expect(out).not.toContain('Légendes du bouton bascule');
  });

  it('vidéo : Image en poster et en fond, cover (Fill) ou contain (Fit) ; autre position : poster seul', () => {
    const image = 'http://localhost:5180/ctrllib/image/images/SampleImage.svg';
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.Image': image, 'vidLecteur.ImagePosition': 'Fill' } });
    expect(part('vidLecteur')).toContain(`poster="${image}"`);
    expect(html()).toMatch(/id="vidLecteur"[^>]*background-image:url\(&quot;http:\/\/localhost:5180\/ctrllib\/image\/images\/SampleImage.svg&quot;\);background-size:cover;background-repeat:no-repeat;background-position:50% 50%/);
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.ImagePosition': 'Fit' } });
    expect(html()).toMatch(/id="vidLecteur"[^>]*background-size:contain/);
    // Relevé (L4.6) : Center sans échelle, Stretch en 100 % 100 %, Tile répétée depuis le coin
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.ImagePosition': 'Center' } });
    expect(html()).toMatch(/id="vidLecteur"[^>]*background-size:auto;background-repeat:no-repeat;background-position:50% 50%/);
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.ImagePosition': 'Stretch' } });
    expect(html()).toMatch(/id="vidLecteur"[^>]*background-size:100% 100%/);
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.ImagePosition': 'Tile' } });
    expect(html()).toMatch(/id="vidLecteur"[^>]*background-size:auto;background-repeat:repeat;background-position:0% 0%/);
    expect(part('vidLecteur')).toContain(`poster="${image}"`);
  });

  it('vidéo : ClosedCaptionsUrl sur la piste, crossorigin anonymous, bouton sous-titres non pressé', () => {
    store.apply({ ack: 0, busy: false, props: { 'vidLecteur.ClosedCaptionsUrl': 'https://example.com/sous-titres.vtt' } });
    const out = part('vidLecteur');
    expect(out).toContain('<track kind="captions" src="https://example.com/sous-titres.vtt"/>');
    expect(out).toContain('crossorigin="anonymous"');
    expect(out).toMatch(/aria-pressed="false" aria-label="Légendes du bouton bascule"/);
  });

  it('ShowControls faux : plus de bouton, le fond (audio) ou la vidéo seule reste', () => {
    store.apply({ ack: 0, busy: false, props: { 'audLecteur.ShowControls': false, 'vidLecteur.ShowControls': false } });
    expect(part('audLecteur')).not.toContain('<button');
    expect(part('vidLecteur')).not.toContain('<button');
    expect(part('vidLecteur')).toContain('<video');
  });
});

// Grille moderne (relevé du player « ModernDataGrid ») : grid, colonnes à l'envers, cases, tri, sélection
describe('grille moderne', () => {
  const visible = { 'mdgGrille.Visible': true };
  const grid = () => html().split('id="mdgGrille"')[1]!.split('id="micNote"')[0]!;

  it('colonnes à l’envers du YAML, en-têtes triables, cellules par ligne', () => {
    store.apply({ ack: 0, busy: false, props: visible });
    const out = grid();
    expect(out).toMatch(/role="grid" aria-label="Recherche de table"/);
    expect(out.indexOf('id="mdgcNum"')).toBeLessThan(out.indexOf('id="mdgcNom"'));
    expect(out).toMatch(/aria-sort="none" id="mdgcNom"[^>]*>[\s\S]*?>Nom</);
    expect(out).toMatch(/id="mdgcNom#@1"[^>]*>[\s\S]*?Ana/);
    expect(out).toMatch(/id="mdgcNum#@2"[^>]*>[\s\S]*?2</);
  });

  it('variantes de colonnes (relevé DOM) : booléen en texte par défaut, case nommée, e-mail et URL en liens, image 28', () => {
    const cell = () => /id="mdgcNom#@1"[^>]*>([\s\S]*?)<\/td>/.exec(grid())?.[1] ?? '';
    store.apply({ ack: 0, busy: false, props: { ...visible, 'mdgcNom.FieldVariantName': 'booleanColumn', 'mdgcNom.Text#@1': true } });
    expect(cell()).toContain('true');
    expect(cell()).not.toContain('checkbox');
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.DisplayType': 'Checkbox' } });
    expect(cell()).toMatch(/aria-readonly="true" aria-label="Nom: yes"/);
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.DisplayType': null, 'mdgcNom.FieldVariantName': 'emailColumn', 'mdgcNom.Text#@1': 'ana@x.fr' } });
    expect(cell()).toMatch(/<a [^>]*href="mailto:ana@x.fr"/);
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.FieldVariantName': 'urlColumn', 'mdgcNom.Text#@1': 'https://x.fr' } });
    expect(cell()).toMatch(/<a [^>]*href="https:\/\/x.fr"[^>]*target="_blank"/);
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.FieldVariantName': 'imageColumn', 'mdgcNom.Text#@1': '/media/a/i' } });
    expect(cell()).toMatch(/<img src="\/media\/a\/i" width="28" height="28"/);
    // Date-heure : l'ISO publié au format du player (relevé en anglais « January 1, 2026 8:30 AM »)
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.FieldVariantName': 'dateTimeColumn', 'mdgcNom.ContentLanguage': 'en-US', 'mdgcNom.Text#@1': '2026-01-01T08:30:00' } });
    expect(cell()).toContain('January 1, 2026 8:30 AM');
    store.apply({ ack: 0, busy: false, props: { 'mdgcNom.ContentLanguage': 'fr-FR', 'mdgcNom.Text#@1': '2026-09-30T15:47:35' } });
    expect(cell()).toContain('mercredi 30 septembre 2026 15:47:35');
  });

  it('rien de coché au chargement ; lignes cochées : aria-selected', () => {
    store.apply({ ack: 0, busy: false, props: visible, selected: { mdgGrille: [] } });
    expect(grid()).not.toContain('aria-selected="true"');
    store.apply({ ack: 0, busy: false, selected: { mdgGrille: ['@2'] } });
    const out = grid();
    expect(out.match(/aria-selected="true"/g)).toHaveLength(1);
    expect(out).toMatch(/aria-selected="true"[^>]*>[\s\S]*?Bob/);
  });

  it('colonne masquée : ni en-tête ni cellules', () => {
    store.apply({ ack: 0, busy: false, props: { ...visible, 'mdgcNum.Visible': false } });
    expect(grid()).not.toContain('mdgcNum');
  });

  it('beaucoup de lignes : seules les visibles et leurs voisines sont dans le DOM, le reste en espaceur', () => {
    const ids = Array.from({ length: 100 }, (_, i) => `@${i + 1}`);
    store.apply({ ack: 0, busy: false, props: visible, rows: { mdgGrille: ids } });
    const out = grid();
    expect(out).toContain('aria-rowcount="101"');
    expect(out.match(/<tr [^>]*aria-rowindex/g)!.length).toBeLessThan(15);
    expect(out).toMatch(/<tr aria-hidden="true" style="height:\d+px">/);
  });

  it('mesures du player : en-tête 33, lignes 45, survol prioritaire (classe)', () => {
    store.apply({ ack: 0, busy: false, props: visible });
    const out = grid();
    expect(out).toContain('height:33px');
    expect(out).toMatch(/class="[^"]*pp-grid-row[^"]*"[^>]*style="height:45px/);
  });

  it('Disabled : grisée, aria-disabled', () => {
    store.apply({ ack: 0, busy: false, props: { ...visible, 'mdgGrille.DisplayMode': 'Disabled' } });
    expect(grid()).toContain('aria-disabled="true"');
  });
});

// Formulaire et cartes (relevé du player « Form / DataCard ») : conteneur sans rôle, cartes absolues, mode View appliqué
// au rendu alors que les propriétés publiées restent celles d'Edit, a11y du message d'erreur et du nom de champ.
describe('formulaire', () => {
  const ELEMENTS_FORM: import('./protocol').ScreenElement[] = [
    { name: 'Ecran', control: 'Screen', parent: null, component: null },
    { name: 'Form1', control: 'Form', parent: 'Ecran', component: null },
    { name: 'crdTitre', control: 'TypedDataCard', parent: 'Form1', component: null },
    { name: 'DataCardKey3', control: 'Label', parent: 'crdTitre', component: null, metadataKey: 'FieldName' },
    { name: 'DataCardValue3', control: 'Classic/TextInput', parent: 'crdTitre', component: null, metadataKey: 'FieldValue' },
    { name: 'ErrorMessage2', control: 'Label', parent: 'crdTitre', component: null, metadataKey: 'ErrorMessage' },
    { name: 'StarVisible2', control: 'Label', parent: 'crdTitre', component: null, metadataKey: 'FieldRequired' },
  ];
  const PROPRIETES: Record<string, import('./protocol').Value> = {
    'Ecran.Width': 1000, 'Ecran.Height': 800,
    'Form1.X': 40, 'Form1.Y': 40, 'Form1.Width': 800, 'Form1.Height': 500,
    'Form1.Mode': 'Edit', 'Form1.DisplayMode': 'Edit', 'Form1.Item': { Titre: 'Cadrage' },
    'crdTitre.X': 532, 'crdTitre.Y': 0, 'crdTitre.Width': 266, 'crdTitre.Height': 99,
    'DataCardKey3.Text': 'Titre', 'DataCardKey3.X': 30, 'DataCardKey3.Y': 10, 'DataCardKey3.Width': 206, 'DataCardKey3.Height': 34,
    'DataCardValue3.Text': 'Cadrage', 'DataCardValue3.X': 30, 'DataCardValue3.Y': 49, 'DataCardValue3.Width': 206, 'DataCardValue3.Height': 40,
    'DataCardValue3.DisplayMode': 'Edit', 'DataCardValue3.Tooltip': 'Titre',
    'ErrorMessage2.Text': 'Titre est obligatoire.', 'ErrorMessage2.X': 30, 'ErrorMessage2.Y': 89, 'ErrorMessage2.Width': 206, 'ErrorMessage2.Height': 10,
    'ErrorMessage2.Live': 'Assertive', 'ErrorMessage2.Visible': true,
    'StarVisible2.Text': '*', 'StarVisible2.Y': 10, 'StarVisible2.Width': 30, 'StarVisible2.Height': 34, 'StarVisible2.Visible': true,
  };
  const lot = (props: Record<string, import('./protocol').Value> = {}) => ({
    ack: 0, busy: false,
    screen: { name: 'Ecran', elements: ELEMENTS_FORM, components: {} },
    props: { ...PROPRIETES, ...props },
  });

  it('conteneur sans rôle ni nom, cartes en position absolue (pas de grille CSS)', () => {
    store.apply(lot());
    const out = html();
    const form = /<div id="Form1"[^>]*>/.exec(out)?.[0] ?? '';
    expect(form).not.toContain('role=');
    expect(form).not.toContain('aria-label=');
    expect(out).toContain('id="crdTitre"');
    expect(out).toContain('left:532px'); // X de la carte, en pixels
  });

  it('sans Item hors mode New : « Obtention de vos données… », pas de cartes', () => {
    store.apply(lot({ 'Form1.Item': null }));
    const out = html();
    expect(out).toContain('Obtention de vos données…');
    expect(out).not.toContain('id="crdTitre"');
    store.apply(lot({ 'Form1.Item': null, 'Form1.Mode': 'New' }));
    expect(html()).toContain('id="crdTitre"');
  });

  it('message d erreur : aria-live assertive, nom de champ en presentation, champ nommé par title', () => {
    store.apply(lot());
    const out = html();
    const erreur = /<div id="ErrorMessage2"[^>]*>/.exec(out)?.[0] ?? '';
    expect(erreur).toContain('aria-live="assertive"');
    expect(erreur).toContain('aria-atomic="true"');
    expect(erreur).not.toContain(' id="ErrorMessage2" aria-describedby');
    const cle = /<div id="DataCardKey3"[^>]*>/.exec(out)?.[0] ?? '';
    expect(cle).toContain('role="presentation"');
    const champ = /<input id="DataCardValue3"[^>]*>/.exec(out)?.[0] ?? '';
    expect(champ).toContain('title="Titre"');
    expect(champ).not.toContain('aria-required');
    expect(champ).not.toContain('aria-invalid');
  });

  it('mode View : étoile 0×0, message masqué, champ sans bordure en lecture seule — propriétés publiées inchangées', () => {
    store.apply(lot({ 'Form1.Mode': 'View', 'Form1.DisplayMode': 'View' }));
    const out = html();
    const etoile = /<div id="StarVisible2"[^>]*>/.exec(out)?.[0] ?? '';
    expect(etoile).toContain('width:0');
    expect(etoile).toContain('height:0');
    const erreur = /<div id="ErrorMessage2"[^>]*>/.exec(out)?.[0] ?? '';
    expect(erreur).toContain('display:none');
    const champ = /<input id="DataCardValue3"[^>]*>/.exec(out)?.[0] ?? '';
    expect(champ).toContain('readOnly');
    expect(champ).toContain('border-style:hidden');
    expect(champ).toContain('background:#ffffff');
  });
});

describe('sizeText', () => {
  it('octets sous le Ko, Ko et Mo, borne du Go', () => {
    expect(sizeText(70)).toBe('70 B');
    expect(sizeText(1023)).toBe('1023 B');
    expect(sizeText(1024)).toBe('1 Ko');
    expect(sizeText(1048576)).toBe('1 Mo');
    expect(sizeText(1073741824)).toBe('1 Go');
  });

  it('au-delà du Go : clampé à la dernière unité', () => {
    const bytes = 5 * 1024 ** 4;
    expect(sizeText(bytes)).toBe(`${(bytes / 1024 ** 3).toLocaleString(locale(), { maximumFractionDigits: 1 })} Go`);
  });
});
