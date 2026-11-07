import { createContext, useContext, useSyncExternalStore, type ReactNode } from 'react';
import type { Client } from './client';
import type { Status, Store } from './store';

export interface Runtime {
  store: Store;
  client: Client;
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

/** Re-rend quand un lot touche la cible (contrôle ou galerie, avec ses lignes). */
export function useTarget(target: string): void {
  const { store } = useRuntime();
  const get = () => store.version(target);
  useSyncExternalStore(store.subscribe, get, get);
}
