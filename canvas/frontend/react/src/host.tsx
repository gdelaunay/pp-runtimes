// Ce qui relie la page à l'hôte : l'app branchée (ou l'accueil pour en choisir une), et le couple store/client qui en
// projette l'état. Le WebSocket ne s'ouvre qu'une fois l'app connue, sur /ws/<id> : choisir une app passe par HTTP
// (api.ts), l'état de l'app par le protocole (docs/protocol.md), qui ne change pas.
import { useCallback, useEffect, useState } from 'react';
import { Accueil } from './accueil';
import { App } from './App';
import type { Api, AppInfo } from './api';
import { Client } from './client';
import { RuntimeProvider } from './runtime';
import { Store } from './store';

interface Session {
  app: AppInfo;
  store: Store;
  client: Client;
}

const message = (e: unknown): string => (e instanceof Error ? e.message : String(e));

// `api` vient de l'appelant et ne change pas d'identité : un objet neuf à chaque rendu relancerait l'effet de
// démarrage en boucle — un `GET /app`, un WebSocket et un `replaceState` par tour.
export function Host({ api, wsBase }: { api: Api; wsBase: string }) {
  const [apps, setApps] = useState<AppInfo[] | null>(null);
  const [session, setSession] = useState<Session | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  // Brancher une app : un couple état/transport neuf (le précédent est fermé par l'effet ci-dessous), et l'id dans
  // l'URL pour qu'un rechargement de la page revienne sur la même app
  const branch = useCallback(
    (app: AppInfo) => {
      const store = new Store();
      setSession({ app, store, client: new Client(store, `${wsBase}/${app.id}`) });
      setNotice(null);
      if (typeof history !== 'undefined') history.replaceState(null, '', `?app=${encodeURIComponent(app.id)}`);
    },
    [wsBase],
  );

  // Au démarrage : l'app nommée dans l'URL, sinon la seule ouverte (`dev <app>`), sinon l'accueil
  useEffect(() => {
    let alive = true;
    api
      .apps()
      .then((list) => {
        if (!alive) return;
        setApps(list);
        const wanted = typeof location === 'undefined' ? null : new URLSearchParams(location.search).get('app');
        const found = list.find((app) => app.id === wanted) ?? (list.length === 1 ? list[0] : undefined);
        if (found) branch(found);
      })
      .catch((e) => {
        if (!alive) return;
        setApps([]);
        setNotice(message(e));
      });
    return () => {
      alive = false;
    };
  }, [api, branch]);

  // Le socket vit le temps de la session : recharger ou changer d'app en refait une
  useEffect(() => {
    if (!session) return;
    session.client.start();
    return () => session.client.close();
  }, [session]);

  const refresh = useCallback(async () => {
    try {
      setApps(await api.apps());
    } catch (e) {
      setNotice(message(e));
    }
  }, [api]);

  const open = useCallback(async (path: string) => branch(await api.open(path)), [api, branch]);

  const close = useCallback(
    async (id: string) => {
      try {
        await api.close(id);
      } catch (e) {
        setNotice(message(e));
      }
      await refresh();
    },
    [api, refresh],
  );

  // Recharger : mêmes sources relues, même id, donc un WebSocket neuf sur la même URL. Un échec (sources cassées)
  // ramène à l'accueil avec le message du moteur.
  const reload = useCallback(async () => {
    if (!session) return;
    try {
      branch(await api.reload(session.app.id));
    } catch (e) {
      setSession(null);
      setNotice(message(e));
      await refresh();
    }
  }, [api, branch, refresh, session]);

  const change = useCallback(() => {
    setSession(null);
    if (typeof history !== 'undefined') history.replaceState(null, '', location.pathname);
    void refresh();
  }, [refresh]);

  if (!session) return <Accueil api={api} apps={apps ?? []} notice={notice} onOpen={open} onClose={close} />;
  return (
    <RuntimeProvider runtime={{ store: session.store, client: session.client }}>
      <App host={{ path: session.app.path, reload: () => void reload(), change }} />
    </RuntimeProvider>
  );
}
