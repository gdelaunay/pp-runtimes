import { describe, expect, it } from 'vitest';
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

describe('store miroir', () => {
  it('applique un lot en une fois', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'Nouvelle' } });
    const snap = store.getSnapshot();
    expect(snap.screen?.name).toBe('Accueil');
    expect(snap.props.get('txtNom.Text')).toBe('Nouvelle');
    expect(snap.ack).toBe(0);
  });

  it('fusionne les valeurs d un événement', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'Nouvelle', 'lbl.Text': 'a' } });
    apply(store, { ack: 2, busy: false, props: { 'lbl.Text': 'b' } });
    const snap = store.getSnapshot();
    expect(snap.props.get('lbl.Text')).toBe('b');
    expect(snap.props.get('txtNom.Text')).toBe('Nouvelle');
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
    const snap = store.getSnapshot();
    expect(snap.screen?.name).toBe('Detail');
    expect(snap.props.has('txtNom.Text')).toBe(false);
    expect(snap.rows.size).toBe(0);
    expect(snap.selected.size).toBe(0);
  });

  it('ack null (timer) : on garde le dernier ack', () => {
    const store = new Store();
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: {} });
    apply(store, { ack: 7, busy: false, props: { 'txtNom.Text': 'x' } });
    apply(store, { ack: null, busy: false, props: { 'txtNom.Text': 'y' } });
    expect(store.getSnapshot().ack).toBe(7);
    expect(store.getSnapshot().props.get('txtNom.Text')).toBe('y');
  });

  it('error et busy suivent le lot', () => {
    const store = new Store();
    apply(store, { ack: 1, busy: true, error: 'cible inconnue' });
    expect(store.getSnapshot().busy).toBe(true);
    expect(store.getSnapshot().error).toBe('cible inconnue');
    apply(store, { ack: 2, busy: false });
    expect(store.getSnapshot().busy).toBe(false);
    expect(store.getSnapshot().error).toBeNull();
  });

  it('notifie les abonnés une fois par lot', () => {
    const store = new Store();
    let calls = 0;
    const unsubscribe = store.subscribe(() => calls++);
    apply(store, { ack: 0, busy: false, screen: SCREEN, props: { 'txtNom.Text': 'a', 'lbl.Text': 'b' } });
    expect(calls).toBe(1);
    expect(store.getSnapshot().props.get('txtNom.Text')).toBe('a');
    unsubscribe();
    apply(store, { ack: 1, busy: false, props: { 'txtNom.Text': 'c' } });
    expect(calls).toBe(1);
  });
});
