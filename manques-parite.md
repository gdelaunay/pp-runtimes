# Manques de parité du runtime canvas

Relevé des limites de [support.md](canvas/docs/fr/support.md) et de la [ROADMAP](canvas/ROADMAP.md), au 17/11/2026. Un item = un écart avec Power Apps, ou une absence. Les points seulement supposés (non relevés) sont à part, en fin de fichier.

## Moteur et app

- `ScreenTransition` ignoré (ni moteur, ni protocole, ni front).
- `ShowStatusBar` reçu, sans rendu (effet propre à l'app mobile native, non mesurable).
- `DocumentAppType` inconnu → défauts téléphone (seuls `Phone`, `DesktopOrTablet`, `Web` vus).
- `App.SizeBreakpoints` absent du fil : le protocole ne transporte pas de table.
- Thèmes classiques (`References/Themes.json`) non lus (déjà matérialisés dans le YAML).
- `Font` classique sans règle : le runtime rend la police du thème, Studio affiche une case vide.
- Opération de connecteur sans réponse : `true`, là où Studio a un booléen « vide » (`false` en texte).
- Médias : un texte égal au nom d'un média est pris pour ce média (Studio : URL relative).
- Images externes : le runtime attend la fin du téléchargement, le player publie d'abord des mesures à 0.

## Fonctions

- Sans équivalent local, à trancher : `PDF`, `ReadNFC`, `ShowHostInfo`, `AI*`, `Dataverse.Unmask`.
- Signaux sans effet : `Copy`, `Download`, `Print`, `Exit`, `RequestHide`, `Enable`, `Disable`.
- `Launch` noté dans le rapport, n'ouvre rien.
- `SaveData`/`LoadData` : en mémoire, vidé à chaque cas.
- `Confirm` sans front : toujours faux.
- `Concurrent` : arguments évalués en séquence.
- `Validate` (forme record) : changements en variable ou en formule vérifiés dans l'ordre des noms (ordre de Studio dans ce cas non relevé).
- `Validate` sur une ligne existante : pas le « Le champ « Id » est obligatoire. » de Studio.

## Composants

- Bibliothèque introuvable : instance opaque, sans erreur de chargement.
- La copie publiée du composant dans le `.msapr` n'est pas lue : le runtime exécute les sources de la bibliothèque, modifications non publiées comprises.

## Formulaires

- `NewForm`/`ViewForm` gardent l'erreur comme `EditForm` (non relevé).
- Valeur hors contrainte : erreur de carte, mais le formulaire reste `Valid`.

## Galeries

- Sélection après deux suppressions sans lecture entre elles : calculée sur la position d'avant la première.
- Lignes lues une fois, 500 au plus, pas par paquets.
- Player : après rechargement, le compteur d'une galerie non triée retombe à 200 (cause inconnue) ; runtime : 100.
- Défilement après rechargement (retour en haut, saut vers ~200) non reproduit.
- `Transition` non rendu.
- Lignes hors champ : une de chaque côté (le player en rend parfois plus).

## Tables et données

- Tables en mémoire : seules la longueur maximale, les colonnes requises et la clé d'`Update` sont vérifiées (pas `MinValue`/`MaxValue`).
- Propriétaire des lignes simulées : toujours l'utilisateur courant.
- Colonnes que Studio ne lit pas (non utilisées par l'app) : remplies par le runtime, vides dans Studio.
- Sources hors Dataverse, SharePoint, SQL Server, Excel, connecteurs WADL : noms connus, non typés.
- `Patch` upsert : propriétaire d'une ligne d'origine appartenant à un autre utilisateur non relevé.
- SharePoint : pièces jointes non typées ; `Choices` d'une colonne de liste vide ; personne et image écrites sans vérification.
- Excel : date illisible lue vide (erreur dans Studio).

## Délégation

- `CountRows` d'une table > 50 000 lignes : erreur (Power Apps lit un nombre approché en cache).
- Évalués sur les 500 lignes en cache au lieu d'être délégués : `ShowColumns`/`AddColumns` sur une requête déléguée, tri sur un choix, `in` sur un choix multiple, condition sur une colonne N-N.
- Connecteurs tabulaires : `IsBlank`, `CountRows`, `CountIf` sur les 500 premières lignes.

## Connecteurs

- Opérations à corps binaire (envoi de photo…) absentes.
- En direct : connexion = la première active de l'environnement ; pas de connexion OAuth en CI.

## Rendu : contrôles absents

- Remisés de la ROADMAP : `Camera`, `BarcodeScanner`/`BarcodeReader`/`Barcode`, `Microphone`, `Audio`, `Video`, `PowerBI`, `PDFViewer`, `FormsPro`, `Export`, `Import`, `BarChart`, `LineChart`, `PieChart`, `Legend`, `Triangle`, `Pentagon`, `Hexagon`, `Octagon`, `Star`, `PartialCircle`, `PenInput`, `RichTextEditor`, `SpeechControl`, `SalesNavigatorAccount`, `SalesNavigatorLead`, `EntityForm`, `ModernAttachments`, `Geolocation`, `DataWedgeScanner`, `IoTDeviceManager`, `NativePdfViewer`, `NativePenInput`, `PowerVirtualAgentsChat`, `StreamVideo`.
- Au catalogue mais absents de la liste des remisés : `AddressInput`, `Map`, `Classic/StreamVideo`, `Chatbot`, `Copilot`, `CopilotAnswer`, AI Builder (`BusinessCardReader`, `FormProcessor`, `ObjectDetector`, `ReceiptProcessor`, `TextRecognizer`), réalité mixte (`AnnotateInMR`, `MeasureInMR`, `ViewIn3D`, `ViewInMR`, `ViewShapeInMR`).
- Composants PCF : hors périmètre.

## Rendu : contrôles partiels

- `Classic/Toggle` : `Default` appliqué même en `Disabled` ; pas de `PressedFill` propre.
- `Rating` : `ShowValue` non rendu ; étoiles en SVG (police « Symbols » au player).
- `ListBox` : clavier (flèches, Espace) non rendu.
- `Classic/DropDown` : `aria-activedescendant` et clavier non rendus.
- `Classic/DatePicker` : `IsEditable`, `Format` autre que `ShortDate`, `DateTimeZone`, jour courant, clavier dans la grille ; calendrier maison (pas Pikaday).
- `Classic/ComboBox` : `SelectMultiple` faux, liste vide, clavier, survol et appui non rendus ; un seul `DisplayFields` affiché.
- `Lookup` : n'ouvre rien (comme au relevé, mais `Items` jamais lu).
- `Attachments` : `Items` non lu, pièces limitées à la session ; une seule icône (image).
- `AddMedia` : `Error`, `UseMobileCamera` non rendus.
- `Timer` : région live « Dernier état du minuteur » absente.
- `ModernButton` : `Icon`, `Layout` non rendus.
- `ModernDropdown`/`Combobox`/`Radio`/`TabList` : défaut hors schéma ou fonction interdite évalués (Studio refuse à la compilation).
- `ModernCombobox` : bouton ✕ d'effacement absent.
- `ModernNumberInput` : champ effacé envoyé en blank (à vérifier contre le player).
- `ModernDatePicker` : chiffres sans séparateur (`15032025`) refusés, le player les garde.
- `ModernCard` : `Image`, `HeaderImage` non rendus.
- `ModernInformationButton` : pas de composant Fluent, bouton subtil.
- `Header` : `Logo`, `UserImage`, `IsLogoVisible`, `Style`, marges non rendus.
- `Toolbar` : `Items` non lu.
- `FluidGrid` : pas un arrêt de tabulation, `FocusedBorderThickness` sans effet.
- `GroupContainer` : ombres autres que `None` et `Light` non rendues.
- `DataGrid` : répartition `AutoWidth` à l'exécution non reproduite ; pas de poignée de redimensionnement.
- `DataTable` : `AutoWidth` sans effet ; texte de la ligne sélectionnée en `SelectedColor` (player : `rgb(36,36,36)`).
- `ModernDataGrid` : `ShowAIRowSummary` sans rendu (comme au player).

## Rendu : comportements

- Survol et appui : en CSS (`:hover`, `:active`), pas en JS ; appui tenu pointeur sorti rendu seulement sur les formes et le bouton.
- `Lookup`, `Attachments`, `AddMedia`, `Slider` : pas d'état de survol ni d'appui.
- Anneau de focus classique : dans la boîte, suit l'échelle (player : surcouche hors échelle).
- Sous-fenêtre de dev pas en iframe : la tabulation sort vers la page hôte.
- Modernes : pas les arrêts inertes `data-tabster-dummy` du player.
- Mode Fixe : l'échelle est recalculée au redimensionnement (le player ne la recalcule pas).
- Réactif : `App.Width` en pixels CSS (le player compte en pixels physiques).
- `AutoHeight` : `Height` vaut la déclarée jusqu'au premier rapport du front.
- Positions des enfants de conteneur mises à jour aussitôt (Studio : avec un temps de retard).

## Supposé, non relevé

- `GroupContainer` : enfant masqué sorti du calcul.
- `Classic/Icon` : suivi de `Color` autre que le défaut.
- `Classic/DropDown` : bordure du volet, chevron, hauteur des lignes.
- `ListBox` : hauteur des lignes.
- `Classic/DatePicker` : largeur de l'icône, lignes de la liste des années, nom accessible complet.
- `Classic/ComboBox` : `Selected` en choix multiple, comportement de `SelectMultiple` faux.
- `Attachments` : écart icône → nom, rouge de la ligne d'erreur, propriétés du focus.
- `AddMedia` : ajustement de l'image.
- `HtmlViewer` : `DisplayMode` Disabled.
- `Circle`/`Arrow` : `BackArrow`, tirets et pointillés de `BorderStyle`.
- `Classic/Slider` : `Layout` vertical.
- `ShowNavigation` des galeries : géométrie et look des boutons.
- `DataTable` : hauteurs d'en-tête et de ligne, marges, `NoDataText`.
- `ModernDatePicker` : `Short`, `YearMonth`.
- `ModernDataGrid` : variantes de colonnes hors `Text`/`Value`.
- `AutoHeight` dans un conteneur auto ou grille.
- `AutoHeight` de `ModernLink` et `InteractiveText` : marges autour du texte.
- Image externe en cours de téléchargement : mesures au player.
- Focus : noms calculés des modernes, `SetFocus` sur un conteneur, zoom `Ctrl`+`+`/`-`, tout l'aperçu de Studio.
