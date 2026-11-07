// Protocole UI ↔ runtime ([frontend/protocol.md](../protocol.md)) : ce que le moteur envoie et ce
// qu'on lui renvoie. Un message par événement traité, appliqué en une frame.

export type Value = string | number | boolean | null | Record<string, unknown> | unknown[] | ValueError;

export interface ValueError {
  error: string;
}

export function isError(v: Value | undefined): v is ValueError {
  return typeof v === 'object' && v !== null && !Array.isArray(v) && typeof (v as ValueError).error === 'string';
}

export interface ScreenElement {
  name: string;
  control: string | null;
  parent: string | null;
  component: string | null;
}

export interface ScreenTree {
  name: string;
  elements: ScreenElement[];
  components: Record<string, ScreenElement[]>;
}

/** Message du runtime vers l'UI. */
export interface Batch {
  ack: number | null;
  busy: boolean;
  error?: string;
  screen?: ScreenTree;
  rows?: Record<string, string[]>;
  selected?: Record<string, string[]>;
  props?: Record<string, Value>;
}

/** Ce que l'UI envoie au runtime, avant numérotation. */
export type EventFields =
  | { input: string; value: Value }
  | { change: string }
  | { select: string }
  | { pick: string; ids: string[] }
  | { viewport: string; from: number; count: number };

/** Message de l'UI vers le runtime : `seq` croissant, renvoyé dans `ack`. */
export type Event = { seq: number } & EventFields;
