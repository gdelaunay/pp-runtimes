import { createContext, useContext, useMemo, useSyncExternalStore, type ReactNode } from 'react';
import { cellOfTarget } from './keys';
import type { Client } from './client';
import type { Value } from './protocol';
import type { Status, Store } from './store';

export interface Runtime {
  store: Store;
  client: Client;
}

/**
 * Lecture bornée à une cible (contrôle, ou galerie avec ses lignes) : tout ce qu'un composant rendu
 * peut atteindre depuis le store. C'est la forme que prend la règle « un composant ne lit que les clés
 * de la cible à laquelle il s'abonne » — pas de vérification à faire, pas moyen d'atteindre une autre
 * cible par ces accesseurs.
 */
export interface Target {
  /** Valeur publiée d'une propriété de la cible (`undefined` si aucun lot ne l'a portée). */
  read: (property: string) => Value | undefined;
  /** Clé de cellule d'une propriété de la cible : ce que portent `input` et la valeur locale d'un champ. */
  cell: (property: string) => string;
  /** Identités des lignes de la cible (galerie, liste), dans l'ordre publié. */
  rowsOf: () => string[] | undefined;
  /** Identités choisies dans la cible. */
  selectedOf: () => string[] | undefined;
  /** Texte d'affichage par ligne d'une liste moderne (ItemDisplayText), aligné sur rowsOf. */
  textsOf: () => string[] | undefined;
}

const RuntimeContext = createContext<Runtime | null>(null);

/** Store et client fournis par l'appelant (`main.tsx`, ou un couple frais dans un test) : rien n'est singleton. */
export function RuntimeProvider({ runtime, children }: { runtime: Runtime; children: ReactNode }): ReactNode {
  return <RuntimeContext.Provider value={runtime}>{children}</RuntimeContext.Provider>;
}

export function useRuntime(): Runtime {
  const runtime = useContext(RuntimeContext);
  if (!runtime) throw new Error('RuntimeProvider manquant');
  return runtime;
}

/** Un champ de l'état global ; re-rend seulement quand ce champ change. */
export function useStatus<T>(select: (status: Status) => T): T {
  const { store } = useRuntime();
  const get = () => select(store.getStatus());
  return useSyncExternalStore(store.subscribe, get, get);
}

/**
 * Une propriété lue sur chaque ligne d'une galerie (`cdg.GroupBy#@3`, sinon la valeur commune `cdg.GroupBy`), en texte ;
 * re-rend quand l'une change. Pour un contrôle qui dispose ses lignes d'après leurs valeurs (regroupement).
 */
export function useRowTexts(target: string, rows: readonly string[], property: string): string[] {
  const { store } = useRuntime();
  const text = (row: string) => {
    const value = store.get(cellOfTarget(`${target}#${row}`, property)) ?? store.get(`${target}.${property}`);
    return value == null ? '' : String(value);
  };
  // instantané comparable par valeur : les textes joints
  const snapshot = () => rows.map(text).join('\u0000');
  const joined = useSyncExternalStore(store.subscribe, snapshot, snapshot);
  return useMemo(() => (rows.length ? joined.split('\u0000') : []), [joined, rows.length]);
}

/**
 * Abonnement à une cible : re-rend quand un lot la touche (contrôle ou galerie, avec ses lignes), et
 * donne les accesseurs bornés à cette cible. Les valeurs se lisent là, pas en s'abonnant à tout.
 *
 * Lire une autre cible : s'y abonner aussi (un `useTarget` de plus, posé en haut du composant). Un
 * nombre de cibles variable — une par ligne d'une galerie — ne se boucle pas (règle des hooks) :
 * c'est alors un composant enfant par cible, comme `ControlNode`.
 */
export function useTarget(target: string): Target {
  const { store } = useRuntime();
  // Contrôle d'un modèle de galerie : une valeur commune à toutes les lignes est publiée sans ligne (`lblNom.Color`)
  const hash = target.indexOf('#');
  const template = hash < 0 ? null : target.slice(0, hash);
  const version = () => Math.max(store.version(target), template ? store.version(template) : 0);
  useSyncExternalStore(store.subscribe, version, version);
  return useMemo(
    () => ({
      read: (property) => {
        const value = store.get(cellOfTarget(target, property));
        return value !== undefined || !template ? value : store.get(`${template}.${property}`);
      },
      cell: (property) => cellOfTarget(target, property),
      rowsOf: () => store.rowsOf(target),
      selectedOf: () => store.selectedOf(target),
      textsOf: () => store.textsOf(target),
    }),
    [store, target, template],
  );
}
