import { createContext, useContext, useSyncExternalStore, type ReactNode } from 'react';
import type { Client } from './client';
import type { Store } from './store';

export interface Runtime {
  store: Store;
  client: Client;
}

const RuntimeContext = createContext<Runtime | null>(null);

/**
 * Le store et le client viennent du hors-circuit (fourni par `main.tsx`, ou un couple
 * store/client frais dans un test) : rien n'est singleton, un front peut montrer deux runtimes.
 */
export function RuntimeProvider({ runtime, children }: { runtime: Runtime; children: ReactNode }): ReactNode {
  return <RuntimeContext.Provider value={runtime}>{children}</RuntimeContext.Provider>;
}

export function useRuntime(): Runtime {
  const runtime = useContext(RuntimeContext);
  if (!runtime) throw new Error('RuntimeProvider manquant');
  return runtime;
}

/** Miroir de l'état du runtime, resynchronisé à chaque lot publié. */
export function useSnapshot() {
  const { store } = useRuntime();
  return useSyncExternalStore(store.subscribe, store.getSnapshot, store.getSnapshot);
}
