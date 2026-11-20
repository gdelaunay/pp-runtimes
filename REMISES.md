# Fiche : contrôles et fonctions remisés

Les 57 contrôles du catalogue (`canvas/reference/controls.json`) que le front ne rend pas, plus les fonctions sans équivalent local, triés par nature. Chaque catégorie a son propre plan de travail. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) : libellés entre guillemets, catégorie du volet entre parenthèses.

Ordre d'implémentation : [canvas/ROADMAP.md](canvas/ROADMAP.md#frontend-à-rendre).

## 1. Natifs mobiles : relever le comportement sur desktop

Ils ne marchent que dans l'app mobile. Sur desktop, on relève et on reproduit leur comportement d'erreur ; on ne les implémente pas.

| Élément | Comportement hors mobile | Source |
|---|---|---|
| `BarcodeReader` (« Lecteur de code-barres », Média) | Pas de scan dans le navigateur ; avertissement « some features of the app won't work ». En mode Scan Inline, Studio affiche un encadré « ne marche que sur mobile » | [barcode reader](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-barcodereader), [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations), [optimize for devices](https://learn.microsoft.com/power-apps/mobile/optimize-for-devices-controls#device-optimized-properties) |
| `NativePdfViewer` (« Visionneuse PDF »), `NativePenInput` (« Entrée au stylet »), `Geolocation` (« Géolocalisation »), `DataWedgeScanner` (« Scanner DataWedge ») | Catégorie « Contrôles mobiles » du volet, en Aperçu. Comportement sur desktop non documenté | volet Insérer |
| `ReadNFC` (fonction) | Erreur si la gestion des erreurs au niveau des formules est active ; sinon message à l'utilisateur et enregistrement vide | [ReadNFC](https://learn.microsoft.com/power-platform/power-fx/reference/function-readnfc) |

À relever sur le player web : texte exact de l'avertissement ou du message, endroit où il s'affiche, rendu du contrôle.

## 2. Navigateur, avec des conditions

Ils fonctionnent dans le navigateur, sauf sur certaines plateformes. Hors support, le player affiche le même avertissement.

| Élément | Restriction | Source |
|---|---|---|
| `Camera` (« Caméra », Média) | Pas dans le navigateur sur iOS | [limitations](https://learn.microsoft.com/power-apps/maker/canvas-apps/control-limitations) |
| `Microphone` (« Microphone », Média) | Edge Chromium, Chrome, Firefox, Android, iOS uniquement ; enregistrement en OGG dans le navigateur | [microphone](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-microphone) |

## 3. Service externe ou premium

Ils dépendent d'un service Microsoft ou d'une licence.

- `PowerBI` (« Vignette Power BI », Graphiques) ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-power-bi-tile))
- `StreamVideo` (« Stream », Média, Aperçu) ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-stream-video))
- Géolocalisation, premium : `Map` (« Carte », Média), `AddressInput` (« Saisie d'adresse », Entrée)
- AI Builder, premium (Intelligence artificielle) : `BusinessCardReader` (« Lecteur de carte de visite »), `ReceiptProcessor` (« Traitement des tickets de caisse »), `FormProcessor` (« Traitement de formulaires »), `TextRecognizer` (« Reconnaissance de texte »)

Messages de Studio à l'insertion :
- **IA, Saisie d'adresse, Carte** : « Il s'agit d'un composant Premium » ; pour l'IA, « Un utilisateur qui se sert d'une application contenant ce composant doit avoir une licence AI Builder. »
- **Traitement de formulaires** : ouvre le volet « Modèles IA », avec « Nous n'avons trouvé aucun modèle de traitement de formulaires publié. »
- **Saisie d'adresse** : « Impossible d'afficher les résultats de l'adresse. Pour les afficher, activez les services de carte et d'adresse complets dans le centre d'administration. »
- **Vignette Power BI** : ouvre le volet de choix d'une source de données.

## 4. Réalité mixte

Ils demandent un appareil de réalité augmentée. Comportement sur desktop à relever, comme la catégorie 1.

- Mixed Reality : `ViewInMR` (« Afficher dans MR »), `ViewShapeInMR` (« Afficher la forme dans MR »), `MeasureInMR` (« Mesurer en MR »), `AnnotateInMR` (« Notation dans MR »)
- `ViewIn3D` (« Objet 3D », Média) : affiche un modèle 3D dans l'écran

## 5. Rendu local, à implémenter

Rien ne les bloque, ils ont simplement été remis à plus tard.

- Graphiques : `BarChart` (« Histogramme »), `PieChart`, `LineChart`, `Legend`. Chaque entrée du volet insère un groupe titre (`Label`) + graphique + légende.
- Formes : `Triangle` (dont « Triangle rectangle »), `PartialCircle`, `Star`, `Octagon`, `Pentagon`
- `PenInput` (« Entrée du stylo »), `RichTextEditor`
- `Audio`, `Video`
- `PDFViewer` (« Visionneuse PDF », Média, expérimental) : `Document` accepte une URL (HTTPS, accès anonyme, CORS autorisé, d'après la [doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-pdf-viewer)) ou du base64
- `Import`, `Export` : à vérifier, la doc renvoie à des limitations propres ([doc](https://learn.microsoft.com/power-apps/maker/canvas-apps/controls/control-export-import#limitations))
- Modernes : `ModernAttachments` (« Pièces jointes », Aperçu), `ModernCardGallery` (« Galerie de cartes », Aperçu), `ModernMetricCard` (« Carte de mesures », Aperçu), `ModernAvatarGroup` (« Groupe d'avatars », Aperçu), `ModernPersona` (« Persona », Aperçu). Les quatre derniers n'ont aucun défaut au catalogue (`describe_control` n'en donne pas) : à relever avant de les rendre.
- `Table` (« Table », Disposition, Aperçu) : `describe_control` le dit à éviter au profit de `ModernDataGrid`.

## 6. Legacy : Studio ne les insère plus

Au catalogue, mais aucune entrée du volet, aucune option ni aucune recherche ne les insère : on ne les trouve que dans des apps existantes.

- Code-barres : `Barcode`, `BarcodeScanner` (l'option « Legacy barcode scanner » de la doc n'existe plus dans Studio)
- Services : `Classic/StreamVideo`, `PowerVirtualAgentsChat`, `SalesNavigatorAccount`, `SalesNavigatorLead`, `FormsPro`, `IoTDeviceManager`
- IA et Copilot : `ObjectDetector`, `Chatbot`, `Copilot`, `CopilotAnswer`, `SpeechControl`
- `EntityForm`, `Hexagon`

## 7. Fonctions liées à l'hôte ou à la plateforme

- `PDF` (expérimentale : rendu d'un écran ou d'un conteneur)
- `ShowHostInfo`
- `AI*` (modèles d'IA de Power Platform)
- `Dataverse.Unmask` (colonnes masquées)
