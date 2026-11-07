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

## Selected et les contrôles du modèle

Relevé au cas 4 bis : `Remove(colItems, galItems.Selected)` donne un avertissement de type et ne retire rien. Reproduit par le runtime (cas « Contrôles du modèle dans Selected », « Remove et Patch d'une collection avec Selected », et `Remove` par `Selected` dans « Sélection d'une galerie par la clé primaire »), sauf l'avertissement de Studio et le texte de sa bannière.

Même app, `btnHuit` puis sélectionner C avant chaque cas (C retiré : relancer `btnHuit`).

- `lblCtrl` : `galItems.Selected.txtSaisie.Text`.
- `btnRemoveSel` : `Remove(colItems, galItems.Selected)`.
- `btnSupprLigne` dans le modèle : `Remove(colItems, ThisItem)`.
- `btnPatchSelCol` : `Patch(colItems, galItems.Selected, {Nom: "C+"})`.
- `btnRemoveSelP` (galerie Dataverse du cas 7, une ligne « GAL X » créée pour l'occasion) : `Remove('Projets pp', galProjets.Selected)`.

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 8a | Taper « y » dans `txtSaisie` de C, sans valider | `lblCtrl` accepté par Studio ? Affiche « y » ? Quels champs l'IntelliSense propose après `galItems.Selected.` ? | Accepté par Studio, aucun avertissement ; affiche **« y »**. IntelliSense : `Nom`, `btnSupprLigne`, `Id`, `lblNom`, `txtSaisie` |
| 8b | `btnRemoveSel` | Texte exact de l'avertissement ; C retiré ou non ; `Errors(colItems)` ou notification ? | Avertissement : « Type incompatible. La collection ne peut pas contenir de valeurs de ce type. ». Au clic : bannière d'erreur « L'enregistrement spécifié est introuvable. », **C non retiré**. `Errors(colItems)` non lu |
| 8c | `btnSupprLigne` sur la ligne C | Avertissement ? C retiré ? | Aucun avertissement ; **C retiré**, sans notification (la sélection passe à D) |
| 8d | `btnPatchSelCol` | Avertissement ? C devient « C+ », ou ligne ajoutée, ou rien ? | Aucun avertissement ; **C devient « C+ »** (même ligne, aucune ajoutée), sans notification |
| 8e | Sélectionner GAL X, `btnRemoveSelP` | Avertissement ? GAL X supprimée ? | Aucun avertissement ; **GAL X supprimée** (vérifié dans la table), sans notification |

## Collect et Update avec Selected

Reproduit par le runtime (cas « Collect et Update d'une collection avec Selected »), valeurs des contrôles copiées au moment du `Collect` comprises (9d).

Même app, `btnHuit` puis sélectionner C avant chaque cas.

- `btnCollectSel` : `Collect(colItems, galItems.Selected)`.
- `btnPanier` : `Collect(colPanier, galItems.Selected)` (collection qui n'existe nulle part ailleurs).
- `btnUpdateSel` : `Update(colItems, galItems.Selected, {Id: 3, Nom: "C2"})`.
- `galPanier` (galerie à côté) : `Items` = `colPanier`, `lblPanier` dans le modèle : `ThisItem.Nom`.

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 9a | `btnCollectSel` | Avertissement (texte exact) ? Ligne ajoutée (C en double) ? Bannière ? | Aucun avertissement (aucun soulignement dans la formule). **C ajoutée en double** (A, B, C, C, D, E…), aucune bannière |
| 9b | `btnPanier` | Avertissement ? Ligne ajoutée à `colPanier` (`galPanier` affiche C) ? Colonnes proposées par l'IntelliSense après `First(colPanier).` (Nom, Id seulement, ou aussi lblNom, txtSaisie…) ? | Aucun avertissement. **Ligne ajoutée** : `galPanier` affiche C, aucune bannière. IntelliSense après `First(colPanier).` : `btnSupprLigne`, `Id`, `lblNom`, `Nom`, `txtSaisie` (donc aussi les contrôles du modèle) |
| 9c | `btnUpdateSel` | Avertissement ? C remplacé par C2 ? Bannière ? | Aucun avertissement. **Rien ne change** : C n'est pas remplacé par C2 (cliqué deux fois), aucune bannière |

Valeurs des colonnes de contrôles dans `colPanier` : `lblPanierTxt` (hors galerie) : `First(colPanier).txtSaisie.Text` ; `btnViderPanier` : `Clear(colPanier)`.

| # | Étapes | Question | Résultat (Play) |
|---|---|---|---|
| 9d | `btnViderPanier` ; sélectionner C, taper « y » dans son `txtSaisie`, `btnPanier` ; puis taper « z » dans le même `txtSaisie` | `lblPanierTxt` après `btnPanier` : « y » ? Après « z » : « z » (lien vers le contrôle) ou « y » (copie au moment du Collect) ? | Après `btnPanier` : **« y »**. Après « z » (saisie remplacée, `lblCtrl` passe à « z ») : **« y »**, copie au moment du `Collect` |
