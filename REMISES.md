# Fiche : contrôles et fonctions remisés

Les 6 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas encore, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)), plus les fonctions sans équivalent local, triés par nature. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses ;
- les relevés du player web et des défauts de cinq modernes (20/11/2026), reportés dans [support](canvas/docs/fr/support.md), le [catalogue](canvas/reference/controls.json) et la présente fiche (fichiers bruts non gardés) ;
- les relevés de Studio et du player du 25/11/2026, gardés à la racine : [rapport 1](RELEVES-STUDIO-1.md) (modernes, `Table`, pièces jointes), [rapport 2](RELEVES-STUDIO-2.md) (médias, stylet, PDF, 3D, capteurs), [rapport 3](RELEVES-STUDIO-3.md) (`Audio`, `Video`).

## Ordre d'implémentation

1. Graphiques (catégorie 3), après une étude.

## 1. Natifs mobiles

Ils ne marchent que dans l'app mobile. Tous sont rendus ; ceux qui ont un équivalent dans le navigateur (`NativePenInput`, `NativePdfViewer`) marchent, en écart assumé ([support](canvas/docs/fr/support.md#écarts-assumés)).

## 2. Réalité mixte

Les boutons MR (`ViewInMR`, `ViewShapeInMR`, `MeasureInMR`, `AnnotateInMR`) sont rendus : bouton bleu, bandeau jaune au clic ([support](canvas/docs/fr/support.md#contrôles-rendus)). `ViewIn3D` (« Objet 3D », Média) est rendu par Babylon.js, comme au player.

## 3. Graphiques

`BarChart` (« Histogramme »), `PieChart`, `LineChart`, `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende. À étudier avant de les rendre (bibliothèque ou SVG maison).

## À relever

Bloqués sur un relevé au player : sans mesure, pas de rendu fidèle (même règle de relevé et de fixture que le reste, [ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)).

- **`ModernCardGallery`, état de chargement** (`IsLoading`, `LoadingStateText`) — jamais obtenu au player (rapport 1 §4.h) : à relever.
- **`NativePenInput` dans l'app mobile** — rendu, capture supposée ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web ne fait rien au clic. À relever sur mobile : écran de capture et ses boutons, `Status` et `ErrorCode` avant capture, après validation et annulation, fond dans le PNG de `Result`.
- **`NativePdfViewer`** — rendu, lecture supposée ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web n'ouvre rien. À relever sur mobile : la visionneuse et ses boutons, `Status`, `ErrorCode` et `LastAction` avant ouverture, après lecture, sans URL et sur un document illisible. Au player web : Disabled, dont le bouton resterait bleu (rapport 2 §8, suspect).
- **`Geolocation` dans l'app mobile** — rendu, suivi supposé ([support](canvas/docs/fr/support.md#écarts-assumés)) : le player web ne montre que l'échec. À relever sur mobile : textes et pastilles du suivi arrêté, en cours, refusé ; valeurs de `trackingStatus` et `errorCode`.
- **`Camera`, flux continu** (`StreamRate`, `Stream`, `OnStream`) et `AvailableDevices` — `Camera` est rendue (photo au clic), ces propriétés non relevées : `Stream` mis à jour tous les `StreamRate` ms (100 au moins, d'après la doc), format de l'image, rythme d'`OnStream` ; forme de la table `AvailableDevices`.
- **Fonction `PDF`** (expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : blob PDF de l'écran visible, d'un conteneur ou d'une galerie verticale, généré sur l'appareil, pour `PDFViewer`, une pièce jointe ou un flux. `PDFViewer` est rendu ([support](canvas/docs/fr/support.md#contrôles-rendus)).
- **`Import`, `Export`** ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import)) : une collection écrite dans un `Data.zip`, relu par `Import` (`Data`). Le player web ne gère pas l'export ; on l'implémente quand même ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)). À relever : le format d'un vrai `Data.zip`, exporté depuis l'app mobile, pour lire et écrire les mêmes fichiers.
- **`PenInput`** — rendu au relevé ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; à relever : largeur de la gomme, moment d'`OnSelect`, effet de `Reset`, valeur de `Image` avant tout trait, forme de `Strokes`, `RecognizedText`, icônes de la barre.
- **`Audio`, `Video`** — rendus au relevé ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; à relever : volume et plein écran, activation des sous-titres, `ImagePosition` Center/Stretch/Tile, `DisplayMode`, bordures et focus.
- **`PDFViewer`** — rendu au relevé ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; à relever : `ShowControls` (barre), `Page`, `Zoom` et `ActualZoom`, `FindText` et `CurrentFindText`, `CurrentPage` au défilement, `Password` et `ShowPasswordPrompt`, `OnStateChange`, rendu vierge quand `Document` est blank dès le chargement, délai du calque d'échec.
- **`ModernAttachments`** — rendu à vide ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; à relever : dépôt et choix de fichiers (liste des pièces, suppression, annulation), `Items`, `AcceptedFileTypes`, `MaxAttachments` et `MaxAttachmentsText`, `DropZoneVisibility`, événements, forme des enregistrements (`Attachments`, `LastAddedFile`…), `LastError`, Disabled et View.
- **`RichTextEditor`** — rendu au relevé ([support](canvas/docs/fr/support.md#contrôles-rendus)), éditeur maison ; à relever : moment d'`OnChange`, `HtmlText` avant toute saisie (`Default` rangé dans un `p` ?), boîte du lien, formats et tailles proposés, HTML des couleurs, de la taille et des alignements, focus.
- **`ViewIn3D`** — rendu par Babylon.js ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; à relever : éclairage (les points bleus du relevé : reflets ?), cadrage initial, pas des boutons clavier, message d'échec de chargement, pins (`Items`, `Pins*`, `ShowPins`) et `Selected`, effet d'`Object*` et `Units`, moments d'`OnModelLoad`, `OnChange`, `OnSelect`.

## Table OneGrid : à relever

`Table` avec source est rendue ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; ces comportements n'ont pas été relevés au player (rapport 1 §5), donc pas rendus :

- **Largeur des colonnes** : 89 fixe chez nous ; au player 90 pour la première, 89 pour les sept autres (8 colonnes, 733 en tout sur une table de 800). La règle (largeur par défaut, partage de la place, `TableDataField` sans largeur) reste à mesurer, avec un autre nombre de colonnes et une autre largeur de table.
- **Mise en forme par `FieldType`** : date (`D`, `d`), option (`l`), nombre, devise, booléen ; seul le libellé d'une option sans fond (`padding` 4px 8px, `border-radius` 2px) a été vu. Chez nous, `Text` du champ.
- **Tri** (`EnableSorting`, chevron de l'en-tête) : effet du clic, ordre, indicateur.
- **Sélection multiple** (`EnableMultipleSelection`, `SelectedItems`), sélection de plage (`EnableRangeSelection`).
- **Polices** : `Font`, `FontSize`, `FontColor`, `FontWeight`, `HeaderFont*` (défauts « 0 » / « "" »).
- **`Selected` avant tout clic** : blank chez nous, non vu au player.
