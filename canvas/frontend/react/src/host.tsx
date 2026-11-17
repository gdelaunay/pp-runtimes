// Ce qui relie la page à l'hôte : l'app branchée (ou aucune, la vue app s'affiche alors vide) et le couple
// store/client qui en projette l'état. Choisir une app ne quitte jamais la vue app : « Changer d'app » ouvre à
// gauche le panneau d'exploration des dossiers (GET /fs), le frame reste visible. Le WebSocket ne s'ouvre qu'une
// fois l'app connue, sur /ws/<id> : choisir une app passe par HTTP (api.ts), l'état de l'app par le protocole
// (docs/fr/protocol.md), qui ne change pas.
import { useCallback, useEffect, useState } from 'react';
import { App } from './App';
import type { Api, AppInfo } from './api';
import { Client } from './client';
import { Explorer } from './explorer';
import { tr } from './i18n';
import { RuntimeProvider, type Runtime } from './runtime';
import { browserSavedData } from './savedata';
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
  const [app, setApp] = useState<AppInfo | null>(null);
  const [runtime, setRuntime] = useState<Runtime>(blank);
  const [browse, setBrowse] = useState(false);
  const [dropping, setDropping] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);

  // Brancher une app : un couple état/transport neuf (le précédent est fermé par l'effet ci-dessous), et l'id dans
  // l'URL pour qu'un rechargement de la page revienne sur la même app
  const branch = useCallback(
    (opened: AppInfo) => {
      const store = new Store();
      setRuntime({ store, client: new Client(store, `${wsBase}/${opened.id}`, { saved: browserSavedData(opened.path) }) });
      setApp(opened);
      setBrowse(false);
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
        const wanted = typeof location === 'undefined' ? null : new URLSearchParams(location.search).get('app');
        const found = list.find((each) => each.id === wanted) ?? (list.length === 1 ? list[0] : undefined);
        if (found) branch(found);
      })
      .catch((e) => {
        if (alive) setNotice(message(e));
      });
    return () => {
      alive = false;
    };
  }, [api, branch]);

  // Une notice d'hôte (moteur injoignable, ouverture ou rechargement refusés) est un moment, pas un état : elle
  // s'efface après coup ; la prochaine erreur la fait reparaître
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

  // Le chemin choisi dans l'explorateur est refusé ? le message de l'hôte passe sous le bandeau, la vue app reste
  const open = useCallback(
    async (path: string) => {
      try {
        branch(await api.open(path));
      } catch (e) {
        setNotice(message(e));
      }
    },
    [api, branch],
  );

  // Recharger : mêmes sources relues, même id, donc un WebSocket neuf sur la même URL. Un échec (sources cassées)
  // débranche l'app ; le message de l'hôte le dit, le panneau reste atteignable.
  const reload = useCallback(async () => {
    if (!app) return;
    try {
      branch(await api.reload(app.id));
    } catch (e) {
      setApp(null);
      setRuntime(blank());
      setNotice(message(e));
    }
  }, [api, app, branch]);

  // Dépôt d'un fichier : le survol avec un fichier dans le trousseau fait apparaître le panneau de dépôt en bas à
  // gauche ; le drop poste les octets (POST /app/upload) et branche ce que le moteur en fait. Les écouteurs sont
  // globaux et le drop toujours prévenu : larguer un fichier hors cible ne doit pas faire naviguer l'onglet.
  // dragenter/dragleave comptent les traversées d'éléments : le panneau reste tant que le geste n'est pas sorti.
  useEffect(() => {
    let depth = 0;
    const carried = (event: Event) => Array.from((event as DragEvent).dataTransfer?.types ?? []).includes('Files');
    const onEnter = (event: Event) => {
      if (!carried(event)) return;
      depth += 1;
      setDropping(true);
    };
    const onLeave = () => {
      depth = Math.max(0, depth - 1);
      if (depth === 0) setDropping(false);
    };
    const onOver = (event: Event) => {
      if (carried(event)) event.preventDefault();
    };
    const onDrop = (event: Event) => {
      const transfer = (event as DragEvent).dataTransfer;
      if (!Array.from(transfer?.types ?? []).includes('Files')) return;
      // Déjà pris par un contrôle de l'app (pièces jointes) : le geste est fini, rien à ouvrir
      const taken = event.defaultPrevented;
      event.preventDefault();
      depth = 0;
      setDropping(false);
      if (taken) return;
      const file = Array.from(transfer?.files ?? []).find((each) => /\.(msapp|zip)$/i.test(each.name));
      if (!file) {
        setNotice(tr`Déposer un .msapp ou un .zip d’export`);
        return;
      }
      void (async () => {
        try {
          branch(await api.upload(file));
        } catch (e) {
          setNotice(message(e));
        }
      })();
    };
    window.addEventListener('dragenter', onEnter);
    window.addEventListener('dragleave', onLeave);
    window.addEventListener('dragover', onOver);
    window.addEventListener('drop', onDrop);
    return () => {
      window.removeEventListener('dragenter', onEnter);
      window.removeEventListener('dragleave', onLeave);
      window.removeEventListener('dragover', onOver);
      window.removeEventListener('drop', onDrop);
    };
  }, [api, branch]);

  const host = { path: app?.path ?? null, notice, reload: () => void reload(), change: () => setBrowse((shown) => !shown) };

  return (
    <RuntimeProvider runtime={runtime}>
      <App
        host={host}
        explorer={browse ? <Explorer api={api} onPick={(path) => void open(path)} /> : null}
        dropping={dropping}
      />
    </RuntimeProvider>
  );
}
