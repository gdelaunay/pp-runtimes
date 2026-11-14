import type { Batch, Event, EventFields, Value } from './protocol';
import type { Store } from './store';

const OPEN = 1; // WebSocket.OPEN, sans dépendre du global (les environnements de test le patchent)

/**
 * Client WebSocket du protocole : un aller simple par événement utilisateur, numéroté (`seq`), et
 * le lot du runtime revient avec le même numéro (`ack`). Pas d'optimistic UI.
 */
export class Client {
  private socket: WebSocket | null = null;
  private seq = 0;
  private closed = false;
  /** Hauteurs rendues en attente d'envoi (`height`). */
  private heights: Record<string, number> | null = null;

  constructor(
    private store: Store,
    /** `null` : aucune app branchée, le client est inerte (rien à connecter, les événements sont perdus). */
    private url: string | null,
    private retryMs = 1000,
    /** Fabrique de socket, injectée par les tests. */
    private open: (url: string) => WebSocket = (url) => new WebSocket(url),
  ) {}

  start(): void {
    if (!this.url) return;
    this.closed = false;
    this.connect(this.url);
  }

  private connect(url: string): void {
    const socket = this.open(url);
    this.socket = socket;
    socket.onopen = () => {
      console.info('runtime : connecté', url);
      this.store.setConnected(true);
    };
    socket.onclose = () => {
      if (this.socket !== socket) return; // remplacé par un autre start()
      this.store.setConnected(false);
      console.info(this.closed ? 'runtime : déconnecté' : `runtime : déconnecté, reconnexion dans ${this.retryMs} ms`);
      setTimeout(() => {
        if (!this.closed && this.socket === socket) this.connect(url);
      }, this.retryMs);
    };
    socket.onerror = () => socket.close();
    socket.onmessage = (e: MessageEvent<string>) => {
      try {
        const batch = JSON.parse(e.data) as Batch;
        if (batch.app) console.info('runtime : app reçue', batch.app.name ?? '');
        this.store.apply(batch);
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

  /** Tri d'une grille moderne sur une colonne (son nom) ; `null` : l'ordre de `Items`. */
  sort(grid: string, column: string | null, descending: boolean): number {
    return this.send({ sort: grid, column, descending });
  }

  /** Recherche d'une grille moderne `Searchable` : les lignes qui contiennent le texte ; vide : toutes. */
  search(grid: string, text: string): number {
    return this.send({ search: grid, text });
  }

  viewport(gallery: string, from: number, count: number): number {
    return this.send({ viewport: gallery, from, count });
  }

  /** Taille de la sous-fenêtre de l'app, seulement utile en Réactif : elle alimente `App.Width/Height`. */
  resize(width: number, height: number): number {
    return this.send({ resize: { width, height } });
  }

  /**
   * Hauteur rendue d'un contrôle à hauteur automatique (`AutoHeight`), en px de l'app : le moteur ne mesure pas le texte.
   * Les hauteurs rapportées pendant la même tâche (un rendu, les observateurs d'une image) partent en un message.
   */
  height(target: string, px: number): void {
    const flush = this.heights === null;
    this.heights ??= {};
    this.heights[target] = px;
    if (!flush) return;
    setTimeout(() => {
      const heights = this.heights;
      this.heights = null;
      if (heights) this.send({ heights });
    });
  }

  /** Ferme sans se reconnecter (fin de vie du front, test). */
  close(): void {
    this.closed = true;
    this.socket?.close();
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
