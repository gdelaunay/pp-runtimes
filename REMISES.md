# Fiche : contrôles et fonctions remisés

Les 36 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas encore, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)), plus les fonctions sans équivalent local, triés par nature. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses.

Ordre d'implémentation : [canvas/ROADMAP.md](canvas/ROADMAP.md#frontend-à-rendre).

## 0. Encart des non supportés

Un contrôle non supporté s'affiche aujourd'hui comme un type inconnu (emprise annotée `nom · type`). À remplacer par un encart « Le composant <type> n'est pas supporté pour le moment » (message traduit, `en.json`).

## 1. Natifs mobiles

Ils ne marchent que dans l'app mobile. Ceux qui ont un équivalent dans le navigateur, on les fait marcher (écart assumé, à documenter dans [support](canvas/docs/fr/support.md#écarts-assumés)) ; les autres, on relève et on reproduit le comportement du player web.

### Implémentés dans le navigateur

| Élément | Équivalent navigateur | Source |
|---|---|---|
| `BarcodeReader` (« Lecteur de code-barres », Média), `Barcode`, `BarcodeScanner` (legacy, absents du volet) | Caméra et API `BarcodeDetector` (Chrome, Edge). Le player web n'en scanne pas : avertissement « some features of the app won't work » | [barcode reader](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodereader), [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Geolocation` (« Géolocalisation », Contrôles mobiles, Aperçu) | API de géolocalisation du navigateur | volet Insérer |
| `NativePenInput` (« Entrée au stylet », Contrôles mobiles, Aperçu) | Rendu de `PenInput` (catégorie 4) | volet Insérer |
| `NativePdfViewer` (« Visionneuse PDF », Contrôles mobiles, Aperçu) | Rendu de `PDFViewer` (catégorie 4) | volet Insérer |

Avant de les rendre : relever leurs propriétés et leurs sorties (Studio, catalogue).

### Comportement du player web reproduit

| Élément | Comportement hors mobile | Source |
|---|---|---|
| `DataWedgeScanner` (« Scanner DataWedge », Contrôles mobiles, Aperçu) | Scanners Zebra. Non documenté | volet Insérer |
| `ReadNFC` (fonction) | Erreur si la gestion des erreurs au niveau des formules est active ; sinon message à l'utilisateur et enregistrement vide | [ReadNFC](https://learn.microsoft.com/power-platform/power-fx/reference/function-readnfc) |
| `ShowHostInfo(HostInfo.OfflineSync)` (fonction) | Pop-up d'état de la synchronisation hors ligne (app mobile) | [ShowHostInfo](https://learn.microsoft.com/power-platform/power-fx/reference/showhostinfo) |

À relever sur le player web : texte exact de l'avertissement ou du message, endroit où il s'affiche, rendu du contrôle.

## 2. Navigateur, avec des conditions

Ils fonctionnent dans le navigateur, sauf sur certaines plateformes. Hors support, le player affiche le même avertissement.

| Élément | Restriction | Source |
|---|---|---|
| `Camera` (« Caméra », Média) | Pas dans le navigateur sur iOS ; chez nous, iOS compris ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)) | [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Microphone` (« Microphone », Média) | Edge Chromium, Chrome, Firefox, Android, iOS uniquement ; enregistrement en OGG dans le navigateur | [microphone](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-microphone) |

## 3. Réalité mixte

Ils demandent un appareil de réalité augmentée. Comportement sur desktop à relever, comme la catégorie 1.

- Mixed Reality : `ViewInMR` (« Afficher dans MR »), `ViewShapeInMR` (« Afficher la forme dans MR »), `MeasureInMR` (« Mesurer en MR »), `AnnotateInMR` (« Notation dans MR »)
- `ViewIn3D` (« Objet 3D », Média) : affiche un modèle 3D dans l'écran

## 4. Rendu local, à implémenter

Rien ne les bloque, ils ont simplement été remis à plus tard.

- Graphiques : `BarChart` (« Histogramme »), `PieChart`, `LineChart`, `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende.
- Formes : `Triangle` (dont « Triangle rectangle »), `PartialCircle`, `Star`, `Octagon`, `Pentagon`, `Hexagon` (legacy : absent du volet, rendu sans relevé, comme les autres formes)
- `PenInput` (« Entrée du stylo »), `RichTextEditor`
- `Audio`, `Video`
- `PDFViewer` (« Visionneuse PDF », Média, expérimental) : `Document` accepte une URL (HTTPS, accès anonyme, CORS autorisé, d'après la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-pdf-viewer)) ou du base64
- `PDF` (fonction expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : blob PDF de l'écran visible, d'un conteneur ou d'une galerie verticale, généré sur l'appareil, pour `PDFViewer`, une pièce jointe ou un flux. Après `PDFViewer`
- `Import`, `Export` ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import)) : une collection écrite dans un `Data.zip`, relu par `Import` (`Data`). Le player web ne gère pas l'export ; on l'implémente quand même ([écart assumé](canvas/docs/fr/support.md#écarts-assumés)). À relever : le format d'un vrai `Data.zip`, exporté depuis l'app mobile, pour lire et écrire les mêmes fichiers
- Modernes : `ModernAttachments` (« Pièces jointes », Aperçu), `ModernCardGallery` (« Galerie de cartes », Aperçu), `ModernMetricCard` (« Carte de mesures », Aperçu), `ModernAvatarGroup` (« Groupe d'avatars », Aperçu), `ModernPersona` (« Persona », Aperçu). Les quatre derniers n'ont aucun défaut au catalogue (`describe_control` n'en donne pas) : à relever avant de les rendre.
- `Table` (« Table », Disposition, Aperçu)

