// Explorateur de dossiers : un `Tree` Fluent dont les niveaux arrivent du moteur (GET /fs) à l'ouverture d'un nœud.
// Le navigateur ne donne aucun chemin de système de fichiers — un sélecteur de fichiers ne livre que du contenu — :
// c'est le moteur, qui tourne sur la même machine, qui liste ses propres dossiers. Noms seulement, jamais de contenu.
// Chaque dossier qui est une app porte son bouton « Ouvrir » : la navigation et le choix restent deux gestes distincts.
import {
  Button,
  DialogActions,
  DialogBody,
  DialogContent,
  Spinner,
  Text,
  Tree,
  TreeItem,
  TreeItemLayout,
  type TreeOpenChangeData,
  type TreeOpenChangeEvent,
} from '@fluentui/react-components';
import { DocumentFolder20Regular, Folder20Regular } from '@fluentui/react-icons';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import type { Api, Folder } from './api';

/** La clé du niveau des racines (`Listing.path` vaut null quand le moteur liste les lecteurs). */
const ROOTS = '';

export function Explorer({ api, onPick, onClose }: { api: Api; onPick: (path: string) => void; onClose: () => void }) {
  // Enfants lus, par chemin du parent ('' pour les racines) ; une clé absente n'a pas encore été demandée
  const [levels, setLevels] = useState<Record<string, Folder[]>>({});
  const [open, setOpen] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);

  const read = useCallback(
    async (path: string | null) => {
      try {
        const listing = await api.browse(path);
        setLevels((levels) => ({ ...levels, [listing.path ?? ROOTS]: listing.folders }));
      } catch (e) {
        setError(e instanceof Error ? e.message : String(e));
      }
    },
    [api],
  );

  useEffect(() => {
    void read(null);
  }, [read]);

  // Un nœud ouvert qui n'a pas encore été lu est lu : c'est le chargement paresseux du Tree
  const onOpenChange = useCallback(
    (_event: TreeOpenChangeEvent, data: TreeOpenChangeData) => {
      const opened = Array.from(data.openItems).map(String);
      setOpen(opened);
      for (const path of opened) if (!(path in levels)) void read(path);
    },
    [levels, read],
  );

  const level = (key: string): ReactNode => {
    const folders = levels[key];
    if (!folders) return null;
    return folders.map((folder) => (
      <TreeItem key={folder.path} value={folder.path} itemType="branch">
        <TreeItemLayout
          iconBefore={folder.app ? <DocumentFolder20Regular /> : <Folder20Regular />}
          aside={
            folder.app
              ? {
                  children: (
                    <Button
                      size="small"
                      appearance="subtle"
                      onClick={(event) => {
                        event.stopPropagation(); // ouvrir sans refermer le nœud
                        onPick(folder.path);
                      }}
                    >
                      Ouvrir
                    </Button>
                  ),
                }
              : undefined
          }
        >
          <Text weight={folder.app ? 'semibold' : 'regular'}>{folder.name}</Text>
        </TreeItemLayout>
        <Tree>{level(folder.path)}</Tree>
      </TreeItem>
    ));
  };

  return (
    <DialogBody>
      <DialogContent>
        <div className="explorer">
          {error ? (
            <Text>{error}</Text>
          ) : ROOTS in levels ? (
            <Tree aria-label="Dossiers de la machine" size="small" openItems={open} onOpenChange={onOpenChange}>
              {level(ROOTS)}
            </Tree>
          ) : (
            <Spinner size="small" label="Lecture des dossiers…" />
          )}
        </div>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Fermer</Button>
      </DialogActions>
    </DialogBody>
  );
}
