# Contrôles : catalogue et volet Insérer de Studio

Deux sources comparées. D'un côté le catalogue `canvas/reference/controls.json` : 113 contrôles, tirés de `describe_control` du serveur MCP `canvas-authoring`. De l'autre le volet **Insérer** de Studio, relevé le 20/11/2026.

## Catalogue

« Supporté » : contrôle rendu par le front ([support](canvas/docs/fr/support.md#contrôles-rendus)). Au total, 61 supportés et 52 non supportés. « Famille » : celle que donne `describe_control`. Le catalogue a depuis été corrigé d'après le relevé (voir les conclusions).

| Contrôle | Famille | Statut |
|---|---|---|
| `AddMedia` | Classique | supporté |
| `Arrow` | Classique | supporté |
| `Attachments` | Classique | supporté |
| `Audio` | Classique | non supporté |
| `BarChart` | Classique | non supporté |
| `Barcode` | Classique | non supporté |
| `BarcodeScanner` | Classique | non supporté |
| `Camera` | Classique | non supporté |
| `Circle` | Classique | supporté |
| `Classic/Button` | Classique | supporté |
| `Classic/CheckBox` | Classique | supporté |
| `Classic/ComboBox` | Classique | supporté |
| `Classic/DatePicker` | Classique | supporté |
| `Classic/DropDown` | Classique | supporté |
| `Classic/Icon` | Classique | supporté |
| `Classic/Radio` | Classique | supporté |
| `Classic/Slider` | Classique | supporté |
| `Classic/StreamVideo` | Classique | non supporté |
| `Classic/TextInput` | Classique | supporté |
| `Classic/Toggle` | Classique | supporté |
| `DataCard` | Classique | supporté |
| `DataGrid` | Classique | supporté |
| `DataTable` | Classique | supporté |
| `DataTableColumn` | Classique | supporté |
| `EntityForm` | Classique | non supporté |
| `Export` | Classique | non supporté |
| `FluidGrid` | Classique | supporté |
| `Form` | Classique | supporté |
| `FormViewer` | Classique | supporté |
| `FormsPro` | Classique | non supporté |
| `Gallery` | Classique | supporté |
| `GroupContainer` | Classique | supporté |
| `Hexagon` | Classique | non supporté |
| `HtmlViewer` | Classique | supporté |
| `Image` | Classique | supporté |
| `Import` | Classique | non supporté |
| `Label` | Classique | supporté |
| `Legend` | Classique | non supporté |
| `LineChart` | Classique | non supporté |
| `ListBox` | Classique | supporté |
| `Lookup` | Classique | supporté |
| `Microphone` | Classique | non supporté |
| `Octagon` | Classique | non supporté |
| `PDFViewer` | Classique | non supporté |
| `PartialCircle` | Classique | non supporté |
| `PenInput` | Classique | non supporté |
| `Pentagon` | Classique | non supporté |
| `PieChart` | Classique | non supporté |
| `PowerBI` | Classique | non supporté |
| `Rating` | Classique | supporté |
| `Rectangle` | Classique | supporté |
| `RichTextEditor` | Classique | non supporté |
| `SalesNavigatorAccount` | Classique | non supporté |
| `SalesNavigatorLead` | Classique | non supporté |
| `SpeechControl` | Classique | non supporté |
| `Star` | Classique | non supporté |
| `Timer` | Classique | supporté |
| `Triangle` | Classique | non supporté |
| `TypedDataCard` | Classique | supporté |
| `Video` | Classique | non supporté |
| `DataWedgeScanner` | Moderne | non supporté |
| `Geolocation` | Moderne | non supporté |
| `ModernAttachments` | Moderne | non supporté |
| `ModernAvatar` | Moderne | supporté |
| `ModernBadge` | Moderne | supporté |
| `ModernButton` | Moderne | supporté |
| `ModernCard` | Moderne | supporté |
| `ModernCheckbox` | Moderne | supporté |
| `ModernCombobox` | Moderne | supporté |
| `ModernDataGrid` | Moderne | supporté |
| `ModernDataGridColumn` | Moderne | supporté |
| `ModernDatePicker` | Moderne | supporté |
| `ModernDropdown` | Moderne | supporté |
| `ModernIcon` | Moderne | supporté |
| `ModernInformationButton` | Moderne | supporté |
| `ModernLink` | Moderne | supporté |
| `ModernNumberInput` | Moderne | supporté |
| `ModernProgressBar` | Moderne | supporté |
| `ModernRadio` | Moderne | supporté |
| `ModernRating` | Moderne | supporté |
| `ModernSlider` | Moderne | supporté |
| `ModernSpinner` | Moderne | supporté |
| `ModernTabList` | Moderne | supporté |
| `ModernText` | Moderne | supporté |
| `ModernTextInput` | Moderne | supporté |
| `ModernToggle` | Moderne | supporté |
| `NativePdfViewer` | Moderne | non supporté |
| `NativePenInput` | Moderne | non supporté |
| `Breadcrumb` | FluentV9 | supporté |
| `Header` | FluentV9 | supporté |
| `InteractiveText` | FluentV9 | supporté |
| `IoTDeviceManager` | FluentV9 | non supporté |
| `PowerVirtualAgentsChat` | FluentV9 | non supporté |
| `SpinButton` | FluentV9 | supporté |
| `StreamVideo` | FluentV9 | non supporté |
| `Switch` | FluentV9 | supporté |
| `Toolbar` | FluentV9 | supporté |
| `AddressInput` | MixedReality | non supporté |
| `AnnotateInMR` | MixedReality | non supporté |
| `BarcodeReader` | MixedReality | non supporté |
| `BusinessCardReader` | MixedReality | non supporté |
| `Chatbot` | MixedReality | non supporté |
| `Copilot` | MixedReality | non supporté |
| `CopilotAnswer` | MixedReality | non supporté |
| `FormProcessor` | MixedReality | non supporté |
| `Map` | MixedReality | non supporté |
| `MeasureInMR` | MixedReality | non supporté |
| `ObjectDetector` | MixedReality | non supporté |
| `ReceiptProcessor` | MixedReality | non supporté |
| `TextRecognizer` | MixedReality | non supporté |
| `ViewIn3D` | MixedReality | non supporté |
| `ViewInMR` | MixedReality | non supporté |
| `ViewShapeInMR` | MixedReality | non supporté |

## Volet Insérer (relevé du 20/11/2026)

Conditions :
- Studio 3.26112.12, environnement « Développement », app « Relevés parité ».
- Options activées : Contrôles et thèmes modernes, Optimiser pour les appareils, Scanneur de codes-barres web, sélection améliorée de la table de données.
- Méthode : chaque entrée insérée une fois, type lu dans le YAML de l'écran. La correspondance entre libellé et contrôle vient de l'ordre d'insertion ; les noms générés et les `Variant` la confirment.
- Les 9 entrées de « Recommandé » sont des doublons d'autres catégories, donc omises. Les icônes classiques sont toutes du `Classic/Icon`.

Au total : 12 catégories, 91 types distincts.

| Catégorie | Libellé | Type YAML | Au catalogue |
|---|---|---|---|
| Disposition | Conteneur, Conteneur horizontal, Conteneur vertical, Conteneur de grille | `GroupContainer@1.5.0` (`ManualLayout`, `AutoLayout`, `GridLayout`) | oui |
| Disposition | Galerie verticale, horizontale, à hauteur flexible | `Gallery@2.15.0` (modèles prédéfinis : `Image`, `Label`, `Classic/Icon`, `Rectangle`) | oui |
| Disposition | En-tête | `Header@0.0.44` | oui |
| Disposition | Galerie de cartes (Aperçu) | `ModernCardGallery@1.1.0` | **non** |
| Disposition | Grille de données | `ModernDataGrid@1.8.0` | oui |
| Disposition | Table (Aperçu) | `Table@1.0.278` | **non** |
| Disposition | Formulaire | `Form@2.4.4` (`Modern`) | oui |
| Entrée | Bouton | `ModernButton@1.0.0` | oui |
| Entrée | Entrée de texte | `ModernTextInput@1.1.3` | oui |
| Entrée | Entrée numérique | `ModernNumberInput@1.1.2` | oui |
| Entrée | Liste déroulante | `ModernDropdown@1.0.3` | oui |
| Entrée | Zone de liste déroulante | `ModernCombobox@1.1.2` | oui |
| Entrée | Sélecteur de date | `ModernDatePicker@1.0.2` | oui |
| Entrée | Case à cocher | `ModernCheckbox@1.0.2` | oui |
| Entrée | Bouton d'option | `ModernRadio@1.0.2` | oui |
| Entrée | Basculer | `ModernToggle@1.0.1` | oui |
| Entrée | Pièces jointes (Aperçu) | `ModernAttachments@1.4.0` | oui |
| Entrée | Saisie d'adresse (premium) | `AddressInput@1.3.21` | oui |
| Entrée | Entrée du stylo | `PenInput@2.3.0` | oui |
| Entrée | Liste d'onglets | `ModernTabList@1.0.2` | oui |
| Entrée | Barre d'outils (Aperçu) | `Toolbar@2.0.5` | oui |
| Entrée | Curseur | `ModernSlider@1.0.2` | oui |
| Entrée | Évaluation | `ModernRating@1.1.0` | oui |
| Entrée | Zone de liste | `ListBox@2.2.0` | oui |
| Entrée | Éditeur de texte enrichi | `RichTextEditor@2.7.1` | oui |
| Affichage | Carte de mesures (Aperçu) | `ModernMetricCard@1.0.0` | **non** |
| Affichage | Texte | `ModernText@1.0.0` | oui |
| Affichage | Bouton d'informations | `ModernInformationButton@1.0.1` | oui |
| Affichage | Icône | `ModernIcon@1.1.1` | oui |
| Affichage | Avatar | `ModernAvatar@1.1.0` | oui |
| Affichage | Groupe d'avatars (Aperçu) | `ModernAvatarGroup@1.3.0` | **non** |
| Affichage | Persona (Aperçu) | `ModernPersona@1.2.2` | **non** |
| Affichage | Badge | `ModernBadge@1.0.0` | oui |
| Affichage | Carte | `ModernCard@1.3.0` | oui |
| Affichage | Barre de progression | `ModernProgressBar@1.0.0` | oui |
| Affichage | Boucle de progression | `ModernSpinner@1.1.0` | oui |
| Affichage | Lien | `ModernLink@1.0.1` | oui |
| Affichage | Minuteur | `Timer@2.1.0` | oui |
| Affichage | Texte HTML | `HtmlViewer@2.1.0` | oui |
| Média | Image | `Image@2.2.3` | oui |
| Média | Caméra | `Camera@2.4.0` | oui |
| Média | Lecteur de code-barres | `BarcodeReader@1.0.25` (avec ou sans le scanner web) | oui |
| Média | Ajouter une image | groupe `Image@2.2.3` + `AddMedia@2.2.1` | oui |
| Média | Stream (Aperçu) | `StreamVideo@0.0.5` | oui |
| Média | Vidéo | `Video@2.4.2` | oui |
| Média | Audio | `Audio@2.3.1` | oui |
| Média | Microphone | `Microphone@2.2.0` | oui |
| Média | Objet 3D | `ViewIn3D@1.2.23` | oui |
| Média | Importer | `Import@2.1.0` | oui |
| Média | Exporter | `Export@2.1.0` | oui |
| Média | Visionneuse PDF (expérimental) | `PDFViewer@2.5.0` | oui |
| Média | Carte (premium) | `Map@1.8.27` | oui |
| Graphiques | Histogramme | groupe `Label` + `BarChart@2.4.0` + `Legend@2.1.0` | oui |
| Graphiques | Graphique en secteurs | groupe `Label` + `PieChart@2.3.0` + `Legend@2.1.0` | oui |
| Graphiques | Graphique en courbes | groupe `Label` + `LineChart@2.3.0` + `Legend@2.1.0` | oui |
| Graphiques | Vignette Power BI | `PowerBI@2.4.0` | oui |
| Formes | Rectangle | `Rectangle@2.3.0` | oui |
| Formes | Cercle | `Circle@2.3.0` | oui |
| Formes | Flèche précédente, Flèche suivante | `Arrow@2.3.0` | oui |
| Formes | Triangle, Triangle rectangle | `Triangle@2.3.0` (`RightAngled` pour le second) | oui |
| Formes | Quart, demi, trois-quarts de cercle | `PartialCircle@2.3.0` (`HalfCircle`…) | oui |
| Formes | Étoile à 5, 6, 8, 12 branches | `Star@2.4.0` (`12Points`…) | oui |
| Formes | Octogone | `Octagon@2.3.0` | oui |
| Formes | Pentagone | `Pentagon@2.3.0` | oui |
| Intelligence artificielle | Lecteur de carte de visite | `BusinessCardReader@1.0.112` | oui |
| Intelligence artificielle | Traitement des tickets de caisse | `ReceiptProcessor@1.0.112` | oui |
| Intelligence artificielle | Traitement de formulaires | `FormProcessor@1.0.112` | oui |
| Intelligence artificielle | Reconnaissance de texte | `TextRecognizer@1.0.112` | oui |
| Contrôles mobiles (Aperçu) | Visionneuse PDF | `NativePdfViewer@1.0.0` | oui |
| Contrôles mobiles (Aperçu) | Entrée au stylet | `NativePenInput@1.0.0` | oui |
| Contrôles mobiles (Aperçu) | Géolocalisation | `Geolocation@1.0.0` | oui |
| Contrôles mobiles (Aperçu) | Scanner DataWedge | `DataWedgeScanner@1.0.0` | oui |
| Mixed Reality | Afficher dans MR | `ViewInMR@1.0.34` | oui |
| Mixed Reality | Afficher la forme dans MR | `ViewShapeInMR@1.0.24` | oui |
| Mixed Reality | Mesurer en MR | `MeasureInMR@1.0.28` | oui |
| Mixed Reality | Notation dans MR | `AnnotateInMR@1.0.14` | oui |
| Classique | Étiquette de texte | `Label@2.5.1` | oui |
| Classique | Bouton | `Classic/Button@2.2.0` | oui |
| Classique | Galeries vides (verticale, horizontale, hauteur flexible) | `Gallery@2.15.0` (`Vertical`, `Horizontal`, `VariableHeight`) | oui |
| Classique | Formulaire de modification | `Form@2.4.4` (`Classic`) | oui |
| Classique | Formulaire d'affichage | `FormViewer@2.3.4` | oui |
| Classique | Entrée de texte | `Classic/TextInput@2.3.2` | oui |
| Classique | Liste déroulante | `Classic/DropDown@2.3.1` | oui |
| Classique | Zone de liste déroulante | `Classic/ComboBox@2.4.0` | oui |
| Classique | Table de données (Aperçu) | `DataTable@1.0.3` | oui |
| Classique | Sélecteur de dates | `Classic/DatePicker@2.6.0` | oui |
| Classique | Case à cocher | `Classic/CheckBox@2.1.0` | oui |
| Classique | Case d'option | `Classic/Radio@2.3.0` | oui |
| Classique | Bascule | `Classic/Toggle@2.1.0` | oui |
| Classique | Curseur | `Classic/Slider@2.1.0` | oui |
| Classique | Évaluation | `Rating@2.1.0` | oui |
| Icônes classiques | (toutes) | `Classic/Icon@2.5.0` | oui |

### Messages à l'insertion

- **IA, Saisie d'adresse, Carte** : un message « Il s'agit d'un composant Premium » s'affiche ; pour l'IA, « Un utilisateur qui se sert d'une application contenant ce composant doit avoir une licence AI Builder. »
- **Traitement de formulaires** : ouvre le volet « Modèles IA », avec « Nous n'avons trouvé aucun modèle de traitement de formulaires publié. »
- **Saisie d'adresse** : « Impossible d'afficher les résultats de l'adresse. Pour les afficher, activez les services de carte et d'adresse complets dans le centre d'administration. »
- **Vignette Power BI, galeries vides, formulaires** : ouvrent le volet de choix d'une source de données.

### Conclusions

**Types présents dans Studio, absents du catalogue (5)**, tous en Aperçu : `ModernCardGallery`, `Table`, `ModernMetricCard`, `ModernAvatarGroup`, `ModernPersona`.

**Entrées du catalogue jamais vues dans le volet (27)**, cherchées par un second relevé le même jour. Méthode : formulaires classique et moderne, grille de données et table de données sur la table Dataverse « Tâches pp » (`pptst_pptache`, 17 colonnes dont la recherche « Projet ») ; onglet « Mis hors service » des paramètres ; recherche dans le volet Insérer ; « Obtenir plus de composants ».
- **Vus comme enfants** de leur parent : `TypedDataCard@1.0.8` (cartes des formulaires classique et moderne), `DataTableColumn@1.0.1` (table de données), `ModernDataGridColumn@1.2.0` (grille de données).
- **Pas `Lookup`** : la colonne de recherche donne `Classic/ComboBox@2.4.0` dans le formulaire classique et `ModernCombobox@1.1.2` dans le moderne. Les deux formulaires sont des `Form@2.4.4` (variantes `Classic` et `Modern`), jamais `EntityForm`. Seul `TypedDataCard` apparaît, jamais `DataCard`. La grille de données est `ModernDataGrid`, pas `DataGrid`.
- **Onglet « Mis hors service »** : 13 options, dont une seule nomme un contrôle (« Activer la sélection améliorée du contrôle table de données et la propriété Value »). L'option « Legacy barcode scanner » de la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-new-barcode-scanner) n'y figure pas.
- **Recherche dans le volet** (copilot, chatbot, agent, assistant, virtual, parole, voix, speech, sales, linkedin, navigator, forms, iot, appareil, objet, détect, hexa, fil d, breadcrumb, interrupteur, switch, rotation, spin, texte interactif, recherche, lookup, pièce, attach) : aucune entrée nouvelle. Seules des icônes classiques et des entrées déjà relevées sortent.
- **Non vus (24)** : `Attachments`, `Barcode`, `BarcodeScanner`, `Breadcrumb`, `Chatbot`, `Classic/StreamVideo`, `Copilot`, `CopilotAnswer`, `DataCard`, `DataGrid`, `EntityForm`, `FluidGrid`, `FormsPro`, `Hexagon`, `InteractiveText`, `IoTDeviceManager`, `Lookup`, `ObjectDetector`, `PowerVirtualAgentsChat`, `SalesNavigatorAccount`, `SalesNavigatorLead`, `SpeechControl`, `SpinButton`, `Switch`.
- `Attachments` : carte de pièces jointes d'un formulaire SharePoint, déjà relevée et rendue ([support](canvas/docs/fr/support.md#contrôles-rendus)) ; la table Dataverse utilisée ici n'a pas de pièces jointes.

**Familles du catalogue démenties par le volet** :
- La famille `MixedReality` mélange plusieurs catégories du volet. `AddressInput` est dans Entrée, `Map` et `BarcodeReader` dans Média, `BusinessCardReader`, `ReceiptProcessor`, `FormProcessor` et `TextRecognizer` dans Intelligence artificielle. `ViewIn3D` est dans Média. Seuls `ViewInMR`, `ViewShapeInMR`, `MeasureInMR` et `AnnotateInMR` sont dans Mixed Reality.
- `NativePdfViewer`, `NativePenInput`, `Geolocation` et `DataWedgeScanner` sont rangés `React` (modernes) au catalogue, mais forment dans le volet la catégorie « Contrôles mobiles ». Cela confirme la catégorie 1 de [REMISES.md](REMISES.md).
- `StreamVideo` (`FluentV9`) est dans Média. `Header` et `Toolbar` (`FluentV9`) sont dans Disposition et Entrée, ce qui ne contredit pas le catalogue : sa famille désigne une pile technique, pas une catégorie du volet.

### Suites

Déjà reporté dans le catalogue :
- la version des 94 types relevés (champ `version`) ;
- les familles corrigées (`Mobile`, `AIBuilder`, `Copilot`, `Geospatial`, et `MixedReality` réduit à 5) ;
- les 5 types absents, amorcés par `describe_control` le 20/11/2026. `describe_control` n'en donne ni défauts ni variantes. `Table` n'est pas dans `list_controls` (appelé à part) et se dit à éviter au profit de `ModernDataGrid`.

Reste à faire :
- Mettre à jour [REMISES.md](REMISES.md) : la catégorie 1 s'appuie maintenant sur « Contrôles mobiles », et il faut y ajouter `Hexagon`, la famille IA et les 5 nouveaux types.
