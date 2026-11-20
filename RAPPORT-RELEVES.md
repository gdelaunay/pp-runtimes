# Rapport de relevés — parité

Date : 2026-11-19 · Environnements : gd-dev (A à C) et GOULWEN-DEV (D) · Navigateur/langue : Chrome ; A, B1, B2, C1, C3, C4 (valeurs), C5 relevés en anglais (langue sans effet sur les valeurs) ; B3, B4, C2, noms de C4 relevés en fr-FR · App(s) : « Relevés parité » (`scrA`, `scrB`, `scrC`), « Relevés » (`scrPJ`)

## A. Size des modernes

| Contrôle | `Size` (Studio) | `font-size` du texte | Remarque |
|---|---|---|---|
| a1 ModernTextInput | 14 | 14px | `Value` refusé (PA2108) : retiré ; texte relevé sur l'invite (`input`) |
| a2 ModernNumberInput | 14 | 14px | `Value` refusé : retiré ; valeur affichée « 0 » |
| a3 ModernDropdown | 14 | 14px | `input`, invite vide |
| a4 ModernCombobox | 14 | 14px | invite « Rechercher des éléments » |
| a5 ModernDatePicker | 14 | 14px | `SelectedDate` refusé : retiré ; invite « Sélectionnez une date » |
| a6 ModernCheckbox | 0 | 14px (libellé) | |
| a7 ModernToggle | 0 | 14px (libellé) | |
| a8 ModernRadio | 14 | 14px (« Un ») | |
| a9 ModernText | 15 | 15px | nœud `pre` |
| a10 ModernTabList | 14 | 14px (« Un ») | |

## B1. Header

| Style | fond de la barre | couleur du titre | Verdict |
|---|---|---|---|
| Light | rgb(235, 243, 252) | rgb(17, 94, 163) | ❌ (hypothèse : blanc / 36,36,36) |
| Neutral | rgb(255, 255, 255) | rgb(36, 36, 36) | ❌ sur le fond (hypothèse : 245,245,245) ; titre ✅ |

`Style` posé en texte (`="Light"`, `="Neutral"`), accepté par Studio.

## B2. Toolbar

| Cas | Valeur | Verdict |
|---|---|---|
| padding Small | 0px 4px | ✅ |
| padding Medium (défaut) | 4px 8px (b5, qui ne change que la police) | ✅ |
| padding Large | 4px 20px | ✅ |
| b5 font-size / font-weight / font-style | 18px / 700 / italic | ✅ |

## B3. ModernDataGrid date-heure

| Texte de la cellule | Verdict |
|---|---|
| `mercredi 30 septembre 2026 15:47:35` (colonne « Créé le » ; colonne « Date » : `mercredi 30 septembre 2026 00:00:00`) | ➕ format long avec jour de semaine et secondes, pas « 1 janvier 2026 08:30 » |

Remarque : la grille `Table({d: DateTime(…)})` donne des cellules vides au player, en colonne collée (`Variant: DateTime`, `FieldVariantName: ="dateTimeColumn"`) comme en colonne de texte du volet Champs (qui ne propose pas de type date-heure). Les cellules ne se remplissent qu'avec une source de données (table Dataverse « Absence », ajoutée à la main) ; les colonnes sont alors `ModernDataGridColumn@1.2.0`, `Variant: DateTime`, `FieldVariantName: ="dateTimeColumn"`, `Text: =Text(ThisItem.'Créé le',DateTimeFormat.LongDateTime)`. Le format lu est celui de `LongDateTime` ; non relevé : le même champ sans `Text`.

## B4. ModernDatePicker noms accessibles

| Contrôle | nom du champ | nom du bouton calendrier | Verdict |
|---|---|---|---|
| b7 (sans date) | Choisir | Choisir | ✅ |
| b8 (15/03/2025) | Choisir (valeur « samedi 15 mars 2025 ») | samedi 15 mars 2025 | ✅ |

Remarque : `SelectedDate` refusé par Studio ; b8 posé avec `DefaultDate: =Date(2025, 3, 15)`.

## C1. ComboBox, ligne « Deux »

| État | background-color | color |
|---|---|---|
| repos | rgb(255, 255, 255) | rgb(0, 0, 0) |
| survol | rgb(207, 228, 250) | rgb(0, 0, 0) |
| appui | rgb(207, 228, 250) (inchangé depuis le survol) | rgb(0, 0, 0) |

