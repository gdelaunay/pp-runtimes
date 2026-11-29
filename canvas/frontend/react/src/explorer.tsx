// Explorateur de dossiers, posé dans le panneau flottant de gauche (« Changer d'app » dans le bandeau) : on
// navigue niveau par niveau (GET /fs), les miettes ramènent en arrière, et le navigateur garde en mémoire le
// dernier dossier visité. Le Tree est tombé : une liste par niveau suffit, le reste est dans le chemin.
import { Breadcrumb, BreadcrumbButton, BreadcrumbDivider, BreadcrumbItem, Button, Spinner, Text } from '@fluentui/react-components';
import { AppGeneric20Regular } from '@fluentui/react-icons/svg/app-generic';
import { Archive20Regular } from '@fluentui/react-icons/svg/archive';
import { DocumentFolder20Regular } from '@fluentui/react-icons/svg/document-folder';
import { Folder20Regular } from '@fluentui/react-icons/svg/folder';
import { Open20Regular } from '@fluentui/react-icons/svg/open';
import { useCallback, useEffect, useState } from 'react';
import { HostUnreachable, type Api, type Listing } from './api';
import { tr } from './i18n';

const LAST_DIR_KEY = 'pp-canvas-runtime.lastDir';

// Le dernier dossier visité, si le navigateur l'a ; illisible ou absent, on part des racines
function lastDir(): string | null {
  try {
    const stored = typeof localStorage === 'undefined' ? null : localStorage.getItem(LAST_DIR_KEY);
    return stored && /^([A-Za-z]:[\\/]|\/|\\.)/.test(stored) ? stored : null;
  } catch {
    return null;
  }
}

const remember = (path: string): void => {
  try {
    localStorage?.setItem(LAST_DIR_KEY, path);
  } catch {
    /* navigation privée ou quota : rien de sérieux */
  }
};

// Aux racines, aucun dossier à retenir : on oublie le dernier, pour ne pas rejouer un chemin disparu à chaque ouverture.
const forget = (): void => {
  try {
    localStorage?.removeItem(LAST_DIR_KEY);
  } catch {
    /* idem */
  }
};

export interface Crumb {
  label: string;
  /** `null` : la liste des racines (au-dessus du disque courant). */
  path: string | null;
}

/** Les miettes d'un chemin absolu : la racine « / » d'abord (elle remonte au-dessus du disque), puis les segments. */
export function crumbsOf(path: string | null): Crumb[] {
  const root: Crumb = { label: '/', path: null };
  if (!path) return [root];
  const sep = path.includes('\\') ? '\\' : '/';
  const parts = path.split(/[\\/]+/).filter(Boolean);
  if (!parts.length) return [root];
  const drive = /^[A-Za-z]:$/.test(parts[0] ?? '');
  const absolute = path.startsWith(sep) ? sep : '';
  return [root, ...parts.map((part, i) => ({
    label: part,
    // « C: » seul serait relatif au courant du lecteur : la miette disque porte le séparateur
    path: drive && i === 0 ? part + sep : absolute + parts.slice(0, i + 1).join(sep),
  }))];
}

// Cette version de `react-breadcrumb` ne tronque pas (pas de `maxBreadcrumbItems`) : racine ou disque, puis « … »
// (cliquable : le premier niveau caché), puis les trois derniers segments au plus.
const HIDDEN = '…';

export function displayed(crumbs: Crumb[]): (Crumb | typeof HIDDEN)[] {
  if (crumbs.length <= 4) return crumbs;
  return [crumbs[0]!, HIDDEN, ...crumbs.slice(-3)];
}

export function Explorer({ api, onPick }: { api: Api; onPick: (path: string) => void }) {
  const [listing, setListing] = useState<Listing | null>(null);
  const [error, setError] = useState<string | null>(null);
  // injoignable : « reprendre aux racines » ne ferait que retenter la même chose — pas de bouton dans ce cas
  const [unreachable, setUnreachable] = useState(false);

  // La lecture : ses réponses posent l'état depuis les callbacks, jamais pendant le rendu
  const browse = useCallback(
    (path: string | null) => {
      api
        .browse(path)
        .then((read) => {
          setListing(read);
          if (read.path) remember(read.path);
          else forget();
        })
        .catch((e: unknown) => {
          setUnreachable(e instanceof HostUnreachable);
          setError(e instanceof Error ? e.message : String(e));
        });
    },
    [api],
  );

  // Navigation : l'état repart de zéro, puis la lecture ; au montage, l'état initial est déjà vide
  const go = useCallback(
    (path: string | null) => {
      setError(null);
      setUnreachable(false);
      setListing(null);
      browse(path);
    },
    [browse],
  );

  useEffect(() => {
    browse(lastDir());
  }, [browse]);

  return (
    <div className="explorer">
      {listing && (
        <nav aria-label={tr`Chemin exploré`}>
          <Breadcrumb>
            {displayed(crumbsOf(listing.path)).map((crumb, i, all) => {
              const hidden = crumb === HIDDEN;
              const current = !hidden && i === all.length - 1;
              return (
                <BreadcrumbItem key={hidden ? HIDDEN : `${crumb.path ?? ''}:${crumb.label}`}>
                  {i > 0 && <BreadcrumbDivider />}
                  <BreadcrumbButton
                    // dossier courant : `aria-current`, mais aspect et couleur normaux, cliquable comme les autres
                    aria-current={current ? 'page' : undefined}
                    title={hidden ? listing.path ?? undefined : crumb.path ?? undefined}
                    onClick={hidden ? () => go(crumbsOf(listing.path)[1]?.path ?? null) : () => go(crumb.path)}
                  >
                    {hidden ? HIDDEN : crumb.label}
                  </BreadcrumbButton>
                </BreadcrumbItem>
              );
            })}
          </Breadcrumb>
        </nav>
      )}
      {error ? (
        <div className="pair">
          <Text>{error}</Text>
          {!unreachable && (
            <Button appearance="subtle" size="small" onClick={() => go(null)}>
              {tr`Reprendre aux racines`}
            </Button>
          )}
        </div>
      ) : !listing ? (
        <Spinner size="small" label={tr`Lecture des dossiers…`} />
      ) : (
        <ul className="folderlist">
          {listing.folders.map((folder) => (
            <li key={folder.path} className="folderrow">
              <Button
                appearance="transparent"
                size="small"
                className="foldername"
                // les apps ouvrables se voient sans hover : icône à la couleur de la marque, comme un lien survolé ;
                // un package (.msapp) a sa propre icône — un fichier, pas un dossier
                icon={
                  folder.package
                    ? folder.name.toLowerCase().endsWith('.zip')
                      ? <Archive20Regular style={{ color: 'var(--colorBrandForeground1)' }} />
                      : <AppGeneric20Regular style={{ color: 'var(--colorBrandForeground1)' }} />
                    : folder.app
                      ? <DocumentFolder20Regular style={{ color: 'var(--colorBrandForeground1)' }} />
                      : <Folder20Regular />
                }
                title={folder.path}
                onClick={() => (folder.package ? onPick(folder.path) : go(folder.path))}
              >
                <Text weight={folder.app ? 'semibold' : 'regular'} className="ellipsis">
                  {folder.name}
                </Text>
              </Button>
              {folder.app && (
                <Button appearance="subtle" size="small" icon={<Open20Regular />} iconPosition="after" title={tr`Ouvrir ${folder.name}`} onClick={() => onPick(folder.path)}>
                  {tr`Ouvrir`}
                </Button>
              )}
            </li>
          ))}
          {!listing.folders.length && <Text>{tr`Vide.`}</Text>}
        </ul>
      )}
    </div>
  );
}
