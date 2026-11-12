# Relevés à faire dans Power Apps Studio

Comportements à mesurer dans Studio et au player avant de coder les items « Frontend à rendre » et « À combler » de [canvas/ROADMAP.md](canvas/ROADMAP.md). Un relevé fait et reproduit sort d'ici.

## Consignes pour l'agent qui relève

**Mission** : mesurer dans Studio et au player, **sans toucher au code** du dépôt. Le livrable est un rapport, `RELEVES-STUDIO.md` à la racine, qu'une autre session reprend **sans aucun contexte** pour implémenter.

**Accès** : Power Apps Studio dans Chrome, environnement gd-dev (`https://dev-gd.crm12.dynamics.com`, tables `pptst_`, relation N-N Essais pp ↔ Contacts). Les listes SharePoint sont sur GOULWEN-DEV (`https://syd-sandbox-gd.crm12.dynamics.com`, solution `PPRuntimeTests` seulement). Ne jamais écrire ailleurs.

**Méthode** :
- app canvas vierge tablette (1366×768), fr-FR ; une app par lot de relevés, nommée d'après lui ;
- contrôles posés par collage YAML : taper le YAML dans Paramètres → Général → Description, le copier, puis clic droit sur le canevas, Échap, clic, 1 s d'attente, `Ctrl+V`. 10 contrôles au plus par collage (le champ tronque vers 1 700 caractères) ;
- valeurs exactes : bouton `Copy(JSON(…))` au player puis lecture du presse-papiers, plutôt qu'un `Label` lu à l'écran ;
- rythme d'événements : compteur (`Set(n, n+1)`) ou Monitor ; requêtes réseau : Monitor ;
- look : DOM de l'iframe du player (`#fullscreen-app-host`) — tailles, couleurs, polices, padding, états normal / hover / pressed / focus / disabled ;
- un geste que les événements synthétiques ne font pas (glisser) : le demander à l'utilisateur ;
- un accès qui bloque (licence, contrôle indisponible) : le noter et passer, **ne jamais deviner une valeur**.

