# Nouveaux relevés

Questions ouvertes par les développements, pour une prochaine passe de relevés **sans DOM** : interface pure (clics, captures, lecture de valeurs et de formules, YAML dans Studio). Les mesures qui exigent du JavaScript dans l'iframe de Studio ou du player (structure, géométrie, styles calculés, survol, ARIA) sont dans [NOUVEAUX-RELEVES-DOM.md](NOUVEAUX-RELEVES-DOM.md). Méthode : [.releves/studio.md](.releves/studio.md) ; le rapport de la passe est recréé à la racine (`RELEVES-STUDIO.md`), consommé item par item, puis supprimé. Fixture : [.releves/screen12.yaml](.releves/screen12.yaml).

## `Size` par défaut des classiques non mesurés

Mesuré : `Label`, `Classic/TextInput`, `Classic/DropDown`, `Classic/CheckBox`, `Classic/Radio`, `HtmlViewer`, `DataTable` à 13 et `Classic/Button` à 15, contre 21 et 24 dans la doc de Microsoft (environ 1,6 fois la valeur réelle). Le catalogue garde la valeur de la doc pour les autres.

| Contrôle | Catalogue |
|---|---|
| `Classic/DatePicker` | 24 |
| `Classic/ComboBox`, `Classic/Toggle`, `ListBox`, `Lookup`, `DataGrid`, `Attachments` | 21 |
| `Timer` | 13 |
| `AddMedia` | 11 |

Lire `<contrôle>.Size` au player, sans `Size` dans le YAML. Si l'écart suit le même rapport, corriger le catalogue.

## Hauteur automatique

- Modernes à `AutoHeight` (`ModernText`, `ModernLink`) et `HtmlViewer` : `Height` lue en formule pour un texte de 1, 2 et 4 lignes, `Size` par défaut et à 20.
- `Label` à `AutoHeight` vrai dans un conteneur auto (`AlignInContainer` `Stretch` et `Start`) : `Height` et `Y` lus en formule.

## Formulaires

- **Message global à plusieurs champs en erreur** : `Form.Error` après `SubmitForm` invalide avec 2+ cartes requises vides — les noms sont-ils joints par `, ` (« Champ(s) présentant des problèmes : « A », « B ». ») ou autrement ? Le runtime joint par `, ` (un seul champ relevé : « Titre »).
- **`Error` après `NewForm` / `ViewForm`** : le message d'échec survit au repassage en Edit (relevé). Survit-il aussi à `NewForm` et `ViewForm` ? Le runtime le garde pour les trois modes ; seuls une soumission réussie et `ResetForm` l'effacent.
- **`Error` d'une carte pour une valeur non vide invalide** : au-delà du champ requis vide (« <Nom> est obligatoire. »), quel message pour une valeur saisie invalide (contrainte de colonne) ? Le runtime ne rend que le cas requis vide.

## Galeries

- `Selected` après un changement d'`Items` sans identité de ligne (`AddColumns(Sequence(gN))`, `gN` 50 → 40, ligne 2 sélectionnée) : Studio revient à la 1re ligne, le moteur garde la position (règle « sans écriture » du player). À relever au player publié.
- `TemplateHeight` d'une galerie flexible collée (320 × 400) : 340 relevé, alors que le défaut `TemplateSize` du catalogue vaut 280 pour cette variante.

## Tables de données

- **`Order`** d'une colonne (−1 par défaut) : poser 2/1/3 et lire l'ordre rendu. Le runtime suit l'ordre des sources.
- **Date-heure en texte** : `Text: =ThisItem.dt` sur une colonne date-heure (et un `Label` à `Text: =Now()`) — format au player. Le runtime écrit « 01/01/2026 08:30 ».
- **`IsHyperlink`** et **`OnSelect`** d'une colonne : rendu du lien, clic sur une cellule (`OnSelect` de la colonne ? sélection de la ligne d'abord ?).

## FluidGrid et DataGrid

Aucun relevé (Studio ni player) : le catalogue seul les décrit. `DataGrid` est marqué obsolète par Microsoft (`ModernDataGrid` le remplace) ; `GroupContainer` est relevé et rendu.

- **`FluidGrid`** : absent du YAML relevé. Comment Studio le crée (insertion, `Control:` et variante), ses `DataCard` enfants (colonnes, placement `LayoutGrid*`, `LayoutMinWidth`/`MinHeight` à 100/250), comportement au redimensionnement, `AcceptsFocus` faux.
- **`DataGrid`** : insertion et YAML (`Control:`), colonnes (enfants `customControl` non résolus au catalogue), sélection, défilement, `Items`/`Selected`, pagination, édition de cellule. Le catalogue donne `BorderThickness` 0, contre 2 pour `FluidGrid`.

