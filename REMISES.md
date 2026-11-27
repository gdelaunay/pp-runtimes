# Fiche : contrôles et fonctions remisés

Les 6 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas encore, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)), plus les fonctions sans équivalent local, triés par nature, et ce qui reste à relever sur les contrôles rendus. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses ;
- les relevés du player web et de Studio (20/11/2026 et 25/11/2026 : modernes, `Table`, pièces jointes, médias, stylet, PDF, 3D, capteurs, `RichTextEditor`, `Audio`, `Video`), reportés dans [support](canvas/docs/fr/support.md), le [catalogue](canvas/reference/controls.json) et la présente fiche (fichiers bruts non gardés).

## Ordre d'implémentation

1. Graphiques (catégorie 3), après leur relevé (à relever).

## 1. Natifs mobiles

Ils ne marchent que dans l'app mobile. Tous sont rendus ; ceux qui ont un équivalent dans le navigateur (`NativePenInput`, `NativePdfViewer`) marchent, en écart assumé ([support](canvas/docs/fr/support.md#écarts-assumés)).

## 2. Réalité mixte

Les boutons MR (`ViewInMR`, `ViewShapeInMR`, `MeasureInMR`, `AnnotateInMR`) sont rendus : bouton bleu, bandeau jaune au clic ([support](canvas/docs/fr/support.md#contrôles-rendus)). `ViewIn3D` (« Objet 3D », Média) est rendu par Babylon.js, comme au player.

## 3. Graphiques

`BarChart` (« Histogramme »), `PieChart` (« Graphique en secteurs »), `LineChart` (« Graphique en courbes »), `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende. Ce sont les seuls graphiques classiques : `BarChart` ne fait que des colonnes verticales groupées (ni barres horizontales, ni empilement).

**Données** ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-column-line-chart)) : `Items` est une table dont la 1re colonne donne les étiquettes de l'axe X (ou des secteurs), et les `NumberOfSeries` colonnes suivantes les valeurs (9 séries au plus) ; `SeriesLabels` en sortie. Défauts : `ColumnChartSample`, `LineChartSample`, `PieChartSample`, `LegendSample`, à reproduire dans le moteur.

**Propriétés propres** (défauts du catalogue) :

| Contrôle | Propriétés |
|---|---|
| `BarChart` 2.4.0 | `GridStyle` XOnly, `ItemsGap` 0, `MinimumBarWidth` 25, `Markers` true + `MarkerSuffix` (valeur sur chaque colonne), `SeriesAxisMin`/`Max`, `PaddingLeft`/`Right` 50 ; sorties `Selected`, `SelectedItems` |
| `LineChart` 2.3.0 | `GridStyle` All, `Markers` true (points), `ShowValues` false, `YAxisMin`/`Max`, `PaddingRight` 45, `Size` 11 ; sortie `SelectedItems` |
| `PieChart` 2.3.0 | `Explode` 0, `ItemBorderColor` blanc, `ItemBorderThickness` 2, `LabelPosition` Outside, `ShowLabels` true ; sortie `Selected` |
| `Legend` 2.1.0 | `Items` (les `SeriesLabels` du graphique en pratique), `ItemColorSet` à palette propre (bleu, vert, violet…), `Font` `App.Theme.Font`, `Size` 18, 150 × 40 |
| Commun aux 3 graphiques | 400 × 400, `Font` Open Sans, `Size` 10, `Color` noir, `XLabelAngle` 60, `YLabelAngle` 0, `ItemColorSet` de 11 couleurs (vert `RGBA(49, 130, 93, 1)` → bleu ciel), bordure, `DisplayMode`, `OnSelect`, `TabIndex` |

**Accessibilité** (doc) : graphique et légende masqués au lecteur d'écran, qui reçoit un tableau des données ; au clavier, on parcourt des boutons qui sélectionnent les données.

**Conception** : un SVG maison (colonnes, courbes, secteurs, axes, étiquettes inclinées), sans bibliothèque, sauf si le relevé montre que le player en utilise une connue. Le reste se décide au relevé (à relever, plus bas).

## Relevés, à rendre

Relevés au player, pas encore rendus :

- **`ModernMetricCard`, nom accessible de la tendance** : le player annonce « Plus 18,6; Positif » (« Négatif », « Neutre » selon `TrendType`), et le texte « +18,6 » ne change pas avec `TrendType`. Valeur négative non relevée.
- **`ModernAvatarGroup`, ligne sans `ItemColor`** : avatar sur `#0F6CBD` au player (couleur de marque), couleur Fluent calculée chez nous.

## À relever

Bloqués sur un relevé au player : sans mesure, pas de rendu fidèle (même règle de relevé et de fixture que le reste, [ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)). Une ligne par limite de [support](canvas/docs/fr/support.md) qui n'est pas un écart assumé.

### Contrôles

- **`ModernCardGallery`** — état de chargement (`IsLoading`, une sortie ; `LoadingStateText`) jamais obtenu au player : ni en changeant le filtre d'`Items`, ni par `Refresh`, ni en affichant une galerie masquée (elle évalue `Items` même masquée et se monte déjà remplie), ni sur réseau lent (l'ancien contenu reste, puis est remplacé d'un coup). Aussi : sens du chevron d'un groupe replié, `OnSelect`.
- **`ModernAvatarGroup`** — disposition `Spread`.
- **`ModernNumberInput`** — `Precision`.
- **`ModernAttachments`** — rendu à vide ; à relever : dépôt et choix de fichiers (liste des pièces, suppression, annulation), `Items`, `AcceptedFileTypes`, `MaxAttachments` et `MaxAttachmentsText`, `DropZoneVisibility` (défaut `Auto`, absente du catalogue), événements, forme des enregistrements (`Attachments`, `LastAddedFile`…), `LastError`, Disabled et View.
- **`FluidGrid`** — `AcceptsFocus` vrai.
- **`Classic/DatePicker`** — survol et appui.
- **`Classic/Slider`** — appui.
- **`Image`** — `EXIFOrientation` d'un GIF, d'un BMP, d'un WebP (supposée à 1 comme le PNG).
- **`Audio`, `Video`** — volume et plein écran, activation des sous-titres, `ImagePosition` Center/Stretch/Tile, `Start` vrai au chargement, `StartTime` à la relance après la fin, `DisplayMode`, bordures et focus.
- **`Microphone`** — `Image`, `ImagePosition`, `Reset`.
- **`Camera`, flux continu** (`StreamRate`, `Stream`, `OnStream`) et `AvailableDevices` : `Stream` mis à jour tous les `StreamRate` ms (100 au moins, d'après la doc), format de l'image, rythme d'`OnStream` ; forme de la table `AvailableDevices`.
- **`Barcode` (legacy)** — `ShowLiveBarcodeDetection` (rectangle sur le code), caméra refusée en Edit.
- **`PenInput`** — largeur de la gomme, moment d'`OnSelect`, effet de `Reset`, valeur de `Image` avant tout trait, forme de `Strokes`, `RecognizedText`, `Input`, icônes de la barre.
- **`PDFViewer`** — `ShowControls` (barre), `Page`, `Zoom` et `ActualZoom`, `FindText` et `CurrentFindText`, `CurrentPage` au défilement, `Password` et `ShowPasswordPrompt`, `OnStateChange`, rendu vierge quand `Document` est blank dès le chargement, délai du calque d'échec.
- **`RichTextEditor`** — moment d'`OnChange`, `HtmlText` avant toute saisie (`Default` rangé dans un `p` ?), effet de `Size` hors du défaut 11, boîte du lien, formats et tailles proposés, HTML des couleurs, de la taille et des alignements, focus.
- **`ViewIn3D`** — éclairage (les points bleus du relevé : reflets ?), cadrage initial, pas des boutons clavier, message d'échec de chargement, pins (`Items`, `Pins*`, `ShowPins`) et `Selected`, effet d'`Object*` et `Units`, moments d'`OnModelLoad`, `OnChange`, `OnSelect`.
- **`BarChart`, `LineChart`, `PieChart`, `Legend`** — écran « Graphiques » de l'app Relevés, les 3 groupes du volet, données d'exemple puis `Items` à 3 séries : technologie du player (SVG ou canvas, bibliothèque, scripts chargés) ; contenu exact des `*Sample` ; cotes des axes, graduations (pas, format des nombres), grille selon `GridStyle`, étiquettes inclinées ; largeur des colonnes et écart entre séries ; texte et position des `Markers` et de `ShowValues` ; étiquettes du secteur (`LabelPosition`, `Explode`) ; rendu de `Legend` (pastille, espacement, débordement) ; survol, clic et `Selected`/`SelectedItems` ; focus et boutons clavier ; `Items` vide ; `Disabled`.
- **`ViewInMR`, `ViewShapeInMR`, `MeasureInMR`, `AnnotateInMR`** — adresse du lien « Cliquez ici » du bandeau.
- **`NativePenInput` dans l'app mobile** — rendu, capture supposée ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web ne fait rien au clic. À relever sur mobile : écran de capture et ses boutons, `Status` et `ErrorCode` avant capture, après validation et annulation, fond dans le PNG de `Result`.
- **`NativePdfViewer`** — rendu, lecture supposée ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web n'ouvre rien. À relever sur mobile : la visionneuse et ses boutons, `Status`, `ErrorCode` et `LastAction` avant ouverture, après lecture, sans URL et sur un document illisible. Au player web : Disabled, dont le bouton resterait bleu (relevé suspect).
- **`Geolocation` dans l'app mobile** — rendu, suivi supposé ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web ne montre que l'échec. À relever sur mobile : textes et pastilles du suivi arrêté, en cours, refusé ; valeurs de `trackingStatus` et `errorCode`.

### Fonctions et app

- **Fonction `PDF`** (expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : blob PDF de l'écran visible, d'un conteneur ou d'une galerie verticale, généré sur l'appareil, pour `PDFViewer`, une pièce jointe ou un flux. `PDFViewer` est rendu ([support](canvas/docs/fr/support.md#contrôles-rendus)).
- **`Import`, `Export`** ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import)) : une collection écrite dans un `Data.zip`, relu par `Import` (`Data`). Le player web ne gère pas l'export ; on l'implémente quand même ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)). À relever : le format d'un vrai `Data.zip`, exporté depuis l'app mobile, pour lire et écrire les mêmes fichiers.
- **Pages d'une galerie sur SQL Server et Excel** : même protocole que SharePoint supposé.
- **Transitions d'écran inverses** : `Cover` ↔ `UnCoverRight`, `UnCover` ↔ `CoverRight` au retour (`Back`).
- **Ombre `Semilight`** des conteneurs (`DropShadow`).

## Table OneGrid : à relever

`Table` avec source est rendue ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; ces comportements n'ont pas été relevés au player, donc pas rendus :

- **Largeur des colonnes** : 89 fixe chez nous ; au player 90 pour la première, 89 pour les sept autres (8 colonnes, 733 en tout sur une table de 800). La règle (largeur par défaut, partage de la place, `TableDataField` sans largeur) reste à mesurer, avec un autre nombre de colonnes et une autre largeur de table.
- **Mise en forme par `FieldType`** : date (`D`, `d`), option (`l`), nombre, devise, booléen ; seul le libellé d'une option sans fond (`padding` 4px 8px, `border-radius` 2px) a été vu. Chez nous, `Text` du champ.
- **Tri** (`EnableSorting`, chevron `ChevronDownSmall` 8px `#616161` après le libellé de l'en-tête) : effet du clic, ordre, indicateur.
- **Sélection multiple** (`EnableMultipleSelection`, `SelectedItems`), sélection de plage (`EnableRangeSelection`).
- **Polices** : `Font`, `FontSize`, `FontColor`, `FontWeight`, `HeaderFont*` (défauts « 0 » / « "" »).
- **`Selected` avant tout clic** : blank chez nous, non vu au player.