**Rapport** (`RELEVES-STUDIO.md`), autonome :
- en tête : date, environnement, app(s) créées, conditions (taille, format, langue, thème) ;
- une section par section de ce fichier, mêmes titres ;
- pour chaque mesure : la formule ou le YAML exact posé, la valeur exacte lue, comment elle a été lue ; tables markdown ;
- verdict face à l'hypothèse écrite ici : ✅ confirmée, ❌ contredite, ➕ comportement nouveau, ⛔ non relevé (avec la raison) ;
- le YAML complet de chaque app de relevé (« Afficher code » sur l'écran), en annexe, pour la refaire ;
- aucune proposition de code : seulement ce qui a été observé.


## Frontend à rendre

### GroupContainer

| Mesure | Détail |
|---|---|
| Défauts | `Variant` (manuel, horizontal, vertical), `Fill`, `BorderColor`, `BorderThickness`, `RadiusTopLeft`…, `DropShadow`, `Padding*` d'un conteneur inséré |
| Auto-layout horizontal / vertical | `LayoutJustifyContent`, `LayoutAlignItems`, `LayoutGap`, `LayoutWrap`, `LayoutOverflowX/Y` : position (`X`, `Y`) et taille rendues des enfants pour chaque valeur |
| Enfants | `FillPortions`, `LayoutMinWidth`/`LayoutMinHeight`, `AlignInContainer` (dont `SetByContainer`) ; `X`/`Y` d'un enfant lus en formule (valent-ils la position calculée ?) |
| Débordement | contenu plus grand que le conteneur : barre de défilement, rognage |
| Grid | `gridLayoutInputs` du catalogue : colonnes, lignes, placement d'un enfant |
| Accessibilité | rôle et nom du conteneur, ordre de tabulation des enfants |

### Gallery

| Mesure | Détail |
|---|---|
| Défauts | `TemplateSize`, `TemplatePadding`, `ShowScrollbar`, `ShowNavigation`, `NavigationStep`, `Transition`, `WrapCount` |
| Hauteur variable | `Classic/Gallery` « hauteur flexible » : hauteur d'une ligne d'après ses enfants (`AutoHeight` d'un label) |
| Sélection | `Selected` au chargement (1re ligne ?), après clic sur une ligne, après rechargement de `Items` (reste, revient à la 1re, blank ?) ; `Default` ; `OnSelect` de la galerie vs d'un enfant |
| Défilement | remise en haut au changement de `Items` ; chargement de la page suivante (Dataverse : 100 lignes ? à quel seuil de défilement) |
| `AllItems`, `AllItemsCount`, `VisibleIndex` | valeurs selon le défilement |
| Accessibilité | `role="list"`, `aria-label`, `listitem`, `aria-posinset`/`aria-setsize`, tabulation ligne par ligne, Entrée sur une ligne |

### Form / DataCard

| Mesure | Détail |
|---|---|
| Disposition | `Columns`, `Layout` (vertical/horizontal), `WidthFit`, `X`/`Y`/`Width` des cartes ; FluidGrid : `Height` d'une carte selon son contenu |
| Cartes | défauts d'une carte générée (`DataCardKey`, `DataCardValue`, `ErrorMessage`, `StarVisible`) |
| Modes | `FormMode` (`New`, `Edit`, `View`) : contrôles rendus dans chaque mode |
| Soumission | `SubmitForm` : `OnSuccess`/`OnFailure`, `Unsaved`, `Valid`, `Error`, `LastSubmit` ; `ResetForm`, `NewForm`, `EditForm`, `ViewForm` |
| Validation | champ requis vide : message, `Valid`, rendu de l'erreur |

### DataTable et ModernDataGrid

| Mesure | Détail |
|---|---|
| DataTable | en-têtes, largeur des colonnes (`Width`, `AutoWidth`), sélection, `Selected`, défilement, couleurs et tailles (`HeadingFill`, `HeadingSize`, `SelectedFill`, `HoverFill`) |
| `ModernDataGrid` | rendu Fluent, colonnes (`ModernDataGridColumn`), tri au clic d'en-tête, sélection simple/multiple, `Selected`/`SelectedItems` |

### Classiques restants

Pour chacun : défauts, look (états normal, hover, pressed, focus, disabled), sorties et rythme de `OnChange`, accessibilité (rôle, nom, clavier).

| Contrôle | En plus |
|---|---|
| `Classic/DropDown` | liste ouverte, `Default`, `AllowEmptySelection`, nom composé « étiquette. valeur » |
| `Classic/CheckBox`, `Classic/Toggle` | `Value`, `OnCheck`/`OnUncheck`, `TrueText`/`FalseText` (Toggle) |
| `Classic/Radio` | `Layout`, `RadioSize`, `Selected` |
| `Classic/Slider` | `Layout`, `ShowValue`, rythme d'`OnChange` au glissé |
| `Classic/DatePicker` | calendrier ouvert, `Format`, `StartYear`/`EndYear`, `IsEditable` |
| `Classic/ComboBox` | recherche, `SelectMultiple`, `DisplayFields`, `SearchFields` |
| `Circle`, `Arrow` | look |
| `HtmlViewer` | balises gardées ou retirées, CSS, liens |
| `Timer` | `Duration`, `Repeat`, `AutoStart`, `AutoPause`, `OnTimerStart`/`OnTimerEnd`, `Value` pendant le décompte, texte affiché |
| `Rating` | `Max`, `RatingFill`, `ReadOnly`, `Value` au clic et au survol |
| `ListBox` | sélection multiple, `SelectMultiple` |
| `Lookup` | rendu et recherche |
| `Attachments`, `AddMedia` | rendu vide et avec fichiers |
| Icônes | les 180 (table de `Icon.*`) : extraire les SVG du player, viewBox et chemins |

## À combler

### Délégation d'un filtre sur une relation N-N

**Question** : Power Apps délègue-t-il une condition sur une colonne N-N à Dataverse, ou l'évalue-t-il sur les 500 lignes en cache ? Le runtime ne la délègue pas. La doc de Microsoft ne cite pas les N-N dans sa table de délégation Dataverse et dit que `in` sur une colonne d'une table liée n'est pas délégué ; Dataverse sait le faire (`$filter=<navigation>/any(c: …)`), sans que ça dise rien du player.

Relation Essais pp ↔ Contacts (fixture `N2N`), `Items` d'une galerie :

| Formule | Avertissement de délégation ? |
|---|---|
| `Filter('Essais pp', CountRows(Contacts) > 0)` | |
| `Filter('Essais pp', !IsEmpty(Contacts))` | |
| `Filter('Essais pp', "Anne" in Contacts.Nom)` | |
| `Filter('Essais pp', LookUp(Contacts, Nom = "Anne") <> Blank())` | |
| `CountIf('Essais pp', CountRows(Contacts) > 0)` | |

Confirmer par Monitor (`$filter` avec `any`, ou lecture de 500 lignes). **Suite** : aucune déléguée → rien à coder, retirer l'écart de la roadmap ; sinon lambdas `any`/`all` dans DataWorld, condition N-N dans `Builder` et les trois stores, test en direct mémoire ↔ Dataverse.

### Relations N-N au niveau formule

Sur un player **publié** (l'aperçu ne suffit pas) : `Relate` d'une association déjà présente, `Unrelate` d'une association absente → erreur rendue ? `Errors()` ? `IfError` déclenché ?

### Thèmes classiques : défauts omis du YAML

`Themes.json` est lu sur les exports existants : une `palette` de 71 entrées que seuls ses `styles` référencent (`%Palette.X%`), aucune formule n'y accède ; les styles sont les valeurs que Studio écrit dans les propriétés à l'insertion. Reste un écart : dans l'app `TestStudio` (thème classique par défaut), le `Label` n'a pas de `Size` dans le YAML ; le style du thème dit 13, le catalogue 21.

| Mesure | Détail |
|---|---|
| `Label.Size` au player | app à thème classique (`defaultTheme`), label inséré sans toucher à `Size` : 13 ou 21 ? Même question sous un thème moderne |
| Autres omissions | `Classic/Button.Size` (catalogue 24, style ?), `Classic/TextInput.Size` (21), `FontWeight` : valeur au player d'une propriété absente du YAML |

**Suite** : 13 → les défauts d'un contrôle classique dépendent du thème : lire les `styles` de `Themes.json` comme défauts ; 21 → rien à faire, retirer l'item.

### Images : URL externes

Le runtime télécharge l'image et attend la fin du téléchargement pour la mesurer ; injoignable : mesures blank. À relever, `Image` = URL externe (`https://…png`) avec `CalculateOriginalDimensions` vrai : `OriginalWidth`/`Height`, `Displayed*`, `EXIFOrientation` au player, leur valeur pendant le chargement (blank puis valeur ?) et pour une URL injoignable (blank ou 0 ?).

### Images : colonne image Dataverse

Le runtime sert `Value` (miniature) et `Full` (format réel) en URL de l'hôte, téléchargées à la demande. À relever :

| Mesure | Détail |
|---|---|
| Forme des valeurs | `Text(ThisItem.Photo.Value)`, `Text(ThisItem.Photo.Full)` (`Image/download.aspx?…&Full=true` ?) |
| `Full` sans format réel | colonne à `CanStoreFullImage` faux (`pptst_photo` de gd-dev) : `Full` affiche la miniature (hypothèse du runtime), rien, ou une erreur ? |
| Mesures | `OriginalWidth`/`Height` d'un contrôle Image sur `ThisItem.Photo.Full` et `.Value` |

### Patch d'une ligne recréée, lookup vidé

Requêtes du player (Monitor / réseau) pour `Patch(T, ligneSupprimée, {Lookup: Blank()})` : un seul `PATCH` avec `…@odata.bind: null`, ou `PATCH` puis `DELETE …/$ref` comme le runtime ?

### Tailles d'écran : sous `MinScreenWidth`

Fenêtre du player plus étroite que `App.MinScreenWidth` (émulation d'appareil de DevTools, 300 px) : `Screen.Width`, `App.Width`, défilement horizontal ou mise à l'échelle.

### Pagination SharePoint

Liste de plus de 250 éléments (à créer sur GOULWEN-DEV), dans une galerie : taille des pages, seuil de défilement qui charge la suivante, `CountRows` de la galerie, `$top`/`$skiptoken` vus dans Monitor. Dépend de la galerie rendue.
