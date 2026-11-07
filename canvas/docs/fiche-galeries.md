# Fiche de tests : identité des lignes de galerie

Comment Power Apps suit une ligne de galerie (sélection, saisies) quand ses lignes bougent, relevé dans Studio. Reproduit par le runtime ([support](support.md#galeries), [moteur](engine/controls.md#galeries)) et vérifié par les cas « Sélection d'une galerie… » et « Saisie dans une ligne de galerie… » des apps de test Runtime et Donnees.

## Où vérifier

Environnement **Développement** (`https://dev-gd.crm12.dynamics.com`, profil PAC « Sandbox Perso »), app de test dans la solution **PpTestPush**.

App : une collection, pas de source de données.

- `App.OnStart` : `ClearCollect(colItems, {Id: 1, Nom: "A"}, {Id: 2, Nom: "B"}, {Id: 3, Nom: "C"}, {Id: 4, Nom: "D"}, {Id: 5, Nom: "E"})`, `Set(varDesc, false)`.
- `galItems.Items` : `SortByColumns(colItems, "Nom", If(varDesc, SortOrder.Descending, SortOrder.Ascending))`.
- Dans le modèle : `lblNom` (`ThisItem.Nom`), `txtSaisie` (TextInput, `Default` vide).
- Hors galerie : `lblSel` (`galItems.Selected.Nom`), `btnTri` (`Set(varDesc, !varDesc)`), `btnSuppr` (`Remove(colItems, First(colItems))`), `btnAjout` (`Collect(colItems, {Id: 0, Nom: "0"})`, trié en tête).

## Cas

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 1 | Sélectionner D (ligne 4), `btnTri` | `lblSel` : D (enregistrement), ou B (nouvelle ligne 4) ? | **D** : enregistrement |
| 2 | Sélectionner D (ligne 4), `btnSuppr` (retire A) | `lblSel` : D, ou E (nouvelle ligne 4) ? | **D** : enregistrement |
| 3 | Sélectionner D, `btnAjout` | `lblSel` : D, ou C (nouvelle ligne 4) ? | **D** : enregistrement |
| 4 | Sélectionner la ligne sélectionnée, puis `btnSuppr` jusqu'à la retirer | `lblSel` : `Default`, première ligne, vide ? | **E** : la ligne qui prend la même position (ligne 2) ; ni `Default`, ni première ligne, ni vide |
| 5 | Taper « x » dans `txtSaisie` de B (ligne 2), sans valider, `btnTri` | « x » suit B, reste en ligne 2, ou est effacé ? | **suit B** (ligne 4) |
| 6 | Même chose, `btnSuppr` (retire A) | « x » suit B (désormais ligne 1), ou reste en ligne 2 (C) ? | **suit B** (ligne 1) |

Relevé en Play (aperçu Studio) le 2026-11-07 ; app publiée non testée. Cas 4 : E est à la fois le suivant et la même position, un test avec une suppression au milieu d'une liste plus longue départagerait. Après un `ClearCollect`, la sélection reste à la position (enregistrements recréés).

Règle : Power Apps suit l'enregistrement tant qu'il existe, pour la sélection comme pour les saisies ; s'il a disparu (supprimé, ou recréé par `ClearCollect`), la sélection reste à la même position. Pour une collection, l'identité est l'enregistrement lui-même, pas un champ (`Id` identique après `ClearCollect`, position gardée).

## Cas complémentaires

Même app, deux ajouts.

**Cas 4 bis** (collection) : `btnHuit` : `ClearCollect(colItems, {Id: 1, Nom: "A"}, {Id: 2, Nom: "B"}, {Id: 3, Nom: "C"}, {Id: 4, Nom: "D"}, {Id: 5, Nom: "E"}, {Id: 6, Nom: "F"}, {Id: 7, Nom: "G"}, {Id: 8, Nom: "H"})`, `btnSupprC` : `Remove(colItems, LookUp(colItems, Nom = "C"))`, `btnSupprSel` : `Remove(colItems, galItems.Selected)`.

**Cas 7** (Dataverse) : table **Projets** (`pptst_ppprojet`), colonne `pptst_nom`. Créer 5 lignes dédiées « GAL A » à « GAL E » (ne pas toucher aux lignes DATA-…), les supprimer à la fin.

- `galProjets.Items` : `SortByColumns(Filter(Projets, StartsWith(pptst_nom, "GAL")), "pptst_nom")`, `lblNomP` dans le modèle.
- `lblSelP` : `galProjets.Selected.pptst_nom`.
- `btnPatchAutre` : `Patch(Projets, LookUp(Projets, pptst_nom = "GAL A"), {pptst_nom: "GAL Z"})` (GAL A passe en fin de tri, les autres remontent).
- `btnRemettre` : `Patch(Projets, LookUp(Projets, pptst_nom = "GAL Z"), {pptst_nom: "GAL A"})`, à lancer avant chaque cas si besoin.
- `btnRefresh` : `Refresh(Projets)`.
- `btnPatchSel` : `Patch(Projets, galProjets.Selected, {pptst_nom: galProjets.Selected.pptst_nom & "+"})`.

(Noms de colonne logiques : prendre le nom affiché que Studio propose s'il refuse `pptst_nom`.)

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 4 bis | `btnHuit`, sélectionner E (ligne 5), `btnSupprC`, puis `btnSupprSel` | Après `btnSupprC` : E ? Après `btnSupprSel` : F (même position 4), ou autre ? | `btnSupprC` : **E** reste sélectionné ; `btnSupprSel` : **F** (position 4, aussi le suivant). `Remove(colItems, galItems.Selected)` ne retire rien (avertissement de type : l'enregistrement de la galerie porte les champs des contrôles) ; testé avec `Remove(colItems, LookUp(colItems, Nom = galItems.Selected.Nom))` |
| 7a | Sélectionner GAL D (ligne 4), `btnPatchAutre` | `lblSelP` : GAL D (désormais ligne 3), ou E (nouvelle ligne 4) ? | **GAL D** : enregistrement |
| 7b | Sélectionner GAL D (ligne 4) ; dans un autre onglet (données de la table dans make.powerapps.com), renommer GAL A en « GAL Z » ; revenir, `btnRefresh` | `lblSelP` : GAL D (clé primaire, lignes relues), ou E (position 4) ? | **GAL D** : clé primaire, la galerie relue garde la sélection (GAL D passe en ligne 3) |
| 7c | Sélectionner GAL C, `btnPatchSel` | `lblSelP` : « GAL C+ » (même ligne), ou autre ? | **GAL C+** : même ligne |

Règle confirmée : la clé primaire identifie une ligne de table, y compris relue par `Refresh`.

À relever encore : l'app publiée (relevés faits en Play) ; `Remove(colItems, galItems.Selected)` refusé par Studio (incompatibilité de type, `Selected` porte les champs des contrôles), comportement du runtime à vérifier.