## Cases, interrupteur et formes

- **`Classic/CheckBox`** : `OnSelect` au clic (en plus d'`OnCheck`/`OnUncheck`) ? Touche Espace.
- **`Classic/Toggle`** : `OnSelect`.
- **`Circle` / `Arrow`** : `OnSelect` au clic et `DisplayMode` View.

## Curseur et minuteur

- **`Classic/Slider`** : `OnChange` au chargement (relevé : une fois) — à quel moment (démarrage de l'app, affichage de l'écran, à chaque visite) et pour quels curseurs ? Le runtime ne le déclenche pas.
- **`Timer`** : second clic (pause, reprise, remise à zéro ?), clic pendant le décompte : `OnSelect`, `Start` lu après un clic.

## Liste déroulante

- **`Classic/DropDown`** : `AllowEmptySelection` vrai (clic sur la ligne choisie : la retire ?), liste vide, `DisplayMode` View.

## Sélecteur de date

- **`Classic/DatePicker`** : `IsEditable` vrai (saisie, formats acceptés, validation), `Format` (`LongDate`, `ShortDate`… : texte du champ ; relevé : `ShortDate` s'affiche « 12 novembre 2026 »), `StartYear`/`EndYear` (navigation bornée ? année affichée ?), `DefaultDate` blank, clavier (flèches dans la grille), ouverture en bas d'écran.

## Liste déroulante à recherche

- **`Classic/ComboBox`** : `SelectMultiple` faux (rendu du choix, volet fermé ou ouvert après un clic, remplacement), `Selected` en choix multiple (première ou dernière ligne choisie ?), `SearchFields` et `SearchText` (filtre : sous-chaîne, insensible à la casse ? valeur lue après une frappe ?), `IsSearchable` faux, `DisplayFields` à plusieurs colonnes, liste vide, clavier.

## Visionneuse HTML

- **`HtmlViewer`** : clic : `OnSelect` ? `DisplayMode` View et Disabled ; `HtmlText` blank ; clic sur un lien dans une app publiée.

## Icônes

- **`Classic/Icon`** : `OnSelect` au clic.

## Radio, notation et liste

- **`ListBox`** : clic sur une ligne déjà sélectionnée (retire-t-elle ?), `SelectMultiple` faux (un clic remplace ?), ordre de `SelectedItems` (ordre des clics comme le runtime, ou d'`Items`), touches (flèches, Espace, Début/Fin).
- **`Classic/Radio`** : flèches du clavier dans le groupe (relevé : `radiogroup`).
- **`Rating`** : `ShowValue` (que montre-t-il ?), `Max` autre que 5, étoile à moitié, flèches du clavier.

## Grille moderne

- **Clic sur une ligne** (hors case) : sélectionne-t-elle ? `OnSelect` ? Le runtime ne réagit qu'aux cases.
- **Tri** : second clic sur le même en-tête (descendant, puis retour à l'ordre de `Items` ?), clic sur une autre colonne, tri d'une colonne numérique ou date ; `Items` changé ensuite (le tri est-il gardé ?). Le runtime alterne ascendant et descendant et garde le tri.
- **`SelectedItems`** : ordre des lignes (celui des coches, comme le runtime, ou celui d'`Items`) ; valeur quand on décoche tout (blank au chargement, relevé ; vide ou blank ensuite ?) ; `Selected` quand on décoche la dernière cochée.
- **Cases** : `ShowSelector` faux, `ShowHeaders` faux, `Sortable` faux, `DisplayMode` Disabled/View ; case « tout » avec plus de lignes que chargées. Le runtime applique ces propriétés sans mesure.
- **Colonnes autres que Number, Textual, DateTime** : `Boolean` (`DisplayType` Checkbox/Text/Toggle), `Button` (`OnSelect`), `Image`, `Url`, `Email`, `Phone`, `Currency`, `ComplexOptionSet` — rendu de la cellule. Le runtime n'affiche que `Text` ou `Value`, et l'`Icon` s'il y en a un.
- **`Searchable`** (`SearchText`) et **`ShowAIRowSummary`** : non rendus.

## Conteneurs

- Enfant masqué (`Visible` faux) dans un conteneur auto ou grille : sort-il du calcul (les suivants remontent) ? Lire `X` des frères.
