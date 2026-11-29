import { playEffect } from './effects';
import { tr } from './i18n';
import type { Batch, ConfirmAnswer, Confirmation, Effect, Event, EventFields, FileItem, Value } from './protocol';
import { memorySavedData, type SavedData } from './savedata';
import type { Store } from './store';

const OPEN = 1; // WebSocket.OPEN, sans dépendre du global (les environnements de test le patchent)

export interface ClientOptions {
  /** Délai de reconnexion après une coupure, en ms. */
  retryMs?: number;
  /** Fabrique de socket, injectée par les tests. */
  open?: (url: string) => WebSocket;
  /** Joueur des effets sur le navigateur (`Launch`, `Copy`…), injecté par les tests. */
  play?: (effect: Effect) => void;
  /** Données de `SaveData` de l'app (par défaut : en mémoire, le temps du client). */
  saved?: SavedData;
}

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

  private retryMs: number;
  private open: (url: string) => WebSocket;
  private play: (effect: Effect) => void;
  private saved: SavedData;

  constructor(
    private store: Store,
    /** `null` : aucune app branchée, le client est inerte (rien à connecter, les événements sont perdus). */
    private url: string | null,
    options: ClientOptions = {},
  ) {
    this.retryMs = options.retryMs ?? 1000;
    this.open = options.open ?? ((url) => new WebSocket(url));
    this.play = options.play ?? playEffect;
    this.saved = options.saved ?? memorySavedData();
  }

  start(): void {
    if (!this.url) return;
    this.closed = false;
    this.connect(this.url);
  }

  private connect(url: string): void {
    const socket = this.open(url);
    this.socket = socket;
    socket.onopen = () => {
      console.info(tr`runtime : connecté`, url);
      // Premier message : les données de SaveData gardées, que le runtime attend pour démarrer
      socket.send(JSON.stringify({ storage: this.saved.all() }));
      this.store.setConnected(true);
    };
    socket.onclose = () => {
      if (this.socket !== socket) return; // remplacé par un autre start()
      this.store.setConnected(false);
      console.info(this.closed ? tr`runtime : déconnecté` : tr`runtime : déconnecté, reconnexion dans ${this.retryMs} ms`);
      setTimeout(() => {
        if (!this.closed && this.socket === socket) this.connect(url);
      }, this.retryMs);
    };
    socket.onerror = () => socket.close();
    socket.onmessage = (e: MessageEvent<string>) => {
      try {
        const message = JSON.parse(e.data) as Batch | { confirm: Confirmation };
        if ('confirm' in message) {
          this.store.setConfirm(message.confirm);
          return;
        }
        if (message.app) console.info(tr`runtime : app reçue`, message.app.name ?? '');
        this.store.apply(message);
        for (const effect of message.effects ?? []) {
          if (effect.kind === 'save') this.saved.save(effect.value ?? '', effect.data);
          else if (effect.kind === 'clear') this.saved.clear(effect.value);
          else if (effect.kind === 'notify') this.store.addNotice(effect.value ?? '', effect.type ?? 'Information', effect.timeout ?? 10000, effect.once ?? false);
          else this.play(effect);
        }
      } catch (err) {
        console.error(tr`message du runtime illisible`, e.data, err);
      }
    };
  }

  /** Réponse à la question de `Confirm` en cours (`true` : confirmé) ; hors de la suite numérotée. */
  answer(id: number, value: boolean): void {
    this.store.setConfirm(null);
    const answer: ConfirmAnswer = { confirmed: id, value };
    if (this.socket && this.socket.readyState === OPEN) this.socket.send(JSON.stringify(answer));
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

  /** État d'un lecteur `Audio`/`Video` (`Time`, `Duration`, `Paused`) et l'événement qui l'accompagne. */
  playback(target: string, state: { time: number; duration: number; paused: boolean }, event?: 'Start' | 'Pause' | 'End'): number {
    return this.send({ playback: target, ...state, ...(event && { event }) });
  }

  /** Ce qu'un `PDFViewer` a lu (`PageCount`) ; `NativePdfViewer` à la fermeture de son calque, avec le code d'échec. */
  pdf(target: string, pages: number, error?: string, state?: { page?: number; zoom?: number }): number {
    return this.send({ pdf: target, pages, ...(error && { error }), ...(state ?? {}), ...(state && { state: true }) });
  }

  /** Clic d'un graphique : élément (ligne d'`Items`) et série ; élément -1, clic hors des données. */
  chart(target: string, item: number, series: number): number {
    return this.send({ chart: target, item, series });
  }

  /** Modèle d'un `ViewIn3D` chargé (`OnModelLoad`). */
  model(view: string): number {
    return this.send({ model: view });
  }

  /** Épingle cliquée d'un `ViewIn3D` (ligne d'`Items`, -1 : aucune) : `Selected`, puis `OnSelect`. */
  pin(view: string, item: number): number {
    return this.send({ pin: view, item });
  }

  pick(list: string, ids: string[]): number {
    return this.send({ pick: list, ids });
  }

  /** Ouvre un écran depuis le panneau de l'hôte (`Navigate`, sans transition). */
  navigate(screen: string): number {
    return this.send({ navigate: screen });
  }

  /** Enregistrement d'un Microphone : `null` au démarrage (OnStart), l'enregistrement en data URI à l'arrêt (Audio, OnStop). */
  record(target: string, audio: string | null): number {
    return this.send(audio === null ? { record: target } : { record: target, audio });
  }

  /** Position et état du suivi d'un contrôle Geolocation : ses sorties (`latitude`, `isTracking`, `trackingStatus`…). */
  locate(target: string, values: Record<string, Value>): number {
    return this.send({ locate: target, values });
  }

  /**
   * Image du flux d'une caméra (`Stream`, puis `OnStream`), à la cadence de `StreamRate` ; `devices` la liste des caméras du
   * navigateur (`AvailableDevices` : `{ name, id }`), envoyée une fois.
   */
  stream(camera: string, value: string, devices?: { name: string; id: string }[]): number {
    return this.send(devices ? { stream: camera, value, devices } : { stream: camera, value });
  }

  /** Codes lus par un lecteur de codes-barres (`value`, `type`) ; aucun : scan annulé (`OnCancel`). */
  scan(reader: string, codes: { value: string; type: string }[]): number {
    return this.send({ scan: reader, codes });
  }

  /** Tri d'une grille moderne sur une colonne (son nom) ; `null` : l'ordre de `Items`. */
  sort(grid: string, column: string | null, descending: boolean): number {
    return this.send({ sort: grid, column, descending });
  }

  /** Recherche d'une grille moderne `Searchable` : les lignes qui contiennent le texte ; vide : toutes. */
  search(grid: string, text: string): number {
    return this.send({ search: grid, text });
  }

  /** Fichiers d'un dépôt (`AddMedia` : le dernier ; `Attachments` : la liste entière, dans l'ordre). */
  files(target: string, items: FileItem[]): number {
    return this.send({ files: target, items });
  }

  /** Dépose un fichier chez l'hôte (`POST /blob[/<id>]`) : son URI `appres://blobmanager/…`. */
  async upload(file: File): Promise<string> {
    const response = await fetch(this.blobBase(), {
      method: 'POST',
      headers: { 'Content-Type': file.type || 'application/octet-stream', 'X-File-Name': encodeURIComponent(file.name) },
      body: file,
    });
    if (!response.ok) throw new Error(tr`dépôt refusé : ${response.status}`);
    return ((await response.json()) as { uri: string }).uri;
  }

  /** URL d'un fichier déposé, d'après son URI (`appres://blobmanager/<id>/<n>` → `/blob[/<id>]/<n>`) ; sinon `undefined`. */
  blobUrl(uri: string): string | undefined {
    const n = /^appres:\/\/blobmanager\/[0-9a-f]+\/(\d+)$/.exec(uri)?.[1];
    return n && this.url ? `${this.blobBase()}/${n}` : undefined;
  }

  // Base HTTP des fichiers déposés : celle du WebSocket, `/ws` remplacé par `/blob`
  private blobBase(): string {
    return (this.url ?? '').replace(/^ws/, 'http').replace(/\/ws(\/|$)/, '/blob$1');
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
    else console.warn(tr`WebSocket fermé, événement ignoré`, message);
    return seq;
  }
}
