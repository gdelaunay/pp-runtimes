# RAPPORT RELEVES DOM

Résultats de relevés DOM (player publié, app « Relevés », gd-dev, tablette 1366×768, fr-FR).

## Relevés du 2026-11-14 (app « Releves interface », thème Power Apps)

Méthode : JS injecté dans l'iframe `runtime-app.powerplatform.com` (attach CDP, pattern `.releves/dom.md`) ; formules des shapes lues dans `pa.control.simplecontrols3.js` puis vérifiées pixel à pixel dans le DOM. Échelle 1 (viewport 1366×768).

### `Attachments` (`attTest` 500×300, bordure 2 px `#0c3b5e`, margin −1)

Relevé avec pièce ajoutée (`pp-piece.jpg`, upload via `DOM.setFileInputFiles`).

| Élément | Mesure |
|---|---|
| Ligne `li.fileItem` | hauteur **40**, flex, pleine largeur |
| Bouton nom | 460×40, **`disabled` tant que non enregistré**, fond transparent |
| Icône fichier | **24×24**, margin-left 12 ; SVG viewBox `0 0 16 16` (type image) |
| Nom | 17,33 px (`Size`), span avec `title` = nom |
| « Non enregistré » | **13 px italique**, padding-left 12, à droite du nom |
| Bouton × | **40×40**, padding `0 12px`, aria-label/title « Supprimer <nom> » ; icône 16×16, viewBox `0 0 12 12` (polygone ×) |
| « Joindre un fichier » | ligne 40 px (margin-top 6), icône trombone 24×24 viewBox 24, texte 17,33 px ; `input[type=file]` **multiple**, aria-label « Joindre un fichier » |

**Modèle de données** (props React du contrôle) :
```json
{ "items": [{ "value": "appres://blobmanager/<32 hex>/<n>", "name": "pp-piece.jpg",
  "fileExtension": "jpg", "fileType": 3, "added": true, "removed": false, "id": "<guid>" }],
  "maxAttachments": 6, "maxAttachmentSize": 10 }
```
- `fileType` 3 = image ; `maxAttachmentSize` en Mo.
- Le label `tailles=55` = `Len(Value)` : l'URI blob fait 21 + 32 + 2 = 55 caractères (pas la taille du fichier).

### `DataGrid` classique (`dgTest` 900×500, 1 colonne `Actif` booléen, 6 lignes — republié avec colonne le 2026-11-14)

**Structure** : deux tables séparées — en-tête `.dyn-gridHeader` (`role=grid`) dans `.dyn-gridHeaderScrollRegion` (overflow hidden), corps `.gridBody` dans `.dyn-gridScrollRegion` (overflow auto, hauteur = contrôle − en-tête).

| Élément | Mesure |
|---|---|
| En-tête (table) | fond `HeadingFill` `#0f6cbd` ; hauteur 42,63 (th 41,63 + **bordure basse 1 px solid `rgb(207,228,250)`**) ; border-collapse separate |
| `th` | padding 1 px, tabindex 0 ; colonne unique en AutoWidth → toute la largeur (900) |
| Texte d'en-tête `.dyn-gridHeaderCell` | margin `8px 4px`, padding-right 4 ; `HeadingSize` 13pt = 17,33 px, couleur `HeadingColor` blanc ; nowrap + ellipsis, `title` = nom de colonne |
| Poignée de resize | `.dyn-gridResizeHandle` 10 px de large, right −5 px, cursor col-resize (présente même en colonne unique) |
| Ligne `tr.dyn-row` | hauteur **36 px** ; pas de zébrure (fond transparent hors états) ; bordure 0 |
| Cellule | td padding 1 px → `.dyn-stringEdit` > input-container > `.dyn-static-text` : line-height **32 px**, padding `0 4px`, `Size` 13pt, couleur `Color`, nowrap + ellipsis |
| Booléens | rendus en **texte « true »/« false »** (stringEdit statique, pas de case à cocher) |

