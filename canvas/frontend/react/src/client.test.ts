import { afterEach, describe, expect, it, vi } from 'vitest';
import { Client } from './client';
import { playEffect } from './effects';
import type { Effect } from './protocol';
import { Store } from './store';

class FakeSocket {
  readyState = 1;
  sent: string[] = [];
  onopen: (() => void) | null = null;
  onclose: (() => void) | null = null;
  onerror: (() => void) | null = null;
  onmessage: ((e: { data: string }) => void) | null = null;
  send(data: string): void {
    this.sent.push(data);
  }
  close(): void {
    this.readyState = 3;
    this.onclose?.();
  }
}

afterEach(() => vi.useRealTimers());

describe('client', () => {
  it('se reconnecte après une coupure, pas après close()', () => {
    vi.useFakeTimers();
    const sockets: FakeSocket[] = [];
    const store = new Store();
    const client = new Client(store, 'ws://test', 1000, () => {
      const s = new FakeSocket();
      sockets.push(s);
      return s as unknown as WebSocket;
    });

    client.start();
    sockets[0]?.onopen?.();
    expect(store.getStatus().connected).toBe(true);

    sockets[0]?.close(); // coupure
    expect(store.getStatus().connected).toBe(false);
    vi.advanceTimersByTime(1000);
    expect(sockets).toHaveLength(2);

    sockets[1]?.close(); // nouvelle coupure, puis fermeture pendant l'attente
    client.close();
    vi.advanceTimersByTime(1000);
    expect(sockets).toHaveLength(2);
  });

  // Le protocole est le contrat : une forme par message, numérotée à chaque envoi
  it('envoie les formes du protocole', () => {
    const socket = new FakeSocket();
    const client = new Client(new Store(), 'ws://test', 1000, () => socket as unknown as WebSocket);
    client.start();
    socket.onopen?.();
    client.select('btnOk#@3');
    client.input('txtNom.Text', 'Alph');
    client.change('txtNom');
    client.pick('cmbTaches', ['@1', '@2']);
    client.viewport('galItems', 0, 60);
    client.resize(800, 600);
    expect(socket.sent.map((data) => JSON.parse(data))).toEqual([
      { seq: 1, select: 'btnOk#@3' },
      { seq: 2, input: 'txtNom.Text', value: 'Alph' },
      { seq: 3, change: 'txtNom' },
      { seq: 4, pick: 'cmbTaches', ids: ['@1', '@2'] },
      { seq: 5, viewport: 'galItems', from: 0, count: 60 },
      { seq: 6, resize: { width: 800, height: 600 } },
    ]);
  });

  // Confirm : la question arrive hors lot, la réponse part sans seq et efface la question
  it('Confirm : question reçue, réponse hors suite', () => {
    const socket = new FakeSocket();
    const store = new Store();
    const client = new Client(store, 'ws://test', 1000, () => socket as unknown as WebSocket);
    client.start();
    socket.onopen?.();
    socket.onmessage?.({ data: JSON.stringify({ confirm: { id: 4, message: 'Sûr ?', title: 'Suppression' } }) });
    expect(store.getStatus().confirm).toEqual({ id: 4, message: 'Sûr ?', title: 'Suppression' });
    expect(store.getStatus().ack).toBe(0);
    client.answer(4, true);
    expect(store.getStatus().confirm).toBeNull();
    expect(socket.sent.map((data) => JSON.parse(data))).toEqual([{ confirmed: 4, value: true }]);
  });

  // Launch, Copy… : effets du lot joués dans l'ordre, après son application
  it('effets du lot joués dans l ordre', () => {
    const socket = new FakeSocket();
    const played: Effect[] = [];
    const client = new Client(new Store(), 'ws://test', 1000, () => socket as unknown as WebSocket, (e) => played.push(e));
    client.start();
    socket.onopen?.();
    const effects: Effect[] = [{ kind: 'launch', value: 'https://a.fr/?q=1' }, { kind: 'copy', value: 'texte' }, { kind: 'print' }];
    socket.onmessage?.({ data: JSON.stringify({ ack: 1, busy: false, effects }) });
    expect(played).toEqual(effects);
  });

  it('effets : onglet, page remplacée, presse-papiers, téléchargement, impression', async () => {
    const link = { click: vi.fn() } as unknown as HTMLAnchorElement;
    const writeText = vi.fn(() => Promise.resolve());
    const win = {
      open: vi.fn(), print: vi.fn(), location: { assign: vi.fn() },
      navigator: { clipboard: { writeText } }, document: { createElement: vi.fn(() => link) },
    };
    const play = (effect: Effect) => playEffect(effect, win as unknown as Window);
    play({ kind: 'launch', value: 'https://a.fr' });
    expect(win.open).toHaveBeenCalledWith('https://a.fr', '_blank', 'noopener');
    play({ kind: 'launch', value: 'https://b.fr', replace: true });
    expect(win.location.assign).toHaveBeenCalledWith('https://b.fr');
    play({ kind: 'copy', value: 'texte' });
    expect(writeText).toHaveBeenCalledWith('texte');
    play({ kind: 'download', value: 'https://a.fr/f.pdf' });
    expect(link.href).toBe('https://a.fr/f.pdf');
    expect(link.click).toHaveBeenCalled();
    play({ kind: 'print' });
    expect(win.print).toHaveBeenCalled();
  });

  it('fichiers déposés : URL d après l URI, avec ou sans id d app', () => {
    const uri = `appres://blobmanager/${'0f'.repeat(16)}/2`;
    expect(new Client(new Store(), 'ws://localhost:5180/ws/abc').blobUrl(uri)).toBe('http://localhost:5180/blob/abc/2');
    expect(new Client(new Store(), 'wss://h/ws').blobUrl(uri)).toBe('https://h/blob/2');
    expect(new Client(new Store(), 'ws://h/ws').blobUrl('logo.png')).toBeUndefined();
  });
});
