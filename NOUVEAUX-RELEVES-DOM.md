# Nouveaux relevés DOM

Mesures qui exigent du JavaScript dans l'iframe de Studio ou du player (structure, géométrie, styles calculés, survol, ARIA, clavier), pour une prochaine passe. Méthode : [.releves/dom.md](.releves/dom.md) ; le rapport de la passe est recréé à la racine (`RELEVES-DOM.md`), consommé item par item, puis supprimé. Fixture : [.releves/screen12.yaml](.releves/screen12.yaml). Les relevés d'interface pure sont dans [NOUVEAUX-RELEVES.md](NOUVEAUX-RELEVES.md).

## Hauteur automatique

- Modernes à `AutoHeight` (`ModernText`, `ModernLink`) et `HtmlViewer` : `line-height` du nœud de texte dans le DOM, texte de 1, 2 et 4 lignes (hypothèse de l'utilisateur : 1,4 × `Size` pour les modernes).

## Formulaires

- **Look de « Aucun élément à afficher »** : le texte est relevé (mode Edit sans `Item`), pas son style (police, couleur, position dans le formulaire).

## Galeries

- Lignes hors champ dans le DOM : galB (200 de haut, défilée à la ligne 5) rend les lignes 3 à 7 pour 5 et 6 visibles ; galA en rend 3 pour 2. Règle exacte du player.
- Galerie flexible longue (50 lignes de hauteurs différentes, au-delà de la fenêtre) : hauteur des lignes non rendues (estimation ? `TemplateSize` ?), ancrage du défilement quand les hauteurs mesurées arrivent, `VisibleIndex` vers une ligne non mesurée. Le runtime estime les lignes non mesurées à `TemplateHeight` (nominal) et garde le `scrollTop`.
- Galerie flexible horizontale (variante `VariableHeight`, `Layout` Horizontal) : le player la rend-elle en largeur variable ? Le runtime ne traite la hauteur flexible qu'en verticale.
- Hauteur de ligne flexible au pixel : le player rend contenu + 1 et un espacement de 4 (somme = `TemplatePadding` 5) ; le runtime rend le contenu et l'espacement entier (mêmes pas et total). Écart visible sans conséquence sur le défilement.
- **`ShowNavigation` / `NavigationStep`** (player : `Gallery1`, Screen21, `ShowNavigation` déjà posé) : géométrie et look des boutons `appmagic-gallery-navigation-button` (position dans la galerie, taille, icône, fond, bordure) ; visibilité en bas de galerie (seul « précédents » ?) et aux deux extrémités ; cas d'une galerie **horizontale** (boutons « suivants/précédents » gauche/droite ?) ; pas de défilement avec `TemplatePadding` > 0 (relevé 104 = `TemplateSize` × `NavigationStep` sur une galerie à pad 0 : `TemplateSize` × step ou (`TemplateSize` + pad) × step ?). `NavigationStep` > 1 : nombre de lignes sautées, visibilité des boutons.
- **`WrapCount`** (> 1, aucun relevé) : disposition en grille — galerie verticale : `WrapCount` colonnes ? sens de remplissage (haut→bas puis colonne suivante, ou gauche→droite puis ligne ?) ; largeur du modèle (`TemplateWidth` divisé par `WrapCount` ? `TemplateSize` dans quel sens ?) ; galerie horizontale : `WrapCount` lignes ? interaction avec `TemplatePadding`, défilement et `VisibleIndex` ; `AllItemsCount`/fenêtre. Poser `WrapCount` 2 et 3 sur une galerie verticale et une horizontale, relever la structure DOM et les positions.

## Tables de données

- **Géométrie de `DataTable`** (`dtA`, Screen14, player) : hauteur de la ligne d'en-tête et des lignes de données, marges des cellules, alignement vertical du texte. Le runtime suppose 40 et 40, marge horizontale de 8.
- **Largeur des colonnes** : `Width` lu 198 pour les trois colonnes (catalogue : 100), mais la dernière (Date) rendue à 204. Rapport à la largeur de la table (600) ? à `AutoWidth` (vrai) et au contenu ? Refaire avec une table de 900 de large et `AutoWidth` faux. Le runtime rend chaque colonne à `Width`.
- **`NoDataText`** : look et position du texte quand `Items` est vide.
- **Virtualisation** : le player garde-t-il toutes les lignes de `dtA` dans le DOM (30 lignes) ? Le runtime les rend toutes.

## FluidGrid et DataGrid

- **`FluidGrid`** : DOM du player (rôle, structure, bordure à 2 px, `FocusedBorderThickness` 4).
- **`DataGrid`** : DOM du player (rôle, en-tête `Heading*`, lignes, `HoverFill`/`HoverColor`).

## Survol et appui

Rendus sur `Label`, `Classic/Button`, `Classic/TextInput`, `Timer`, `Rectangle` et `Classic/DropDown`, d'après les relevés du player (Timer : fond → survol → appui, bordure suit l'appui ; DropDown : bordure au survol). Les autres, et ce que ces notes ne couvrent pas :