`HoverFill` = `App.Theme.Colors.Lighter70` · `PressedFill` = `App.Theme.Colors.Darker30` (formules ; leurs rgb ne sont pas relevés) · Verdict : survol ≠ repos ; égalité avec `HoverFill` non vérifiée (rgb de `Lighter70` non lu) ; à l'appui, ❌ la ligne ne prend pas `PressedFill` : aucun changement de style entre `mousedown` et `mouseup` (appui de 140 ms, style échantillonné à chaque image).

Remarques : le survol est relevé par un survol trusted, l'appui par `mousedown`/`mouseup` trusted (glisser-déposer sur la ligne) avec un échantillonneur de `getComputedStyle` ; un `mousedown` synthétique ne change rien. Appui relevé sur une ComboBox `Classic/ComboBox@2.4.0` collée dans « Relevés D » (GOULWEN-DEV), ligne non choisie d'index 1 (texte vide : `Items` non appliqué à cette copie), pas sur « Deux » de « Relevés parité ».

## C2. Attachments, focus

| Valeur | Relevé |
|---|---|
| fond du lien au focus | rgb(56, 96, 178) (le `div` du bouton ; texte du lien rgb(255, 255, 255)) |
| outline/bordure du lien au focus | outline 4px dotted rgb(255, 255, 255), offset -6px |
| border-width du contrôle au focus | 4px (2px au repos, rgb(0, 18, 107)) |
| ItemFill | RGBA(56, 96, 178, 1) |
| ItemColor | RGBA(255, 255, 255, 1) |
| FocusedBorderThickness | 4 |

Verdict : fond ✅ `ItemFill` ; couleur du pointillé ✅ `ItemColor`, épaisseur ❌ (4px, pas 1px) ; bordure ✅ `FocusedBorderThickness`.

Remarque : focus donné par `input.focus()` (Shift+Tab depuis « Nom » mène à « Sortie »). `Item` de `frmPJ` remis sur `First('Projets pp')` (le `LookUp(… "R-pj")` ne trouvait rien).

## C3. AddMedia

