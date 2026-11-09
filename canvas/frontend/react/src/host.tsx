// Ce qui relie la page à l'hôte : l'app branchée (ou aucune, la vue app s'affiche alors vide) et le couple
// store/client qui en projette l'état. La page s'ouvre sur la vue app ; « Changer d'app » pose le sélecteur
// (accueil) sur la scène, la barre reste visible et l'app branchée continue de tourner derrière. Le WebSocket ne s'ouvre qu'une fois l'app connue, sur /ws/<id> : choisir
// une app passe par HTTP (api.ts), l'état de l'app par le protocole (docs/protocol.md), qui ne change pas.
import { useCallback, useEffect, useState } from 'react';
import { Accueil } from './accueil';
import { App } from './App';
import type { Api, AppInfo } from './api';
import { Client } from './client';
import { RuntimeProvider, type Runtime } from './runtime';
import { Store } from './store';

const message = (e: unknown): string => (e instanceof Error ? e.message : String(e));

// Un couple état/transport sans app : la vue app s'affiche quand même, son client inerte n'ouvre aucun socket
const blank = (): Runtime => {
  const store = new Store();
  return { store, client: new Client(store, null) };
};

// `api` vient de l'appelant et ne change pas d'identité : un objet neuf à chaque rendu relancerait l'effet de
// démarrage en boucle — un `GET /app`, un WebSocket et un `replaceState` par tour.
export function Host({ api, wsBase }: { api: Api; wsBase: string }) {
  const [apps, setApps] = useState<AppInfo[] | null>(null);
  const [app, setApp] = useState<AppInfo | null>(null);
  const [runtime, setRuntime] = useState<Runtime>(blank);
  // Le sélecteur d'app posé sur la scène : ouvert (et refermé) par « Changer d'app », refermé par une ouverture
  const [picking, setPicking] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);

  // Brancher une app : un couple état/transport neuf (le précédent est fermé par l'effet ci-dessous), et l'id dans
  // l'URL pour qu'un rechargement de la page revienne sur la même app
  const branch = useCallback(
    (opened: AppInfo) => {
      const store = new Store();
      setRuntime({ store, client: new Client(store, `${wsBase}/${opened.id}`) });
      setApp(opened);
      setPicking(false);
      setNotice(null);
      if (typeof history !== 'undefined') history.replaceState(null, '', `?app=${encodeURIComponent(opened.id)}`);
    },
    [wsBase],
  );

  // Au démarrage : l'app nommée dans l'URL, sinon la seule ouverte (`dev <app>`), sinon la vue app vide
  useEffect(() => {
    let alive = true;
    api
      .apps()
      .then((list) => {
        if (!alive) return;
        setApps(list);
        const wanted = typeof location === 'undefined' ? null : new URLSearchParams(location.search).get('app');
        const found = list.find((each) => each.id === wanted) ?? (list.length === 1 ? list[0] : undefined);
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

  // Une notice d'hôte (moteur injoignable, rechargement refusé) est un moment, pas un état : elle s'efface
  // après coup ; la prochaine erreur la fait reparaître
  useEffect(() => {
    if (!notice) return;
    const timer = setTimeout(() => setNotice(null), 8000);
    return () => clearTimeout(timer);
  }, [notice]);

  // Le socket vit le temps du couple : recharger ou changer d'app en refait un (un client sans app ne fait rien)
  useEffect(() => {
    runtime.client.start();
    return () => runtime.client.close();
  }, [runtime]);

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
  // débranche l'app : la vue app vide dit quoi faire, le message du moteur reste affiché.
  const reload = useCallback(async () => {
    if (!app) return;
    try {
      branch(await api.reload(app.id));
    } catch (e) {
      setApp(null);
      setRuntime(blank());
      setNotice(message(e));
      await refresh();
    }
  }, [api, app, branch, refresh]);

  // Le même bouton ouvre et referme le sélecteur ; refermer ne sert à rien sans app branchée
  const change = useCallback(() => {
    setPicking((shown) => (app ? !shown : true));
    void refresh();
  }, [app, refresh]);

  const host = { path: app?.path ?? null, notice, reload: () => void reload(), change };

  // La vue app reste montée sous le sélecteur : barre visible, socket vivant, l'app branchée continue de tourner
  return (
    <RuntimeProvider runtime={runtime}>
      <App
        host={host}
        picker={
          picking ? <Accueil api={api} apps={apps ?? []} notice={notice} onOpen={open} onClose={close} /> : null
        }
      />
    </RuntimeProvider>
  );
}