- **Contrôles composés** (`CheckBox`, `Radio`, `Toggle`, `Slider`, `ComboBox`, `ListBox`, `Lookup`, `Attachments`, `AddMedia`, `Icon`, `Image`, `Circle`, `Arrow`, formes) : quelle partie `HoverFill`/`HoverColor`/`HoverBorderColor` colore (boîte, case, pastille, piste, poignée, chevron, ligne d'une liste ouverte), et à l'appui.
- **`Label` et `Classic/TextInput`** : le player les change-t-il au survol (le catalogue publie les propriétés) ? `Classic/Button` : `HoverColor` change-t-il le texte ?
- **Pilotage JS** : la couleur d'appui reste-t-elle quand le pointeur sort de la boîte bouton enfoncé ? Au toucher ? Au clavier (Espace sur un bouton) ? Transition (durée) entre états ?
- **`DropDown` ouvert** : le survol de la boîte persiste-t-il, et l'appui ?

## Cases, interrupteur et formes

- **`Classic/CheckBox`** : géométrie de la case (bordure 2 px ?, forme de la coche, décalage du libellé), couleurs au survol et à l'appui (`HoverFill`, `PressedFill`… : le player les pose en JS ; le runtime ne les rend pas pour ce contrôle).
- **`Classic/Toggle`** : géométrie de la piste et de la poignée (hauteur, marge de la poignée, largeur de la piste quand `Width` change : le libellé fait-il toujours 40 ?), `TextPosition` Gauche, bordure (`BorderThickness`), couleur disabled de la piste.
- **`Circle` / `Arrow`** : bordure (`BorderThickness`, `BorderStyle`) : trait SVG ? épaisseur mise à l'échelle avec la boîte ? `preserveAspectRatio` dans une boîte non carrée ; `Arrow` : flèche « dans un cercle cerclé » (aperçu Studio) alors que le DOM n'a qu'un polygone — lequel ?

## Curseur et minuteur

- **`Classic/Slider`** : placement de la valeur affichée (`ShowValue`, à droite ?), `HandleSize` rendu (42 pour une boîte de 40 ?), `Layout` vertical, survol et appui de la poignée, bordure.
- **`Timer`** : rendu du texte pendant le décompte et sa mise à jour (chaque seconde ?).

## Liste déroulante

- **`Classic/DropDown`** : largeur et glyphe du chevron (carré de la hauteur ?), hauteur d'une ligne du volet et hauteur maximale avant défilement, bordure du volet (`HoverBorderColor` ?), volet qui dépasse le bas de l'écran (s'ouvre vers le haut ?), clavier (`aria-activedescendant`), texte long (rogné ?).

## Sélecteur de date

- **`Classic/DatePicker`** : nom accessible complet (le relevé l'a tronqué à « …pour sé… »), jour courant et jours des mois voisins dans la grille, largeur et glyphe de l'icône.

## Liste déroulante à recherche

- **`Classic/ComboBox`** : pastilles qui débordent du champ (rognées, ligne suivante ?), géométrie des pastilles et du ×, hauteur du volet.

## Visionneuse HTML

- **`HtmlViewer`** : balises et attributs retirés par le player en plus de `script` (`iframe`, `object`, `style`, `on*`, `javascript:` dans `href` ou `src`) ; `AutoHeight` vrai (hauteur rendue au contenu ?) ; `Font`, `Color` hérités par le contenu ; texte sans balise ; liens : `target`.

## Icônes

- **`Classic/Icon`** : `Color` changé (le dessin suit-il `Color` ? les formes blanches de `Items` aussi ?), `Fill`, `Rotation`, taille non carrée (le dessin est-il centré, à l'échelle du plus petit côté ?), `PaddingLeft`/`PaddingTop`, `DisplayMode` View et Disabled (grisage ?), nom accessible (`AccessibleLabel`).

## Lookup, pièces jointes, ajout d'image

- **`Lookup`** : look et geste d'une liste non vide (`Items` fourni par une source, pas de moyen relevé de l'initialiser) ; **`Attachments`** : ordre du message et du lien sans pièce, hauteur par défaut, look des lignes, survol ; **`AddMedia`** : bouton « Ajouter » au centre du cadre, hauteur par défaut. Au player publié : toutes les valeurs (relevées dans l'éditeur seulement).

## Radio, notation et liste

- **`ListBox`** : hauteur et alignement des lignes, bordure (2 au catalogue, 4 relevé en focus). Fond de la ligne choisie : `rgb(239,201,8)` relevé (= `HoverFill` Lighter70 du thème), alors que `SelectionFill` vaut Primary : relevé avec la souris dessus ? À refaire souris ailleurs. Le runtime rend `SelectionFill`.
- **`Classic/Radio`** : espacement entre pastille et libellé, bordure de la pastille, point du choisi (taille), `Layout` horizontal (écart entre options), `Align`.
- **`Rating`** : taille de l'étoile (la hauteur ?), couleur de l'étoile vide (contour seul ?).

## Grille moderne

- **Géométrie de `ModernDataGrid`** (`mdg`, Screen14, player) : hauteurs de l'en-tête et des lignes, marges des cellules. Le runtime suppose les 44 de Fluent (taille moyenne).
- **Cases** : cases rondes quand `SelectMultiple` est faux ? Le runtime le suppose.
- **Look** : `Color`, `Size`, `Font` de la grille, fond des lignes cochées (jaune au relevé Studio : couleur du thème ?), survol.

## Conteneurs

- **`GroupContainer`** : rayons et `EnableChildFocus` (survol et focus des enfants), non relevés (seule l'ombre `Light` l'est).
- `DropShadow` d'un conteneur autre que `Light` : `box-shadow` de `.appmagic-borderfill-container` pour `Semilight`, `Regular`, `Semibold`, `Bold`, `ExtraBold`.
