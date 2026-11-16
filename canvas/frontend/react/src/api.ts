// L'hôte qui sert cette page (le runtime de dev) : ouvrir une app par son chemin, lister celles qui sont ouvertes,
// explorer les dossiers. HTTP, à part du protocole WebSocket qui, lui, ne porte que l'état de l'app choisie
// (docs/fr/protocol.md) : choisir une app est une préoccupation d'hôte, pas de l'app.

/** Une app ouverte par le moteur : son id passe dans `/ws/<id>` et `/media/<id>/<nom>`. */
export interface AppInfo {
  id: string;
  name: string;
  path: string;
  /** Ouverture, en ISO. */
  loaded: string;
}

/** Un dossier de l'explorateur ; `app` : le moteur sait l'ouvrir (dossier avec `Src/*.pa.yaml`, ou fichier
 * `.msapp` — alors `package` vrai : on n'y descend pas, on l'ouvre). */
export interface Folder {
  name: string;
  path: string;
  app: boolean;
  package?: boolean;
}

/** Un niveau de l'explorateur : `path` nul pour la liste des racines. */
export interface Listing {
  path: string | null;
  parent: string | null;
  folders: Folder[];
}

/** Le refus du moteur (chemin qui n'est pas une app, dossier illisible) : son message, à afficher tel quel. */
export class HostError extends Error {}

/** L'hôte est injoignable (pas de réponse du tout) : une reprise aux racines n'y changerait rien. */
export class HostUnreachable extends HostError {}

export interface Api {
  apps(): Promise<AppInfo[]>;
  open(path: string): Promise<AppInfo>;
  /** .msapp déposé : octets bruts au moteur, nom dans X-File-Name. */
  upload(file: File): Promise<AppInfo>;
  reload(id: string): Promise<AppInfo>;
  close(id: string): Promise<void>;
  browse(path?: string | null): Promise<Listing>;
}

/** `fetch` est injectable (tests) ; les URL sont relatives : la page est servie par le moteur, ou proxifiée par Vite. */
export function createApi(impl: typeof fetch = fetch): Api {
  async function call<T>(url: string, init?: RequestInit): Promise<T> {
    let response: Response;
    try {
      response = await impl(url, init);
    } catch (cause) {
      // pas de réponse du tout : la message brut du navigateur, comme le statut brut d'un refus (502…)
      throw new HostUnreachable(cause instanceof Error ? cause.message : String(cause));
    }
    const text = await response.text();
    if (!response.ok) throw new HostError(errorOf(text) ?? `${response.status} ${response.statusText}`);
    return (text ? JSON.parse(text) : undefined) as T;
  }

  const json = { headers: { 'Content-Type': 'application/json' } };
  return {
    apps: () => call<AppInfo[]>('/app'),
    open: (path) => call<AppInfo>('/app', { method: 'POST', ...json, body: JSON.stringify({ path }) }),
    upload: (file) =>
      call<AppInfo>('/app/upload', {
        method: 'POST',
        headers: { 'Content-Type': 'application/octet-stream', 'X-File-Name': encodeURIComponent(file.name) },
        body: file,
      }),
    reload: (id) => call<AppInfo>(`/app/${encodeURIComponent(id)}/reload`, { method: 'POST' }),
    close: (id) => call<void>(`/app/${encodeURIComponent(id)}`, { method: 'DELETE' }),
    browse: (path) => call<Listing>(path ? `/fs?path=${encodeURIComponent(path)}` : '/fs'),
  };
}

/** Le champ `error` d'une réponse refusée, si elle en porte un et qu'elle est en JSON. */
function errorOf(text: string): string | null {
  try {
    const body: unknown = JSON.parse(text);
    return body && typeof body === 'object' && typeof (body as { error?: unknown }).error === 'string'
      ? (body as { error: string }).error
      : null;
  } catch {
    return null;
  }
}
