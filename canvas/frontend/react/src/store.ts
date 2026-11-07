import type { Batch, ScreenTree, Value } from './protocol';

/**
 * Miroir de l'état tenu par le runtime : le moteur est la seule source de l'état, ici on n'applique
 * que ce qu'il publie. Copie à chaque lot (une frame), lu par `useSyncExternalStore`.
 */
export interface Snapshot {
  connected: boolean;
  busy: boolean;
  ack: number;
  error: string | null;
  screen: ScreenTree | null;
  props: ReadonlyMap<string, Value>;
  rows: ReadonlyMap<string, string[]>;
  selected: ReadonlyMap<string, string[]>;
}

const EMPTY = new Map<string, never>();

const emptySnapshot = (connected = false): Snapshot => ({
  connected,
  busy: false,
  ack: 0,
  error: null,
  screen: null,
  props: EMPTY,
  rows: EMPTY,
  selected: EMPTY,
});

export class Store {
  private snapshot: Snapshot = emptySnapshot();
  private listeners = new Set<() => void>();
  private batches = new Set<(batch: Batch) => void>();

  subscribe = (onChange: () => void): (() => void) => {
    this.listeners.add(onChange);
    return () => this.listeners.delete(onChange);
  };

  /** Lot brut du runtime (journalisation, test d'un bout à l'autre). */
  onBatch(onBatch: (batch: Batch) => void): () => void {
    this.batches.add(onBatch);
    return () => this.batches.delete(onBatch);
  }

  getSnapshot = (): Snapshot => this.snapshot;

  setConnected(connected: boolean): void {
    this.publish({ ...this.snapshot, connected });
  }

  /** Applique un lot du runtime en une fois : arbre, lignes, puis valeurs. */
  apply(batch: Batch): void {
    for (const onBatch of this.batches) onBatch(batch);
    const previous = this.snapshot;
    const fresh = batch.screen !== undefined; // nouvel écran : les valeurs de l'écran précédent ne comptent plus
    const screen = batch.screen ?? previous.screen;
    const props = fresh ? new Map<string, Value>() : new Map(previous.props);
    const rows = fresh ? new Map<string, string[]>() : new Map(previous.rows);
    const selected = fresh ? new Map<string, string[]>() : new Map(previous.selected);

    if (batch.props) for (const [key, value] of Object.entries(batch.props)) props.set(key, value);
    if (batch.rows) for (const [key, ids] of Object.entries(batch.rows)) rows.set(key, ids);
    if (batch.selected) for (const [key, ids] of Object.entries(batch.selected)) selected.set(key, ids);

    this.publish({
      connected: previous.connected,
      busy: batch.busy,
      // `ack: null` = échéance d'un timer : rien ne répond d'un événement envoyé, on garde le dernier.
      ack: typeof batch.ack === 'number' ? batch.ack : previous.ack,
      error: batch.error ?? null,
      screen,
      props,
      rows,
      selected,
    });
  }

  private publish(snapshot: Snapshot): void {
    this.snapshot = snapshot;
    for (const listener of this.listeners) listener();
  }
}
