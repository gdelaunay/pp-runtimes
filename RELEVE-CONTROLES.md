# Fiche de relevé : liste des contrôles

Il s'agit de vérifier que la liste des contrôles est complète. Celle qu'on a aujourd'hui vient de `canvas/reference/controls.json` : 113 contrôles, tirés de `describe_control` du serveur MCP `canvas-authoring`. Rien ne garantit que ce catalogue soit exhaustif, ni que ses familles soient justes. On le compare donc au volet **Insérer** de Studio.

## Piste actuelle

« Supporté » : contrôle rendu par le front ([support](canvas/docs/fr/support.md#contrôles-rendus)). Au total, 61 supportés et 52 non supportés. « Famille » : le champ `family` du catalogue.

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

## Déjà suspect

- **Famille `MixedReality`** : elle regroupe à tort de la géolocalisation (AddressInput, Map), de l'IA (BusinessCardReader, FormProcessor, ObjectDetector, ReceiptProcessor, TextRecognizer, Copilot, CopilotAnswer, Chatbot) et le lecteur de code-barres (BarcodeReader). Seuls AnnotateInMR, MeasureInMR, ViewIn3D, ViewInMR et ViewShapeInMR sont de la réalité mixte.
- **Absents de [REMISES.md](REMISES.md)** : les 16 de cette famille, `Barcode` et `Classic/StreamVideo`.
- **Codes-barres** : `Barcode`, `BarcodeScanner` et `BarcodeReader` coexistent. Il faut établir la correspondance avec les contrôles de la doc : lecteur de code-barres, scanner retiré, scanner web.
- **Doublons apparents** : `StreamVideo` et `Classic/StreamVideo`, `Switch` et `ModernToggle`, `SpinButton` et `ModernNumberInput`.

## Relevé Studio à faire

1. Dans l'app Relevés, ouvrir le volet **Insérer** et noter chaque entrée, avec sa catégorie dans le volet.
2. Activer les fonctionnalités à venir, y compris les retirées (Paramètres > Fonctionnalités à venir : Préversion, Expérimental, Retiré), puis noter les entrées qui apparaissent en plus.
3. Insérer chaque entrée absente du tableau et lire son type dans le YAML.
4. Mettre à jour le tableau : ajouter les contrôles manquants, corriger les familles, signaler les entrées du catalogue absentes du volet.
