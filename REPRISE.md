# Reprise (fichier transitoire : relire, puis supprimer)

## Mission
Développer ce qui découle des relevés : `RELEVES-STUDIO.md` et `RELEVES-DOM.md`, consignes dans `RELEVES-A-FAIRE.md`, plan dans `canvas/ROADMAP.md`.

## Méthode
- Un item = un commit : résumé + message proposé, **attendre l'OK** avant de committer (pas de trailer Co-Authored-By).
- Chaque item : code + test + docs (`canvas/docs/support.md`…), retirer l'item de `canvas/ROADMAP.md` et sa section de `RELEVES-A-FAIRE.md` une fois fini.
- Supposition ou écart non relevé → `NOUVEAUX-RELEVES.md`.
- Avant chaque item : relire la section des deux rapports + l'état du code.
- Tests : `cd canvas && dotnet test engine` ; front : `cd canvas/frontend/react && npx vitest run && npm run typecheck && npx eslint src`.
- Fins de ligne : docs, `testdata.ts`, `browser.test.tsx`… sont en CRLF ; un script qui réécrit un fichier doit garder ses fins de ligne.
- Mode `Verify` du moteur : une galerie sur une table calculée (`AddColumns(Sequence…)`) change d'identités de lignes à chaque évaluation sans cache ; pour tester un état par ligne (saisie, hauteur), passer par une collection.

## Fait
- Lot 1 ; lot 2 : GroupContainer (da649bd) ; AutoHeight mesuré par le front et lu en formule (cb70b58, message `heights`, `measure.ts`).
- **Galerie rendue : prête, non committée, en attente de l'OK.** Suites vertes (moteur 410, front 152, typecheck, eslint). Message proposé :
  `feat(canvas) : galerie rendue (lignes virtualisées, fenêtre et VisibleIndex, Default, clics ligne/contrôle, a11y list/listitem, relevé Screen10)`
  Contenu : `Layout` par variante de Gallery dans `reference/controls.json` ; moteur `TemplateHeight`/`TemplateWidth`, `VisibleIndex` (atome `w:`), fenêtre initiale sur `Default`, marge de publication 10 (`DefaultWindow` 40) ; front `views/classic/` (dossier), `gallery.tsx` (`GalleryView`), repli des valeurs de modèle sans ligne dans `useTarget`, prop `template` ; fixture `Galeries`, `GalleryTests` ; docs et `NOUVEAUX-RELEVES.md` (§ Galeries).

## Reste
1. Galerie, hauteur flexible : pas d'une ligne = bas du contenu (max `Y + Height` des contrôles de la ligne) + `TemplatePadding` (relevé galF : 81 / 122 / 164 / 185, `RELEVES-DOM.md` § Gallery), en s'appuyant sur la mesure AutoHeight ; décalages cumulés dans `GalleryView` (aujourd'hui pas fixe, `visibleRows`).
2. Galerie, `ShowNavigation`/`NavigationStep` (boutons natifs « Afficher les éléments suivants » / « précédents », pas d'un `TemplateSize` × `NavigationStep`, relevé) et `WrapCount`. Puis retirer Gallery du ROADMAP et de `RELEVES-A-FAIRE.md`.
3. Form/DataCard, puis DataTable et ModernDataGrid (`RELEVES-STUDIO.md` § Form / DataCard, § DataTable et ModernDataGrid, § Formulaire : Layout).
4. Lot 3 : classiques restants (états, a11y), table des 180 icônes (`canvas/reference/icons-rendered.json`).
