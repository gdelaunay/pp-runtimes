import { describe, expect, it, vi } from 'vitest';
import type { Batch } from './protocol';
import { Store } from './store';

const SCREEN = {
  name: 'Accueil',
  elements: [
    { name: 'Accueil', control: 'Screen', parent: null, component: null },
    { name: 'txtNom', control: 'Classic/TextInput', parent: 'Accueil', component: null },
  ],
  components: {},
};

const apply = (store: Store, batch: Batch) => store.apply(batch);

describe('bandeaux de Notify', () => {
  it('empile un bandeau par appel, retiré après son délai ou à la fermeture', () => {
    vi.useFakeTimers();
    try {
      const store = new Store();
      store.addNotice('un', 'Information', 10000);
      const deux = store.addNotice('deux', 'Error', 0);
      store.addNotice('un', 'Information', 2000);
      expect(store.getStatus().notices.map((n) => n.text)).toEqual(['un', 'deux', 'un']);
      vi.advanceTimersByTime(2000);
      expect(store.getStatus().notices.map((n) => n.text)).toEqual(['un', 'deux']);
      vi.advanceTimersByTime(8000);
      expect(store.getStatus().notices.map((n) => n.text)).toEqual(['deux']);
      vi.advanceTimersByTime(60000);
      store.dismissNotice(deux);
      expect(store.getStatus().notices).toEqual([]);
      // Un lot du runtime ne les touche pas
      store.addNotice('trois', 'Success', 0);
      apply(store, { ack: 1, busy: false });
      expect(store.getStatus().notices).toHaveLength(1);
    } finally {
      vi.useRealTimers();
    }
  });

  // Bandeaux intégrés du player (MR, ReadNFC, ShowHostInfo) : une fois par session, le bandeau fermé ne revient pas (relevé)
  it('bandeau « once » : pas de doublon affiché, et fermé il ne revient pas de la session', () => {
    const store = new Store();
    const id = store.addNotice('texte', 'Warning', 0, true);
    expect(id).toBeGreaterThan(0);
    expect(store.addNotice('texte', 'Warning', 0, true)).toBe(0); // déjà affiché
    expect(store.getStatus().notices).toHaveLength(1);
    store.dismissNotice(id);
    expect(store.addNotice('texte', 'Warning', 0, true)).toBe(0); // fermé : ne revient pas
    expect(store.getStatus().notices).toEqual([]);
    // Un autre texte passe ; un Notify ordinaire (sans once) n'est pas dédoublonné
    expect(store.addNotice('autre', 'Warning', 0, true)).toBeGreaterThan(0);
    store.addNotice('texte', 'Warning', 0);
    expect(store.getStatus().notices.map((n) => n.text)).toEqual(['autre', 'texte']);
  });
});

