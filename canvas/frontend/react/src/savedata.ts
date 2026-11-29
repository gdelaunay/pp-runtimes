import { tr } from './i18n';

/**
 * Données de `SaveData` d'une app, gardées par le navigateur comme le fait le player web (doc Microsoft : SaveData) : nom →
 * lignes, sous la forme du protocole. Envoyées au runtime à la connexion, mises à jour par les effets `save` et `clear`.
 */
export interface SavedData {
  all(): Record<string, unknown>;
  save(name: string, rows: unknown): void;
  /** Sans nom : toutes les données de l'app. */
  clear(name?: string): void;
}

/** Dans le `localStorage`, une entrée par app (son chemin) ; illisible ou plein : rien de gardé, avertissement en console. */
export function browserSavedData(app: string, storage: Storage | undefined = globalThis.localStorage): SavedData {
  const key = `pp-canvas-runtime:savedata:${app}`;
  const read = (): Record<string, unknown> => {
    try {
      const parsed: unknown = JSON.parse(storage?.getItem(key) ?? '{}');
      return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? (parsed as Record<string, unknown>) : {};
    } catch {
      return {};
    }
  };
  const write = (data: Record<string, unknown>) => {
    try {
      if (Object.keys(data).length === 0) storage?.removeItem(key);
      else storage?.setItem(key, JSON.stringify(data));
    } catch (err) {
      console.warn(tr`SaveData : stockage du navigateur refusé`, err);
    }
  };
  return {
    all: read,
    save: (name, rows) => write({ ...read(), [name]: rows }),
    clear: (name) => {
      if (name === undefined) return write({});
      const data = read();
      delete data[name];
      write(data);
    },
  };
}

/** En mémoire, le temps du client (tests, page sans app). */
export function memorySavedData(): SavedData {
  let data: Record<string, unknown> = {};
  return {
    all: () => ({ ...data }),
    save: (name, rows) => { data = { ...data, [name]: rows }; },
    clear: (name) => {
      if (name === undefined) data = {};
      else delete data[name];
    },
  };
}
