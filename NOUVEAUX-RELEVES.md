# Nouveaux relevés

Questions ouvertes par les développements, pour une prochaine passe de relevés. Même méthode que [.releves/studio.md](.releves/studio.md) ; le rapport de la passe est recréé à la racine (`RELEVES-STUDIO.md`, `RELEVES-DOM.md`), consommé item par item, puis supprimé. Fixture : [.releves/screen12.yaml](.releves/screen12.yaml).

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

- Modernes à `AutoHeight` (`ModernText`, `ModernLink`) et `HtmlViewer` : `Height` lue en formule pour un texte de 1, 2 et 4 lignes, `Size` par défaut et à 20 ; `line-height` du nœud de texte dans le DOM (hypothèse de l'utilisateur : 1,4 × `Size` pour les modernes).
- `Label` à `AutoHeight` vrai dans un conteneur auto (`AlignInContainer` `Stretch` et `Start`) : `Height` et `Y` lus en formule.

## Formulaires

- **Message global à plusieurs champs en erreur** : `Form.Error` après `SubmitForm` invalide avec 2+ cartes requises vides — les noms sont-ils joints par `, ` (« Champ(s) présentant des problèmes : « A », « B ». ») ou autrement ? Le runtime joint par `, ` (un seul champ relevé : « Titre »).
- **`Error` après `NewForm` / `ViewForm`** : le message d'échec survit au repassage en Edit (relevé). Survit-il aussi à `NewForm` et `ViewForm` ? Le runtime le garde pour les trois modes ; seuls une soumission réussie et `ResetForm` l'effacent.
- **`Error` d'une carte pour une valeur non vide invalide** : au-delà du champ requis vide (« <Nom> est obligatoire. »), quel message pour une valeur saisie invalide (contrainte de colonne) ? Le runtime ne rend que le cas requis vide.
- **Look de « Aucun élément à afficher »** : le texte est relevé (mode Edit sans `Item`), pas son style (police, couleur, position dans le formulaire).

## Galeries

- `Selected` après un changement d'`Items` sans identité de ligne (`AddColumns(Sequence(gN))`, `gN` 50 → 40, ligne 2 sélectionnée) : Studio revient à la 1re ligne, le moteur garde la position (règle « sans écriture » du player). À relever au player publié.
- `TemplateHeight` d'une galerie flexible collée (320 × 400) : 340 relevé, alors que le défaut `TemplateSize` du catalogue vaut 280 pour cette variante.
- Lignes hors champ dans le DOM : galB (200 de haut, défilée à la ligne 5) rend les lignes 3 à 7 pour 5 et 6 visibles ; galA en rend 3 pour 2. Règle exacte du player.
- Galerie flexible longue (50 lignes de hauteurs différentes, au-delà de la fenêtre) : hauteur des lignes non rendues (estimation ? `TemplateSize` ?), ancrage du défilement quand les hauteurs mesurées arrivent, `VisibleIndex` vers une ligne non mesurée. Le runtime estime les lignes non mesurées à `TemplateHeight` (nominal) et garde le `scrollTop`.
- Galerie flexible horizontale (variante `VariableHeight`, `Layout` Horizontal) : le player la rend-elle en largeur variable ? Le runtime ne traite la hauteur flexible qu'en verticale.
- Hauteur de ligne flexible au pixel : le player rend contenu + 1 et un espacement de 4 (somme = `TemplatePadding` 5) ; le runtime rend le contenu et l'espacement entier (mêmes pas et total). Écart visible sans conséquence sur le défilement.
- **`ShowNavigation` / `NavigationStep`** (player : `Gallery1`, Screen21, `ShowNavigation` déjà posé) : géométrie et look des boutons `appmagic-gallery-navigation-button` (position dans la galerie, taille, icône, fond, bordure) ; visibilité en bas de galerie (seul « précédents » ?) et aux deux extrémités ; cas d'une galerie **horizontale** (boutons « suivants/précédents » gauche/droite ?) ; pas de défilement avec `TemplatePadding` > 0 (relevé 104 = `TemplateSize` × `NavigationStep` sur une galerie à pad 0 : `TemplateSize` × step ou (`TemplateSize` + pad) × step ?). `NavigationStep` > 1 : nombre de lignes sautées, visibilité des boutons.
- **`WrapCount`** (> 1, aucun relevé) : disposition en grille — galerie verticale : `WrapCount` colonnes ? sens de remplissage (haut→bas puis colonne suivante, ou gauche→droite puis ligne ?) ; largeur du modèle (`TemplateWidth` divisé par `WrapCount` ? `TemplateSize` dans quel sens ?) ; galerie horizontale : `WrapCount` lignes ? interaction avec `TemplatePadding`, défilement et `VisibleIndex` ; `AllItemsCount`/fenêtre. Poser `WrapCount` 2 et 3 sur une galerie verticale et une horizontale, relever la structure DOM et les positions.

## Tables de données

- **Géométrie de `DataTable`** (`dtA`, Screen14, player) : hauteur de la ligne d'en-tête et des lignes de données, marges des cellules, alignement vertical du texte. Le runtime suppose 40 et 40, marge horizontale de 8.
- **Largeur des colonnes** : `Width` lu 198 pour les trois colonnes (catalogue : 100), mais la dernière (Date) rendue à 204. Rapport à la largeur de la table (600) ? à `AutoWidth` (vrai) et au contenu ? Refaire avec une table de 900 de large et `AutoWidth` faux. Le runtime rend chaque colonne à `Width`.
- **`Order`** d'une colonne (−1 par défaut) : poser 2/1/3 et lire l'ordre rendu. Le runtime suit l'ordre des sources.
- **Date-heure en texte** : `Text: =ThisItem.dt` sur une colonne date-heure (et un `Label` à `Text: =Now()`) — format au player. Le runtime écrit « 01/01/2026 08:30 ».
- **`NoDataText`** : look et position du texte quand `Items` est vide. **`IsHyperlink`** et **`OnSelect`** d'une colonne : rendu du lien, clic sur une cellule (`OnSelect` de la colonne ? sélection de la ligne d'abord ?).
- **Virtualisation** : le player garde-t-il toutes les lignes de `dtA` dans le DOM (30 lignes) ? Le runtime les rend toutes.