describe('store miroir', () => {
  it('applique un lot en une fois', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'Nouvelle' } });
    const snap = store.getStatus();
    expect(snap.screen?.name).toBe('Accueil');
    expect(store.get('txtNom.Text')).toBe('Nouvelle');
    expect(snap.ack).toBe(0);
  });

  it('fusionne les valeurs d un événement', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'Nouvelle', 'lbl.Text': 'a' } });
    apply(store, { ack: 2, busy: false, props: { 'lbl.Text': 'b' } });
    const snap = store.getStatus();
    expect(store.get('lbl.Text')).toBe('b');
    expect(store.get('txtNom.Text')).toBe('Nouvelle');
    expect(snap.ack).toBe(2);
  });

  it('nouvel écran : les valeurs de l écran précédent ne comptent plus', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'Nouvelle' } });
    apply(store, {
      ack: 0,
      busy: false,
      rows: { galItems: ['@1'] },
      selected: { galItems: ['@1'] },
    });
    apply(store, {
      ack: 3,
      busy: false,
      screen: { ...SCREEN, name: 'Detail', elements: [{ ...SCREEN.elements[0] as (typeof SCREEN.elements)[0], name: 'Detail' }] },
      props: { 'Detail.Fill': null },
    });
    const snap = store.getStatus();
    expect(snap.screen?.name).toBe('Detail');
    expect(store.get('txtNom.Text')).toBeUndefined();
    expect(store.rowsOf('galItems')).toBeUndefined();
    expect(store.selectedOf('galItems')).toBeUndefined();
  });

  it('texts : texte par ligne des listes (ItemDisplayText), mis à jour et vidé au changement d écran', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, rows: { dd: ['@1', '@2'] }, texts: { dd: ['[Rouge]', '[Bleu]'] } });
    expect(store.textsOf('dd')).toEqual(['[Rouge]', '[Bleu]']);
    apply(store, { ack: 1, busy: false, texts: { dd: ['[Un]'] } });
    expect(store.textsOf('dd')).toEqual(['[Un]']);
    apply(store, { ack: 2, busy: false, screen: { ...SCREEN, name: 'Detail' } });
    expect(store.textsOf('dd')).toBeUndefined();
  });

  it('ack null (timer) : on garde le dernier ack', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: {} });
    apply(store, { ack: 7, busy: false, props: { 'txtNom.Text': 'x' } });
    apply(store, { ack: null, busy: false, props: { 'txtNom.Text': 'y' } });
    expect(store.getStatus().ack).toBe(7);
    expect(store.get('txtNom.Text')).toBe('y');
  });

  it('error et busy suivent le lot', () => {
    const store = new Store();
    apply(store, { ack: 1, busy: true, error: 'cible inconnue' });
    expect(store.getStatus().busy).toBe(true);
    expect(store.getStatus().error).toBe('cible inconnue');
    apply(store, { ack: 2, busy: false });
    expect(store.getStatus().busy).toBe(false);
    expect(store.getStatus().error).toBeNull();
  });

  it('le layout de l app arrive au démarrage et reste', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, app: { mode: 'Responsive', width: 800, height: 600, maintainAspectRatio: false, showStatusBar: false } });
    expect(store.getStatus().layout).toMatchObject({ mode: 'Responsive', width: 800 });
    apply(store, { ack: 1, busy: false, props: { 'txtNom.Text': 'a' } });
    expect(store.getStatus().layout?.mode).toBe('Responsive');
  });

  it('le thème de l app arrive au démarrage et reste', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, theme: { Name: 'Orange', Font: 'serif', Colors: { Primary: '#a84310ff' } } });
    expect(store.getStatus().theme?.Name).toBe('Orange');
    apply(store, { ack: 1, busy: false, props: { 'txtNom.Text': 'a' } });
    expect(store.getStatus().theme?.Name).toBe('Orange');
    // Un nouveau thème publié remplace l ancien
    apply(store, { ack: 2, busy: false, theme: { Name: 'Locked', Font: 'serif', Colors: { Primary: '#3ec0c9ff' } } });
    expect(store.getStatus().theme?.Name).toBe('Locked');
  });

  it('numérote chaque cible au lot qui la touche', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'a', 'cmpA/lbl.Text#@1': 'b' }, rows: { galItems: ['@1'] } });
    const txt = store.version('txtNom');
    expect(txt).toBeGreaterThan(0);
    expect(store.version('cmpA/lbl#@1')).toBe(txt);
    expect(store.version('galItems')).toBe(txt);
    apply(store, { ack: 1, busy: false, props: { 'cmpA/lbl.Text#@1': 'c' } });
    expect(store.version('txtNom')).toBe(txt); // non touché : pas de re-rendu
    expect(store.version('cmpA/lbl#@1')).toBeGreaterThan(txt);
  });

  it('notifie les abonnés une fois par lot', () => {
    const store = new Store();
    let calls = 0;
    const unsubscribe = store.subscribe(() => calls++);
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'a', 'lbl.Text': 'b' } });
    expect(calls).toBe(1);
    expect(store.get('txtNom.Text')).toBe('a');
    unsubscribe();
    apply(store, { ack: 1, busy: false, props: { 'txtNom.Text': 'c' } });
    expect(calls).toBe(1);
  });
  it('focus d un lot : la cible posée, rien de persistant', () => {
    const store = new Store();
    expect(store.getStatus().focus).toBeNull();
    apply(store, { ack: 1, busy: false, focus: 'btnOk#@3' });
    expect(store.getStatus().focus).toEqual({ batch: 1, target: 'btnOk#@3' });
    apply(store, { ack: 2, busy: false, props: { 'txtNom.Text': 'a' } });
    expect(store.getStatus().focus).toBeNull(); // un lot sans `focus` n en pose plus
    apply(store, { ack: 3, busy: false, focus: 'txtNom' });
    apply(store, { ack: 4, busy: false, focus: 'txtNom' }); // la même cible, un autre lot : un autre objet
    expect(store.getStatus().focus?.batch).toBe(4);
  });
});
