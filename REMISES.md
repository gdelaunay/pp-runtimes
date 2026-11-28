# Fiche : contrôles et fonctions remisés

Tous les contrôles du catalogue (`canvas/reference/controls.json`) sont rendus, hors non supportés ([support](canvas/docs/fr/support.md#non-rendu)). Restent ce qui est relevé mais pas encore reporté dans le runtime, et ce qui reste à relever. Sources :
- la doc Microsoft Learn ;
- le volet Insérer de Studio 3.26112.12, relevé le 20/11/2026 ([insert-pane.json](canvas/reference/studio/insert-pane.json)) ;
- les relevés du player web et de Studio (20/11/2026, 25/11/2026, 27/11/2026 et 28/11/2026), reportés dans [support](canvas/docs/fr/support.md), le [catalogue](canvas/reference/controls.json), la présente fiche et le [rapport du 28/11](RELEVES-STUDIO.md).

## Relevé, à reporter

Mesures faites le 28/11/2026, détaillées dans [RELEVES-STUDIO.md](RELEVES-STUDIO.md) (un lot par section) : à reporter dans le rendu, le moteur, [support](canvas/docs/fr/support.md) et le [catalogue](canvas/reference/controls.json).

### Contrôles

- **`ModernCardGallery`** (L1) — chevron d'un groupe replié, `OnSelect` et `OnChange`.
- **`ModernMetricCard`** (L1) — nom accessible d'une tendance négative (« Minus », en anglais) et neutre.
- **`ModernAvatarGroup`** (L1) — disposition `Spread`, pas par défaut.
- **`ModernNumberInput`** (L1) — `Precision`.
- **`FluidGrid`** (L1) — `AcceptsFocus` vrai.
- **`ModernAttachments`** (L2) — pièces (ajout, suppression, maximum, types), `Items`, forme des enregistrements, `LastError`, `DropZoneVisibility`, style de la zone de dépôt, Disabled et View.
- **`Classic/DatePicker`, `Classic/Slider`, `Image`** (L3) — survol et appui, `EXIFOrientation` des GIF, BMP, WebP.
- **`Audio`, `Video`** (L4) — barre et son masquage, volume, plein écran, sous-titres, `ImagePosition`, `Start` au chargement, relance après la fin, `DisplayMode`, bordure et focus.
- **`Microphone`, `Camera`, `Barcode` (legacy)** (L5) — `Image` et `ImagePosition`, `Reset`, flux (`StreamRate`, `Stream`, `OnStream`), `AvailableDevices`, caméra refusée, cadre de détection.
- **`PenInput`** (L6) — `Image`, moment d'`OnSelect`, `Strokes` (inutilisable en formule), `RecognizedText`, gomme, `Reset`, `Input`, icônes.
- **`PDFViewer`, `NativePdfViewer`** (L7) — barre, `OnStateChange`, `CurrentPage`, `Page`, `Zoom`, `FindText` et `FindNext`, mot de passe, document vide, délai du calque d'échec ; `NativePdfViewer` Disabled.
- **`RichTextEditor`** (L8) — `HtmlText`, moment d'`OnChange`, `Size`, boîte du lien, listes, HTML des mises en forme, focus.
- **`ViewIn3D`** (L9) — éclairage, cadrage, boutons clavier, échec de `Source`, pins et `Selected`, `Object*`, événements.
- **`BarChart`, `LineChart`, `PieChart`, `Legend`** (L10) — focus clavier, `Disabled`, `Items` vide, police des étiquettes, `Legend` désactivée.
- **`ViewInMR`, `ViewShapeInMR`, `MeasureInMR`, `AnnotateInMR`** (L11) — « Cliquez ici » sans lien.

### Fonctions et app

- **Fonction `PDF`** (L12, expérimentale, [doc](https://learn.microsoft.com/power-platform/power-fx/reference/function-pdf)) : erreur sans l'option, référence de blob avec. `PDFViewer` est rendu ([support](canvas/docs/fr/support.md#contrôles-rendus)).
- **Transitions d'écran inverses** (L12) : `Cover` ↔ `UnCoverRight`, `UnCover` ↔ `CoverRight` au retour (`Back`).
- **Ombre `Semilight`** des conteneurs (L12).

## À relever

Bloqués sur un relevé au player : sans mesure, pas de rendu fidèle (même règle de relevé et de fixture que le reste, [ROADMAP](canvas/ROADMAP.md#frontend-à-rendre)).

- **`ModernCardGallery`** — état de chargement (`IsLoading`, une sortie ; `LoadingStateText`) jamais obtenu au player : ni en changeant le filtre d'`Items`, ni par `Refresh`, ni en affichant une galerie masquée (elle évalue `Items` même masquée et se monte déjà remplie), ni sur réseau lent (l'ancien contenu reste, puis est remplacé d'un coup). (à noter dans [écarts assumés](canvas/docs/fr/support.md#écarts-assumés).)
- **Pages d'une galerie sur SQL Server et Excel** : même protocole que SharePoint supposé ; demande une connexion. (à noter dans [écarts assumés](canvas/docs/fr/support.md#écarts-assumés).)

Les contrôles mobiles (`NativePenInput`, `NativePdfViewer`, `Geolocation`) et le format de `Data.zip` (`Import`, `Export`) ne se relèvent pas : [écarts assumés](canvas/docs/fr/support.md#écarts-assumés).