| object-fit / background-size | position | largeur rendue | hauteur rendue | Verdict |
|---|---|---|---|---|
| `cover` (`img`) | `50% 50%` | 328 (boîte de l'`img`) | 246 | ❌ (hypothèse : `contain`) |

Image 100 × 400 déposée dans `AddMediaButton1` du groupe `AddMediaWithImage1` ; image `UploadedImage1`, position de l'image « Remplir » ; taille naturelle 100 × 400. Un `AddMedia` collé seul en YAML n'affiche aucune image (bouton « Modifier l'image », 124 × 30).

## C4. ShowNavigation

| Bouton | largeur | hauteur | left/right | top | fond | flèche | nom accessible |
|---|---|---|---|---|---|---|---|
| suivant | 39 | 69 | left 546 / right 15 | 65 | rgb(237, 235, 233) | rgb(50, 49, 48) | Afficher les éléments suivants |
| précédent | 39 | 69 | left 15 / right 546 | 65 | rgb(237, 235, 233) | rgb(50, 49, 48) | Afficher les éléments précédents |

Galerie 600 × 200 ; valeurs visuelles (le bouton est un 69 × 39 pivoté de 90°, CSS `left: 531px; right: 0px; top: 100px`, `transform` matrice de rotation avec translation Y -19,5) ; flèche = `::after`. Verdict : ✅ (bouton gris, centré en hauteur : 65 + 69/2 ≈ 100).

## C5. DataTable AutoWidth

| a (AutoWidth) | b (100) | c (100) | Verdict |
|---|---|---|---|
| 394 | 100 | 100 | ❌ (a, en AutoWidth, prend la place restante ; c n'absorbe rien) |

Table de 600 de large ; 394 + 100 + 100 = 594.

## D1. Pagination

| Source | 1re requête | paramètre page suivante | lignes 1re réponse |
|---|---|---|---|
| SQL Server | ⛔ impossible | | |
| Excel | ⛔ impossible | | |

Remarque : sur GOULWEN-DEV, `Produits` (SQL) compte 5 lignes et `Tableau1` (Excel) 57 ; aucune source n'atteignait 150. Écriture SQL impossible : `Collect(Produits, …)` donne « Erreur réseau lors de l'utilisation de la fonction Collect : [Produits] Resource not found », et `Patch(Produits; Defaults(Produits); …)` s'exécute sans effet (5 lignes). Pour Excel, 120 lignes ont été ajoutées à `Tableau1` (57 → 177) ; le Monitor n'a pas été relevé. App de relevé : « Relevés D » (copie de « PP Runtime - SQL & Excel »).

## D2. SharePoint

Liste `test_transformation_Voitures`, ligne 1, lue par `Copy(JSON(…))` en aperçu Studio (app « Relevés D »). Colonnes : `Pièces jointes`, `Test-choix`, `Test-personnes`, `test_image`.

| Cas | Résultat exact |
|---|---|
| pièces (JSON) | `JSON(First(…).'Pièces jointes')` : tableau de 2 objets `{"AbsoluteUri","DisplayName","Id","Value"}`. 1er : `AbsoluteUri` `https://sydappsdata.sharepoint.com/sites/SharepointSandbox-Goulwen/Lists/test_transformation_Voitures/Attachments/1/business-central-logo-2026.png`, `DisplayName` `business-central-logo-2026.png`, `Id` `%252fLists%252ftest_transformation_Voitures%252fAttachments%252f1%252fbusiness-central-logo-2026.png`. 2e : le fichier réservé de l'image, `DisplayName` `Reserved_ImageAttachment_[10]_[test_image][32]_[4c418db519ad4ca0b6e65c161c682ac0][1]_[1].png`. `Value` : `appres://datasources/test_transformation_Voitures/table/<guid>/rows/1/reference/https:%2F%2F<environnement>.fd.environment.api.powerplatform.com%2Fconnectors%2Fruntime%2Finvoke%2F…%2Fsharepointonline%2Fconnections%2F<connexion>%2Fdatasets%2F…%2Ftables%2F<guid>%2Fitems%2F1%2Fattachments%2F<Id encodé>%2F$value` |
| pièces (type Studio) | `Table` (infobulle « Type de données : Table » de `First(test_transformation_Voitures).'Pièces jointes'` dans la barre de formule, sur une propriété `Items`) |
| choix | `[{"Value":"Choix 1"},{"Value":"Choix 2"},{"Value":"Choix 3"}]` |
| personne invalide | `L’opération demandée n’est pas valide.` (`Concat(Errors(…), Message, " \| ")`) |
| image invalide | pas d'erreur : `Errors` vide ; la colonne `test_image` passe à `null` et sa pièce réservée est supprimée de la ligne |
| écriture : requête d'ajout | `POST …/sharepointonline/connections/<connexion>/datasets/https%253A%252F%252Fsydappsdata.sharepoint.com%252Fsites%252FSharepointSandbox-Goulwen/tables/6bcbbe91-9097-4006-8d67-4a55edb76669/items/368/attachments?displayName=img100x400.png` ; `content-type: image/png`, corps = le fichier brut (1 044 octets, pas de base64) ; 200, réponse `{"Id":"%252fLists%252ftest_transformation_Voitures%252fAttachments%252f368%252fimg100x400.png","AbsoluteUri":"https://sydappsdata.sharepoint.com/sites/SharepointSandbox-Goulwen/Lists/test_transformation_Voitures/Attachments/368/img100x400.png","DisplayName":"img100x400.png","@odata.type":"#Microsoft.Azure.Connectors.SharePoint.SPListItemAttachment"}` |
| écriture : requête de retrait | `DELETE …/datasets/…/tables/6bcbbe91-9097-4006-8d67-4a55edb76669/items/368/attachments/%25252fLists%25252ftest_transformation_Voitures%25252fAttachments%25252f368%25252fimg100x400.png` ; 200, corps vide, `content-length: 0` |
| écriture : JSON relu | après l'ajout : tableau d'un objet `{"AbsoluteUri":".../Attachments/368/img100x400.png","DisplayName":"img100x400.png","Id":"%252fLists%252ftest_transformation_Voitures%252fAttachments%252f368%252fimg100x400.png","Value":"appres://datasources/test_transformation_Voitures/table/6bcbbe91-9097-4006-8d67-4a55edb76669/rows/368/reference/…"}` ; après le retrait et le rechargement du player : `[]` |

Remarques écriture : élément de test `RS-test-pj` (ID 368), formulaire avec les cartes `Title` et `Pièces jointes`, app « Relevés D » au player (requêtes relevées par le panneau réseau du navigateur). L'ajout et le retrait ont été envoyés par deux « Envoyer » successifs (le retrait portait sur la pièce ajoutée à l'envoi précédent). Séquence de l'ajout : `GET …/items?$filter=ID eq 368&$select=ID,Title&$top=1`, `GET …/items/368/attachments`, puis le `POST` ci-dessus, puis relectures (`GET …/items/368`, `GET …/items?…`, `GET …/items/368/attachments`) ; aucun `PATCH` de l'élément (`Title` inchangé). L'élément de test a été mis à la corbeille SharePoint à la fin.

Remarques :
- `Test-personnes` est multi-valeurs : le `Patch` passe par `Table({Claims, DisplayName, Email, Department, JobTitle, Picture})` ; avec `Claims` et `DisplayName` seuls, Studio refuse la formule (« Colonne manquante »).
- `test_image` : avec une chaîne, Studio refuse la formule (type) ; l'enregistrement `{Large, Medium, Small, Full}` est accepté.
- Ligne 1 remise dans son état : pièce restaurée depuis la corbeille, `test_image` rétabli à `{"fileName":"Reserved_ImageAttachment_[10]_[test_image][32]_[4c418db519ad4ca0b6e65c161c682ac0][1]_[1].png","originalImageName":"Capture d'écran 2025-04-15 111531"}` (version 18 de l'élément).

## D3. Messages

| Cas | Message exact |
|---|---|
| plage (notification) | `Erreur réseau lors de l’utilisation de la fonction Patch : [Projets pp] La valeur doit être de 0 à 20` |
| plage (FirstError.Message) | `Erreur réseau lors de l’utilisation de la fonction Patch : [Projets pp] La valeur doit être de 0 à 20` (via `IfError(Patch(…), Copy(FirstError.Message))`, texte identique à la notification) |

Remarque : `Patch('Projets pp', Defaults('Projets pp'), {pptst_nom: "R-plage", pptst_priorite: 99})` échoue : la ligne « R-plage » n'est pas créée. Relevé au player, app « Relevés » (gd-dev), écran `scrPJ`, boutons `plage` et `plageE`.
| date Excel illisible | `Valeur attendue « 0 » pour être un format « date-heure » RFC 3339 valide. Format(s) ISO 8601 autorisé(s) : 'YYYY-MM-DDThh:mm:ssZ', 'YYYY-MM-DDThh:mm:ss±hh:mm', 'YYYY-MM-DDThh:mm:ss'.` (notification ; relevé par `Copy(JSON(First(Tableau1_1)))`, pas par `First(…).<colonne date>`) |

## Annexe : YAML des écrans

`scrA` (collé sans `Size` ; `Value`/`SelectedDate` retirés) :

```yaml
- a1: {Control: ModernTextInput, Properties: {X: =20, Y: =20}}
- a2: {Control: ModernNumberInput@1.1.2, Properties: {X: =20, Y: =80}}
- a3: {Control: ModernDropdown, Properties: {Items: =["Un", "Deux"], X: =20, Y: =140}}
- a4: {Control: ModernCombobox, Properties: {Items: =["Un", "Deux"], X: =20, Y: =200}}
- a5: {Control: ModernDatePicker@1.0.2, Properties: {X: =20, Y: =260}}
- a6: {Control: ModernCheckbox, Properties: {Label: ="Case", X: =400, Y: =20}}
- a7: {Control: ModernToggle, Properties: {Label: ="Bascule", X: =400, Y: =80}}
- a8: {Control: ModernRadio, Properties: {Items: =["Un", "Deux"], X: =400, Y: =140}}
- a9: {Control: ModernText, Properties: {Text: ="Texte", X: =400, Y: =260}}
- a10: {Control: ModernTabList, Properties: {Items: =["Un", "Deux"], X: =400, Y: =320}}
```

(posés en style bloc ; une écriture `{…}` en ligne a été refusée par Studio, PA1001.) `scrB` et `scrC` : contrôles de la fiche, plus `b8` en `DefaultDate`, `b6` rebranchée sur la source « Absence » et `c2` remplacé par le groupe `AddMediaWithImage1` (ajouté à la main) ; `c4` avec colonnes a, b, c (b et c : Largeur 100, Auto extensible désactivé). `App.StartScreen` = `If(Param("s")="B";scrB;If(Param("s")="C";scrC;scrA))` pour ouvrir un écran par `?s=B`.
