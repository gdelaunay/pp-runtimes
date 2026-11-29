// Le catalogue des contrôles vient du paquet `Pp.Canvas` (contentFiles, `PackageCopyToOutput`) : il est
// copié dans la sortie du projet .NET qui le référence, `canvas/engine/src`. Le front ne le lit jamais
// à l'exécution — il ne projette que ce que publie le moteur — mais ses tests de conformance comparent
// leurs clés aux types réels du catalogue, donc ils lisent le fichier restauré.
//
// `dotnet build ../../engine/src` (depuis `canvas/frontend/react`) le pose ; `PP_CANVAS_CATALOG` donne
// un chemin explicite (une autre configuration de build, une autre machine).
import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

type Entree = { family?: string; inputs?: Record<string, { values?: string[] }> };
export type Catalogue = Record<string, Entree>;

const ICI = (relatif: string) => fileURLToPath(new URL(relatif, import.meta.url));

const CANDIDATS = [
  process.env.PP_CANVAS_CATALOG && resolve(process.env.PP_CANVAS_CATALOG),
  ICI('../../../engine/src/bin/Debug/net10.0/reference/controls.json'),
  ICI('../../../engine/src/bin/Release/net10.0/reference/controls.json'),
].filter((c): c is string => Boolean(c));

export function catalogPath(): string {
  const trouve = CANDIDATS.find((c) => existsSync(c));
  if (!trouve) {
    throw new Error(
      'cataloge introuvable : `reference/controls.json` vient du paquet Pp.Canvas — lancer `dotnet build ../../engine/src` depuis `canvas/frontend/react`, ou donner le chemin du fichier à `PP_CANVAS_CATALOG`',
    );
  }
  return trouve;
}

export function readCatalog(): Catalogue {
  return JSON.parse(readFileSync(catalogPath(), 'utf-8')) as Catalogue;
}
