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

**But** : obtenir, pour **chaque** entrée du volet Insérer de Studio, son libellé, sa catégorie dans le volet et son type YAML (la valeur de `Control:`), puis comparer cette liste au tableau ci-dessus. On ne fait que relever : on ne touche ni au code, ni au catalogue.

**Où**
- Environnement « Développement » (`https://dev-gd.crm12.dynamics.com`), app canvas **« Relevés »**. C'est un bac à sable : on peut y insérer, supprimer et modifier librement. On ne crée pas d'autre app.
- Studio s'ouvre dans Chrome. Le volet Insérer est la colonne de gauche, ouverte par l'icône **+ Insérer**.

**Étapes**

1. **Préparer l'app.**
   - Ajouter un écran vide nommé `scrReleveControles` et travailler uniquement dedans.
   - Activer tous les contrôles : **Paramètres > Mises à jour**, puis activer **tout** ce qui concerne des contrôles dans les onglets **Nouveau**, **Préversion**, **Expérimental** et **Retiré** (contrôles modernes, scanner de code-barres hérité, etc.).
   - Noter dans la fiche le nom exact de chaque option activée.
   - Enregistrer, puis recharger Studio.
2. **Lister le volet.**
   - Ouvrir **Insérer** et déplier chaque catégorie, une par une.
   - Pour chaque entrée, noter le libellé affiché exactement tel qu'il apparaît (en français) et sa catégorie.
   - Ignorer « Obtenir plus de composants » et les composants de code (PCF), qui sont hors périmètre.
   - Faire une capture par catégorie, pour pouvoir prouver que rien n'a été sauté.
3. **Obtenir le type YAML de chaque entrée.**
   - Insérer l'entrée dans `scrReleveControles`, puis faire clic droit sur le contrôle dans l'arborescence > **Afficher le code**.
   - Noter la valeur de `Control:`, version comprise (par exemple `Classic/Button@2.2.0`).
   - Supprimer le contrôle avant de passer au suivant, pour garder l'écran vide.
   - Si une entrée insère plusieurs contrôles (un formulaire et ses cartes, un graphique et sa légende…), noter tous les types obtenus.
   - Si l'insertion échoue ou demande une source de données ou une connexion, noter le message exact et passer à la suite. Ne rien configurer.
4. **Remplir la fiche** avec un tableau à ajouter sous celui-ci, nommé « Volet Insérer (relevé du JJ/MM/AAAA) » : libellé, catégorie du volet, type YAML, présent au catalogue (oui ou non).
5. **Conclure en trois listes courtes**, sous le nouveau tableau :
   - types relevés dans Studio mais absents du catalogue ;
   - entrées du catalogue jamais vues dans le volet ;
   - familles du catalogue démenties par la catégorie du volet.

**Règles**
- Rien n'est supposé : chaque ligne vient d'une observation (capture ou code affiché). Une valeur non lue s'écrit « non relevé ».
- Ne modifier ni `canvas/reference/controls.json`, ni le code, ni la doc. Les corrections viendront après, par décision explicite.
- Ne pas publier l'app ; l'enregistrer suffit.
- À la fin : supprimer `scrReleveControles` et remettre les options de l'étape 1 dans leur état d'origine (noté avant de les changer).

**Terminé quand** chaque catégorie du volet a sa capture, chaque entrée a une ligne dans le tableau, et les trois listes de l'étape 5 sont remplies, même vides (« aucun »).