## FluidGrid et DataGrid

Aucun relevé (Studio ni player) : le catalogue seul les décrit. `DataGrid` est marqué obsolète par Microsoft (`ModernDataGrid` le remplace) ; `GroupContainer` est relevé et rendu.

- **`FluidGrid`** : absent du YAML relevé. Comment Studio le crée (insertion, `Control:` et variante), ses `DataCard` enfants (colonnes, placement `LayoutGrid*`, `LayoutMinWidth`/`MinHeight` à 100/250), le DOM du player (rôle, structure, bordure à 2 px, `FocusedBorderThickness` 4), comportement au redimensionnement, `AcceptsFocus` faux.
- **`DataGrid`** : insertion et YAML (`Control:`), colonnes (enfants `customControl` non résolus au catalogue), DOM du player (rôle, en-tête `Heading*`, lignes, `HoverFill`/`HoverColor`), sélection, défilement, `Items`/`Selected`, pagination, édition de cellule. Le catalogue donne `BorderThickness` 0, contre 2 pour `FluidGrid`.
- **`GroupContainer`** : le look (ombre `DropShadow`, rayons) est relevé pour `Light` ; les sept valeurs de `DropShadow` (`Regular`, `Semilight`, `Semibold`, `Bold`, `ExtraBold`) et le survol/focus des enfants (`EnableChildFocus`) ne le sont pas.

## Survol et appui

Rendus sur `Label`, `Classic/Button`, `Classic/TextInput`, `Timer`, `Rectangle` et `Classic/DropDown`, d'après les relevés du player (Timer : fond → survol → appui, bordure suit l'appui ; DropDown : bordure au survol). Les autres, et ce que ces notes ne couvrent pas :