**États** (événements souris trusted) :
- Première ligne **sélectionnée par défaut** : classe `dyn-activeRow`, fond `SelectedFill` `rgb(207,228,250)`, texte `SelectedColor` (noir).
- Survol d'une ligne non sélectionnée : classe `hoveredInactiveRow`, fond `HoverFill` `rgb(235,243,252)` ; survol et sélection coexistent sur des lignes distinctes ; le survol disparaît à la sortie.
- Clic : la sélection se déplace (sélection unique), l'ancienne ligne redevient transparente.
- Pas d'ascenseur avec 6 lignes (corps 457 px, 6×36 = 216).

**Messages** (contrôle 900×500, 24 px, centré, couleur `Color`, police `Font`) :
- `ColumnsInformation` vide → « Aucun élément à afficher » ; `Items` non défini → « Cette table n'est connectée à aucunes données ».
- Connecté mais vide : cellule no-data avec `NoDataText` « Nous n’avons trouvé aucune donnée à afficher pour l’instant ».

**Note** : l'injection runtime de colonnes (`addColumnsAsync`) est sans effet en mode play — seul compte le `ColumnsInformation` publié. Déprécié côté Studio (panneau Champs instable), mais le rendu player fonctionne une fois la colonne publiée.

**Deux colonnes (version 2026-11-14 18:51:45Z : `Actif` + `Nom`)** :
- Répartition AutoWidth mesurée : `Actif` 448 px, `Nom` 452 px (total 900). Les deux colonnes ont `Width=448` en propriétés ; la **dernière colonne absorbe le reste** rendu en table (900 − 448 = 452).
- **Loi** (source `data-grid-bundle.js`, `_distributeTableWidth`) : `Width_i = defaultWidth_i + floor(M × weight_i / Σweights)` avec `M = largeur grille − Σ(defaultWidth + 2)` (colonnes AutoWidth) `− Σ(Width + 2)` (colonnes fixes) ; le +2 = `2 × borderWidth` (thème, défaut 1). À poids égaux : chaque colonne = `largeur/n − 2` (900/2 − 2 = 448 ✓), indépendant du defaultWidth.
- **Poids par type** (unités de thème) : small = 1 (Button, CheckBox, IntEdit, RealEdit) ; medium = 4/3 (ComboBox, TelEdit, StringEdit mono-ligne, DateEdit sans heure, défaut) ; large = 2 (EmailEdit, ImageEdit, Lookup, UrlEdit, StringEdit multi-ligne, DateEdit avec heure). Booléen rendu en StringEdit (`textualViewCard`) → medium.
- `defaultWidth` par type : small/medium/largeFieldWidth (30/40/60 × baseUnit), StringEdit = fonction de DisplayLength/MaxLength.
- Les deux colonnes rendues en `dyn-stringEdit`, texte aligné à gauche ; booléen toujours en texte « true »/« false ». Lignes 36 px, états inchangés. Poignée de resize sur chaque colonne (10 px, right −5).
- **Trois colonnes (version 18:59:17Z : `Actif` + `Nom` + `Qte`)** : `Qte` (type `n`) a aussi le variant `textualViewCard` → rendu `dyn-stringEdit`, **nombres en texte aligné à gauche** (« 1 »…« 6 »), pas d'IntEdit. Les trois colonnes ont le même poids (medium) → largeurs égales : `Width = 298` (= 900/3 − 2 ✓), dernière colonne rendue 304 (900 − 2×298). La table des poids par type ne s'applique qu'aux variants qui mapent vers d'autres types d'édition ; le variant par défaut `textualViewCard` mappe tout en StringEdit.
- **Hauteur de ligne : 36 px stable** ; 40 px observé transitoirement juste après chargement (avant stabilisation styles/polices), disparaît au rechargement.

## Appui maintenu, pointeur sorti (bouton)
- `PressedFill` (`rgb(61,52,19)`) **persiste** tant que le clic est tenu, même pointeur hors du bouton. Transition 0 s.
- Un bouton focus (après clic ou Tab) garde la couleur `PressedFill` jusqu'à la perte du focus.
- Source : commit `033552c`, `RELEVES-STUDIO-DOM.md`, lots 8e à 8g (Radio, ComboBox, ListBox, Icon, Image et formes aussi relevés).
