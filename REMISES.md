# Fiche : contrôles et fonctions remisés

Les 21 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas encore, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)), plus les fonctions sans équivalent local, triés par nature. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses ;
- les relevés du player web et des défauts de cinq modernes (20/11/2026), reportés dans [support](canvas/docs/fr/support.md), le [catalogue](canvas/reference/controls.json) et la présente fiche (fichiers bruts non gardés).

## Ordre d'implémentation

1. Graphiques (catégorie 4), après une étude.

## 1. Natifs mobiles

Ils ne marchent que dans l'app mobile. Ceux qui ont un équivalent dans le navigateur, on les fait marcher (écart assumé, à documenter dans [support](canvas/docs/fr/support.md#écarts-assumés)).

### Implémentés dans le navigateur

| Élément | Équivalent navigateur | Source |
|---|---|---|
| `Barcode`, `BarcodeScanner` (legacy, absents du volet ; `BarcodeScanner` refusé au collage, relevé) | Caméra et le détecteur du `BarcodeReader` (rendu). Le player web n'en scanne pas : avertissement « some features of the app won't work » | [barcode reader](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodereader), [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Geolocation` (« Géolocalisation », Contrôles mobiles, Aperçu) | API de géolocalisation du navigateur | volet Insérer |
| `NativePenInput` (« Entrée au stylet », Contrôles mobiles, Aperçu) | Rendu de `PenInput` (« À relever ») | volet Insérer |
| `NativePdfViewer` (« Visionneuse PDF », Contrôles mobiles, Aperçu) | Rendu de `PDFViewer` (« À relever ») | volet Insérer |

## 2. Navigateur, avec des conditions

Ils fonctionnent dans le navigateur, sauf sur certaines plateformes. Chez nous, partout où le navigateur le permet ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)) : pas d'avertissement à reproduire.

| Élément | Restriction du player | Source |
|---|---|---|
| `Camera` (« Caméra », Média) | Pas dans le navigateur sur iOS | [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Microphone` (« Microphone », Média) | Edge Chromium, Chrome, Firefox, Android, iOS uniquement ; enregistrement en OGG dans le navigateur | [microphone](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-microphone) |

## 3. Réalité mixte

Les boutons MR (`ViewInMR`, `ViewShapeInMR`, `MeasureInMR`, `AnnotateInMR`) sont rendus : bouton bleu, bandeau jaune au clic ([support](canvas/docs/fr/support.md#contrôles-rendus)). `ViewIn3D` (« Objet 3D », Média) : à relever.

## 4. Graphiques

`BarChart` (« Histogramme »), `PieChart`, `LineChart`, `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende. À étudier avant de les rendre (bibliothèque ou SVG maison).

## À relever

Bloqués sur un relevé au player : sans mesure, pas de rendu fidèle (même règle de relevé et de fixture que le reste, [ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)).

- **`ViewIn3D` (« Objet 3D », Média)** — rendu non relevé précisément. Existant (note visuelle du player, sans lecture DOM ni mesures) : sans source, carré gris-bleu clair avec un cube filaire gris, trois points bleus verticaux au centre, bouton rond bleu (flèche circulaire) en bas à droite ; avec source, l'objet 3D tourne au glisser-déposer (testé à la main). À relever : DOM, dimensions et couleurs, les boutons et le rendu du modèle 3D.
- **`ModernCardGallery`, état de chargement** (`IsLoading`, `LoadingStateText`) — jamais obtenu au player (rapport 1 §4.h) : à relever.

- **`PenInput` (« Entrée du stylo »), `PDFViewer`** et leurs natifs `NativePenInput`, `NativePdfViewer` — rendu du player non relevé. `PDFViewer` (« Visionneuse PDF », Média, expérimental) : `Document` accepte une URL (HTTPS, accès anonyme, CORS autorisé, d'après la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-pdf-viewer)) ou du base64.
- **`Camera`, `Microphone`**, **`Barcode`**, **`Geolocation`** — rendu relevé (RELEVES-STUDIO-2.md), à rendre. `BarcodeScanner` : refusé au collage par Studio, rien à relever.
- **`RichTextEditor`** — rendu du player non relevé.
- **`ModernAttachments` (« Pièces jointes », Aperçu)** — défauts non relevés.
- **Fonction `PDF`** (expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : blob PDF de l'écran visible, d'un conteneur ou d'une galerie verticale, généré sur l'appareil, pour `PDFViewer`, une pièce jointe ou un flux. Après `PDFViewer`.
- **`Import`, `Export`** ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import)) : une collection écrite dans un `Data.zip`, relu par `Import` (`Data`). Le player web ne gère pas l'export ; on l'implémente quand même ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)). À relever : le format d'un vrai `Data.zip`, exporté depuis l'app mobile, pour lire et écrire les mêmes fichiers.
- **`Audio`, `Video`** — comportement de lecture, pas seulement du rendu : `Time`, `Duration`, `Paused`, `AutoStart`, `Loop`, `ShowControls`, `Start` / `StartTime`, `OnStart` / `OnPause` / `OnEnd` ; rendu du lecteur (contrôles natifs ou dessin du player), `Image` en affiche, `ImagePosition`. `Video` a aussi `ClosedCaptionsUrl`.

## Table OneGrid : à relever

`Table` avec source est rendue ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; ces comportements n'ont pas été relevés au player (rapport 1 §5), donc pas rendus :

- **Largeur des colonnes** : 89 fixe chez nous ; au player 90 pour la première, 89 pour les sept autres (8 colonnes, 733 en tout sur une table de 800). La règle (largeur par défaut, partage de la place, `TableDataField` sans largeur) reste à mesurer, avec un autre nombre de colonnes et une autre largeur de table.
- **Mise en forme par `FieldType`** : date (`D`, `d`), option (`l`), nombre, devise, booléen ; seul le libellé d'une option sans fond (`padding` 4px 8px, `border-radius` 2px) a été vu. Chez nous, `Text` du champ.
- **Tri** (`EnableSorting`, chevron de l'en-tête) : effet du clic, ordre, indicateur.
- **Sélection multiple** (`EnableMultipleSelection`, `SelectedItems`), sélection de plage (`EnableRangeSelection`).
- **Polices** : `Font`, `FontSize`, `FontColor`, `FontWeight`, `HeaderFont*` (défauts « 0 » / « "" »).
- **`Selected` avant tout clic** : blank chez nous, non vu au player.
