import type { Event, EventFields, Value } from './protocol';
import type { Store } from './store';

const OPEN = 1; // WebSocket.OPEN, sans dépendre du global (les environnements de test le patchent)

/**
 * Client WebSocket du protocole : un aller simple par événement utilisateur, numéroté (`seq`), et
 * le lot du runtime revient avec le même numéro (`ack`). Pas d'optimistic UI.
 */
export class Client {
  private socket: WebSocket | null = null;
  private seq = 0;
  private retrying = false;

  constructor(
    private store: Store,
    private url: string,
    private retryMs = 1000,
    /** Le `WebSocket` du navigateur ; injecté pour les tests (celui de `node:worker_threads` survit aux globals patchés). */
    private open: (url: string) => WebSocket = (url) => new WebSocket(url),
  ) {}

  start(): void {
    this.retrying = false;
    const socket = this.open(this.url);
    this.socket = socket;
    socket.onopen = () => this.store.setConnected(true);
    socket.onclose = () => {
      this.store.setConnected(false);
      if (!this.retrying) setTimeout(() => this.start(), this.retryMs);
    };
    socket.onerror = () => socket.close();
    socket.onmessage = (e: MessageEvent<string>) => {
      try {
        this.store.apply(JSON.parse(e.data));
      } catch (err) {
        console.error('message du runtime illisible', e.data, err);
      }
    };
  }

  select(target: string): number {
    return this.send({ select: target });
  }

  /** Saisie seule, sans `OnChange`. */
  input(key: string, value: Value): number {
    return this.send({ input: key, value });
  }

  /** `OnChange` du contrôle (et `OnCheck` / `OnUncheck` si la sortie est booléenne). */
  change(target: string): number {
    return this.send({ change: target });
  }

  pick(list: string, ids: string[]): number {
    return this.send({ pick: list, ids });
  }

  viewport(gallery: string, from: number, count: number): number {
    return this.send({ viewport: gallery, from, count });
  }

  /** Ferme sans se reconnecter (fin de vie du front, test). */
  close(): void {
    this.retrying = true;
    this.socket?.close();
    this.socket = null;
  }

  private send(fields: EventFields): number {
    const seq = ++this.seq;
    const socket = this.socket;
    const message: Event = { seq, ...fields };
    if (socket && socket.readyState === OPEN) socket.send(JSON.stringify(message));
    else console.warn('WebSocket fermé, événement ignoré', message);
    return seq;
  }
}