- **Contrôles composés** (`CheckBox`, `Radio`, `Toggle`, `Slider`, `ComboBox`, `ListBox`, `Lookup`, `Attachments`, `AddMedia`, `Icon`, `Image`, `Circle`, `Arrow`, formes) : quelle partie `HoverFill`/`HoverColor`/`HoverBorderColor` colore (boîte, case, pastille, piste, poignée, chevron, ligne d'une liste ouverte), et à l'appui.
- **`Label` et `Classic/TextInput`** : le player les change-t-il au survol (le catalogue publie les propriétés) ? `Classic/Button` : `HoverColor` change-t-il le texte ?
- **Pilotage JS** : la couleur d'appui reste-t-elle quand le pointeur sort de la boîte bouton enfoncé ? Au toucher ? Au clavier (Espace sur un bouton) ? Transition (durée) entre états ?
- **`DropDown` ouvert** : le survol de la boîte persiste-t-il, et l'appui ?

## Cases, interrupteur et formes

- **`Classic/CheckBox`** : `OnSelect` au clic (en plus d'`OnCheck`/`OnUncheck`) ? Géométrie de la case (bordure 2 px ?, forme de la coche, décalage du libellé), couleurs au survol et à l'appui (`HoverFill`, `PressedFill`… : le player les pose en JS ; le runtime ne les rend pour aucun classique), touche Espace.
- **`Classic/Toggle`** : géométrie de la piste et de la poignée (hauteur, marge de la poignée, largeur de la piste quand `Width` change : le libellé fait-il toujours 40 ?), `TextPosition` Gauche, `OnSelect`, bordure (`BorderThickness`), couleur disabled de la piste.
- **`Circle` / `Arrow`** : bordure (`BorderThickness`, `BorderStyle`) : trait SVG ? épaisseur mise à l'échelle avec la boîte ? `preserveAspectRatio` dans une boîte non carrée ; `OnSelect` au clic et `DisplayMode` View ; `Arrow` : flèche « dans un cercle cerclé » (aperçu Studio) alors que le DOM n'a qu'un polygone — lequel ?

## Curseur et minuteur

- **`Classic/Slider`** : `OnChange` au chargement (relevé : une fois) — à quel moment (démarrage de l'app, affichage de l'écran, à chaque visite) et pour quels curseurs ? Le runtime ne le déclenche pas. Placement de la valeur affichée (`ShowValue`, à droite ?), `HandleSize` rendu (42 pour une boîte de 40 ?), `Layout` vertical, survol et appui de la poignée, bordure.
- **`Timer`** : second clic (pause, reprise, remise à zéro ?), rendu du texte pendant le décompte et sa mise à jour (chaque seconde ?), clic pendant le décompte : `OnSelect`, `Start` lu après un clic.

## Liste déroulante

- **`Classic/DropDown`** : largeur et glyphe du chevron (carré de la hauteur ?), hauteur d'une ligne du volet et hauteur maximale avant défilement, bordure du volet (`HoverBorderColor` ?), `AllowEmptySelection` vrai (clic sur la ligne choisie : la retire ?), liste vide, volet qui dépasse le bas de l'écran (s'ouvre vers le haut ?), clavier (flèches, Entrée, Échap, `aria-activedescendant`), `DisplayMode` View, texte long (rogné ?).

## Sélecteur de date

- **`Classic/DatePicker`** : `IsEditable` vrai (saisie, formats acceptés, validation), `Format` (`LongDate`, `ShortDate`… : texte du champ ; relevé : `ShortDate` s'affiche « 12 novembre 2026 »), nom accessible complet (le relevé l'a tronqué à « …pour sé… »), jour courant et jours des mois voisins dans la grille, `StartYear`/`EndYear` (navigation bornée ? année affichée ?), largeur et glyphe de l'icône, `DefaultDate` blank, clavier (flèches dans la grille), ouverture en bas d'écran.

## Liste déroulante à recherche

- **`Classic/ComboBox`** : `SelectMultiple` faux (rendu du choix, volet fermé ou ouvert après un clic, remplacement), `Selected` en choix multiple (première ou dernière ligne choisie ?), `SearchFields` et `SearchText` (filtre : sous-chaîne, insensible à la casse ? valeur lue après une frappe ?), `IsSearchable` faux, `DisplayFields` à plusieurs colonnes, pastilles qui débordent du champ (rognées, ligne suivante ?), géométrie des pastilles et du ×, hauteur du volet, liste vide, clavier.

## Visionneuse HTML

- **`HtmlViewer`** : balises et attributs retirés par le player en plus de `script` (`iframe`, `object`, `style`, `on*`, `javascript:` dans `href` ou `src`) ; clic : `OnSelect` ? `DisplayMode` View et Disabled ; `AutoHeight` vrai (hauteur rendue au contenu ?) ; `Font`, `Color` hérités par le contenu ; texte sans balise ; `HtmlText` blank ; liens : `target`, clic dans une app publiée.

## Icônes

- **`Classic/Icon`** : `Color` changé (le dessin suit-il `Color` ? les formes blanches de `Items` aussi ?), `Fill`, `Rotation`, taille non carrée (le dessin est-il centré, à l'échelle du plus petit côté ?), `PaddingLeft`/`PaddingTop`, `DisplayMode` View et Disabled (grisage ?), `OnSelect` au clic, nom accessible (`AccessibleLabel`).

## Lookup, pièces jointes, ajout d'image

- **`Lookup`** : look et geste d'une liste non vide (`Items` fourni par une source, pas de moyen relevé de l'initialiser) ; **`Attachments`** : ordre du message et du lien sans pièce, hauteur par défaut, look des lignes, survol ; **`AddMedia`** : bouton « Ajouter » au centre du cadre, hauteur par défaut. Au player publié : toutes les valeurs (relevées dans l'éditeur seulement).

## Radio, notation et liste

- **`ListBox`** : clic sur une ligne déjà sélectionnée (retire-t-elle ?), `SelectMultiple` faux (un clic remplace ?), ordre de `SelectedItems` (ordre des clics comme le runtime, ou d'`Items`), hauteur et alignement des lignes, bordure (2 au catalogue, 4 relevé en focus). Fond de la ligne choisie : `rgb(239,201,8)` relevé (= `HoverFill` Lighter70 du thème), alors que `SelectionFill` vaut Primary : relevé avec la souris dessus ? À refaire souris ailleurs. Le runtime rend `SelectionFill`. Touches (flèches, Espace, Début/Fin).
- **`Classic/Radio`** : espacement entre pastille et libellé, bordure de la pastille, point du choisi (taille), `Layout` horizontal (écart entre options), flèches du clavier dans le groupe (relevé : `radiogroup`), `Align`.
- **`Rating`** : taille de l'étoile (la hauteur ?), couleur de l'étoile vide (contour seul ?), `ShowValue` (que montre-t-il ?), `Max` autre que 5, étoile à moitié, flèches du clavier.

## Grille moderne

- **Géométrie de `ModernDataGrid`** (`mdg`, Screen14, player) : hauteurs de l'en-tête et des lignes, marges des cellules. Le runtime suppose les 44 de Fluent (taille moyenne).
- **Clic sur une ligne** (hors case) : sélectionne-t-elle ? `OnSelect` ? Le runtime ne réagit qu'aux cases.
- **Tri** : second clic sur le même en-tête (descendant, puis retour à l'ordre de `Items` ?), clic sur une autre colonne, tri d'une colonne numérique ou date ; `Items` changé ensuite (le tri est-il gardé ?). Le runtime alterne ascendant et descendant et garde le tri.
- **`SelectedItems`** : ordre des lignes (celui des coches, comme le runtime, ou celui d'`Items`) ; valeur quand on décoche tout (blank au chargement, relevé ; vide ou blank ensuite ?) ; `Selected` quand on décoche la dernière cochée.
- **Cases** : `SelectMultiple` faux (cases rondes ? une seule ligne cochée ?), `ShowSelector` faux, `ShowHeaders` faux, `Sortable` faux, `DisplayMode` Disabled/View ; case « tout » avec plus de lignes que chargées. Le runtime suppose cases rondes en choix simple et applique les autres sans mesure.
- **Colonnes autres que Number, Textual, DateTime** : `Boolean` (`DisplayType` Checkbox/Text/Toggle), `Button` (`OnSelect`), `Image`, `Url`, `Email`, `Phone`, `Currency`, `ComplexOptionSet` — rendu de la cellule. Le runtime n'affiche que `Text` ou `Value`, et l'`Icon` s'il y en a un.
- **`Searchable`** (`SearchText`) et **`ShowAIRowSummary`** : non rendus.
- **Look** : `Color`, `Size`, `Font` de la grille, fond des lignes cochées (jaune au relevé Studio : couleur du thème ?), survol.

## Conteneurs

- Enfant masqué (`Visible` faux) dans un conteneur auto ou grille : sort-il du calcul (les suivants remontent) ? Lire `X` des frères.
- `DropShadow` d'un conteneur autre que `Light` : `box-shadow` de `.appmagic-borderfill-container` pour `Semilight`, `Regular`, `Semibold`, `Bold`, `ExtraBold`.
