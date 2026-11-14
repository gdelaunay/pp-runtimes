# Reprise — runtime canvas, chantier DELTA

État au moment de la coupure. Dépôt : `pp-runtimes`, travail dans `canvas/` (moteur C# `engine/`, front React `frontend/react/`).

## Règles de travail (CLAUDE.md global + mémoire)
- Pas de sous-agents sauf demande explicite. Pas de commit sans confirmation. Jamais de `Co-Authored-By`.
- Modifier les fichiers avec `Edit` / `Write`, jamais par scripts Python/Node/sed.
- Réponses courtes, doc au présent (pas d'historique), pas de rétro-compatibilité.

## Fait
- Commit `60a8aae` : tout le DELTA traité (catalogue, galeries, `DataTable`, `ModernDataGrid`, formulaires, classiques, survol/appui, géométrie, `FluidGrid`).
- **Non commité depuis** (tests moteur ciblés verts, suite complète non relancée après ces changements) :
  - `Slider` : survol de piste, partie parcourue et poignée (`slider.tsx`).
  - `ModernDataGrid` : variante de colonne passée au front (`render.tsx`, `view.ts`) ; colonne `Boolean`/`Button` vide sans `FieldVariantName` ; devise triée écrite « 12.5 » ; annonce « N élément(s) sélectionné(s) non affiché(s) » ; « tout cocher » limité aux lignes affichées (`modern-grid.tsx`).
  - `ComboBox` classique : `SearchText` saisi (`input`) et gardé après fermeture (`Runtime.Events.cs` autorise la saisie, `choices.tsx` via `useField`).
  - Tests moteur ajoutés dans `engine/tests/DataTableTests.cs` (`ComboSearchText`, `ToggleDefaultAppliesWhenDisabled`) et fixture `Tables` (`cbA`, `tgDis`).
  - Docs : `docs/support.md` à jour, `DELTA.md` réduit au reste.

## À faire en premier
1. Relancer les suites : `dotnet test engine` (depuis `canvas/`, ~2 min 30) et, dans `canvas/frontend/react`, `npx tsc --noEmit` puis `npx vitest run`. Dernier état connu : 433 tests moteur, 198 front, tous verts avant les changements non commités.
2. Si vert : proposer à l'utilisateur de commiter (message en français, style `feat(canvas) : …`).

## Reste (voir `DELTA.md`)
Tout demande un relevé ou une décision : fond des lignes cochées (`SelectionFill`), pas horizontal de `Radio`, poignée 24×24 du `Slider`, structure `Circle`/`Arrow`, liste des années du `DatePicker`, `Attachments` et `AddMedia` (modèle moteur), `DataGrid` classique. Plus une vérification au navigateur de l'appui tenu hors boîte.

## Pièges connus
- `controls.json` est une copie générée par pp-toolkit dont les données sont parfois fausses : on le corrige ici (note dans `canvas/ROADMAP.md`).
- Un test (`ContentLanguage` de `render.test.tsx`) rend l'écran entier par contrôle : son délai est porté à 20 s.
- Une formule sans `ThisItem` est publiée sans suffixe de ligne (valeur commune) : tester `props["ctrl.Prop"]`, pas `ctrl.Prop#@1`.
- Les identités de lignes sans clé (`@n`) sont numérotées dans l'ordre : `Recreated` (`Runtime.Galleries.cs`) s'en sert pour détecter un `Items` recréé.
- Pas de rendu réel vérifié : aucune des mesures n'a été contrôlée visuellement dans un navigateur.
