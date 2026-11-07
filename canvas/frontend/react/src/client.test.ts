import { afterEach, describe, expect, it, vi } from 'vitest';
import { Client } from './client';
import { Store } from './store';

class FakeSocket {
  readyState = 1;
  onopen: (() => void) | null = null;
  onclose: (() => void) | null = null;
  onerror: (() => void) | null = null;
  onmessage: ((e: { data: string }) => void) | null = null;
  send(): void {}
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
});
