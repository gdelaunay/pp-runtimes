// Accueil de la page : aucune app n'est branchée, il en faut une. Le navigateur ne pouvant pas donner un chemin de
// système de fichiers, on le colle dans le champ, on le choisit dans l'explorateur du moteur (`explorer.tsx`), ou on
// reprend une app déjà ouverte / récemment ouverte. Le chargement lui-même est au moteur : POST /app.
import {
  Button,
  Card,
  CardHeader,
  Dialog,
  DialogSurface,
  DialogTitle,
  FluentProvider,
  Input,
  Label,
  MessageBar,
  MessageBarBody,
  Spinner,
  Text,
} from '@fluentui/react-components';
import { Delete20Regular, FolderOpen20Regular } from '@fluentui/react-icons';
import { useState } from 'react';
import type { Api, AppInfo } from './api';
import { Explorer } from './explorer';
import { useTheme } from './theme';

const RECENT_KEY = 'pp-canvas.recent';
const RECENT_MAX = 8;

// Récents : le navigateur les garde (rien côté moteur, qui reste sans état sur ce point)
const readRecent = (): string[] => {
  if (typeof localStorage === 'undefined') return [];
  try {
    const read: unknown = JSON.parse(localStorage.getItem(RECENT_KEY) ?? '[]');
    return Array.isArray(read) ? read.filter((path): path is string => typeof path === 'string') : [];
  } catch {
    return [];
  }
};

const writeRecent = (path: string): string[] => {
  const recent = [path, ...readRecent().filter((each) => each !== path)].slice(0, RECENT_MAX);
  if (typeof localStorage !== 'undefined') localStorage.setItem(RECENT_KEY, JSON.stringify(recent));
  return recent;
};

export function Accueil({
  api,
  apps,
  notice,
  onOpen,
  onClose,
}: {
  api: Api;
  /** Apps déjà ouvertes par ce processus (d'autres onglets, ou `dev <app>` au lancement). */
  apps: AppInfo[];
  /** Ce que l'hôte a à dire avant toute ouverture (moteur injoignable, rechargement refusé). */
  notice: string | null;
  /** Charge le chemin et branche la page dessus ; lève l'erreur du moteur, affichée ici. */
  onOpen: (path: string) => Promise<void>;
  onClose: (id: string) => Promise<void>;
}) {
  const { theme } = useTheme();
  const [path, setPath] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [browse, setBrowse] = useState(false);
  const [recent, setRecent] = useState<string[]>(readRecent);

  async function submit(chosen: string): Promise<void> {
    const wanted = chosen.trim();
    if (!wanted || busy) return;
    setBusy(true);
    setError(null);
    try {
      await onOpen(wanted);
      setRecent(writeRecent(wanted));
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <FluentProvider theme={theme}>
      <div className="accueil">
        {notice && (
          <MessageBar intent="error">
            <MessageBarBody className="error" title={notice}>
              {notice}
            </MessageBarBody>
          </MessageBar>
        )}
        <Card className="picker">
          <CardHeader header={<Text weight="semibold" size={400}>Ouvrir une app</Text>} />
          <p className="hint">
            Le dossier dépaqueté d'une canvas app (celui qui contient <code>Src/*.pa.yaml</code>), produit par{' '}
            <code>pac unpack</code> sur le <code>.msapp</code> exporté de Studio. Le moteur le lit là où il tourne.
          </p>
          <div className="field">
            <Label htmlFor="app-path">Chemin de l'app</Label>
            <div className="row">
              <Input
                id="app-path"
                value={path}
                placeholder="C:\Dev\MaApp"
                disabled={busy}
                onChange={(_, data) => setPath(data.value)}
                onKeyDown={(event) => {
                  if (event.key === 'Enter') void submit(path);
                }}
              />
              <Button appearance="primary" disabled={busy || !path.trim()} onClick={() => void submit(path)}>
                Ouvrir
              </Button>
              <Button icon={<FolderOpen20Regular />} disabled={busy} onClick={() => setBrowse(true)}>
                Parcourir…
              </Button>
            </div>
          </div>
          {busy && <Spinner size="extra-tiny" label="Chargement…" labelPosition="after" />}
          {error && (
            <MessageBar intent="error">
              <MessageBarBody className="error" title={error}>
                {error}
              </MessageBarBody>
            </MessageBar>
          )}
        </Card>

        {apps.length > 0 && (
          <Card className="picker">
            <CardHeader header={<Text weight="semibold">Apps ouvertes</Text>} />
            <ul className="list">
              {apps.map((app) => (
                <li key={app.id} className="row">
                  <Button appearance="subtle" onClick={() => void submit(app.path)} title={app.path}>
                    <span className="ellipsis">{app.name}</span>
                  </Button>
                  <Button appearance="subtle" icon={<Delete20Regular />} aria-label={`Fermer ${app.name}`} onClick={() => void onClose(app.id)} />
                </li>
              ))}
            </ul>
          </Card>
        )}

        {recent.length > 0 && (
          <Card className="picker">
            <CardHeader header={<Text weight="semibold">Récents</Text>} />
            <ul className="list">
              {recent.map((each) => (
                <li key={each}>
                  <Button appearance="subtle" onClick={() => void submit(each)} title={each}>
                    <span className="ellipsis">{each}</span>
                  </Button>
                </li>
              ))}
            </ul>
          </Card>
        )}

        <Dialog open={browse} onOpenChange={(_, data) => setBrowse(data.open)}>
          <DialogSurface className="browser">
            <DialogTitle>Choisir un dossier</DialogTitle>
            <Explorer
              api={api}
              onClose={() => setBrowse(false)}
              onPick={(chosen) => {
                setBrowse(false);
                setPath(chosen);
                void submit(chosen);
              }}
            />
          </DialogSurface>
        </Dialog>
      </div>
    </FluentProvider>
  );
}
