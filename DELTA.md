# DELTA — changements à implémenter (runtime canvas)

> **Règle de lecture : tout ce qui n'est PAS cité dans ce fichier est déjà conforme.** Le comportement du runtime a été vérifié au player publié et correspond ; ne rien changer dessus. Ce fichier ne liste que les **écarts** (le runtime fait autrement) et les **manques** (le runtime ne le fait pas encore). Il est auto-suffisant : il remplace les rapports de relevés.
>
> **Source** : mesures au player publié de l'app « Relevés » (gd-dev), tablette 1366×768, fr-FR, thème classiques, contrôles en `DisplayMode.Edit`. Tailles en **px locaux d'app** ; couleurs en `rgb()` computed. Les valeurs de thème exactes dépendent du thème de l'app (les `rgb()` ci-dessous sont celles du thème de test) — raisonner en **propriété** (`HoverFill`, `SelectionFill`…) autant qu'en valeur.
>
> **⚠️ Fiabilité — deux pièges :**
> - **Couleurs = thème.** Les `rgb()` sont ceux du thème de test ; les couleurs hover/pressed des fixtures ont été **posées exprès** pour identifier la partie colorée (ce ne sont pas des valeurs par défaut). La connaissance fiable est le **mapping propriété→partie** (`HoverColor`→texte, `HoverFill`→fond, `HoverBorderColor`→bordure). Lire les couleurs dans les **slots du thème**, ne pas les coder en dur.
> - **Tailles.** Mesures en px design (indépendantes du zoom), mais certaines « constantes » valent au `Size` par défaut et peuvent dépendre de `Size`/`Width`/`Height`. Privilégier les **formules** (case = 0,8×`CheckboxSize`, pastille = 0,8×`RadioSize`, étoile = Hauteur, piste = `Width`−40…).

---

## 1. Valeurs par défaut (catalogue)

- **`Size` par défaut des classiques** : la doc Microsoft est ~1,6× trop grande. Corriger le catalogue :
  - `Classic/DatePicker` **14** (doc 24) ;
  - `Classic/ComboBox`, `Classic/Toggle`, `ListBox`, `Lookup`, `DataGrid`, `Attachments` **13** (doc 21) ;
  - `Timer` **13**, `AddMedia` **11** (déjà bons).
- **`TemplateSize` des galeries flexibles** (variante `SocialFeed`, 320×400) : `Min(870; Height − 60)` → **340** pour Height 400 (le catalogue a 280). `NewsFeed` : 220.

## 2. Galeries

- **Virtualisation** : rendre les lignes qui coupent la fenêtre visible **+ 1 au-dessus + 1 en dessous**, borné `[1, N]` (pas un nombre fixe). `scrollHeight = N×TemplateSize + (N+1)×TemplatePadding` ; 1re ligne à `top = TemplatePadding` ; pas = `TemplateSize + TemplatePadding`.
- **`ShowNavigation` / `NavigationStep`** : pas de ligne = `TemplateSize + TemplatePadding` (le pad compte). Défilement calé sur la grille :
  - suivants : `min(max, (floor(scroll/pas) + NavigationStep) × pas)` ;
  - précédents : `max(0, (floor(scroll/pas) − NavigationStep) × pas)`.
  - (Pas `scrollTop ± TemplateSize` ; depuis une position non alignée, on retombe sur la frontière de ligne.) Horizontal : même modèle sur `scrollLeft`. Boutons : haut/gauche → next seul, milieu → les deux, bas/droite → prev seul ; bouton absent **retiré du DOM**.
- **`WrapCount` vertical** : N **colonnes**, remplissage **row-major** (gauche→droite puis ligne suivante). Largeur item = largeur utile / N (items comprimés) ; `TemplateSize` reste la hauteur de ligne. `scrollHeight = ceil(Nitems/WrapCount) × (TemplateSize+pad) + pad`.
- **`WrapCount` horizontal** : N **lignes**, remplissage **colonne-major** (haut→bas puis colonne suivante). Largeur item = `TemplateSize`, pas colonne = `TemplateSize+pad` ; hauteur item = `(Height − (WrapCount+1)×pad) / WrapCount`. Défilement horizontal.
- **`VisibleIndex` / `AllItemsCount` (wrap)** : `AllItemsCount` = total d'items (indépendant du scroll) ; `VisibleIndex` = premier item de la première colonne/ligne visible = `floor(scroll/pas) × WrapCount + 1`.
- **Galeries flexibles (`VariableHeight`)** : lignes non mesurées estimées à **`TemplateSize` exactement** ; le player mesure un buffer au-delà de la fenêtre rendue, le total converge vers la vraie hauteur quand les lignes sont mesurées, hauteurs mesurées cachées, `scrollTop` conservé puis borné. Hauteur de ligne = `round(nLignes × lineHeight) + PaddingTop + PaddingBottom` (label `AutoHeight`, lineHeight 1,2×fontSize). **Une galerie flexible `Layout` Horizontal est rendue en VERTICAL** (pas de largeur variable).
- **`Selected` après changement d'`Items` sans identité de ligne** (`AddColumns(Sequence(gN))`, 50→40, ligne 2 choisie) : revient à la **1re ligne** (Studio et player), ne garde pas la position.

## 3. `DataTable`

- **Hauteurs** : en-tête **42** (pas 40), ligne de données **36** (pas 40). Cellule padding 1px ; texte marge horizontale 4px g/d, **centré verticalement**, line-height 32px, font-size 17,33 (`Size` 13). Pas de virtualisation (toutes les lignes dans le DOM).
- **Largeur des colonnes** : les N−1 premières à `Width` ; la **dernière = complément à la largeur de la table** (son `Width` est ignoré), **indépendamment d'`AutoWidth`**. L'en-tête utilise la largeur pleine ; le corps largeur − 15 (scrollbar) → décalage de 15px sur la dernière colonne entre en-tête et corps.
- **`NoDataText` (`Items` vide)** : « Nous n'avons trouvé aucune donnée à afficher pour l'instant » ; ligne unique `colspan` sous l'en-tête, **14px fixe** (indépendant du `Size`), couleur `Color`, centré, padding 1px. Les en-têtes restent affichés.
- **`Order` des colonnes** : tri **croissant d'`Order`**, −1 (défaut) en tête, égalités dans l'ordre du YAML (le runtime suit l'ordre des sources → à changer).
- **Date-heure en texte** (`Text: =ThisItem.dt`, `Label =Now()`) : « **1 janvier 2026 8:30** » (jour sans zéro, mois en lettres, heure sans zéro, sans secondes). Le runtime écrit « 01/01/2026 08:30 » → à changer.
- **`IsHyperlink`** : texte couleur lien, tronqué par `…` si colonne étroite ; clic → `OnSelect` de la colonne **et** ligne sélectionnée, pas de nouvel onglet.

## 4. `ModernDataGrid`

- **Hauteurs** : en-tête **33** (cellules 32), données **45** (cellules 44+1) — pas les 44 Fluent. Colonne sélecteur 44, colonnes de données 150 ; cellule padding 0 8px ; police 14px `rgb(36,36,36)`, en-tête weight 600.
- **Cases** : `SelectMultiple` vrai → checkbox, indicateur 16×16 **radius 2px** (carré adouci) ; `SelectMultiple` faux → **radio**, indicateur **rond** (radius 10000px) 16×16.
- **Ordre des colonnes** : inverse de l'ordre du YAML.
- **Sélection / survol** : ligne sélectionnée = `SelectionFill` (jaune `rgb(255,217,41)`), survol = gris `rgb(245,245,245)`, normale transparente ; le survol écrase la sélection quand la souris est dessus.
- **Clic sur une ligne (hors case)** : sélectionne la ligne (le runtime ne réagit qu'aux cases → à ajouter).
- **Tri** : **3 états** (croissant → descendant → retour à l'ordre d'`Items`, sans indicateur) ; clic sur une autre colonne → tri croissant de celle-ci, indicateur précédent retiré. `Number` tri numérique, `DateTime` chronologique, **`Currency` tri TEXTUEL** (et le texte passe de « 12,5 » à « 12.5 » une fois trié). Tri gardé quand `Items` change. (Le runtime alterne asc/desc 2 états → à changer.)
- **`SelectedItems`** : ordre des coches ; **blank au chargement** (`IsBlank` vrai, `IsEmpty` faux) ; **table vide** après avoir décoché la dernière (`IsBlank` faux, `IsEmpty` vrai) ; `Selected` = dernière cochée, blank si on décoche la dernière. Case « tout » = toutes les lignes (même non chargées).
- **Propriétés** : `ShowSelector` faux → pas de colonne de cases ; `ShowHeaders` faux → pas d'en-tête ; `Sortable` faux → clic en-tête sans effet ; `Disabled` → grisé, aucune sélection.
- **`Searchable`** : barre de recherche, filtre sous-chaîne insensible à la casse sur toutes les colonnes ; annonce « Found N item(s) » + « N élément(s) sélectionné(s) non affiché(s) ».
- **`FieldVariantName`** (le runtime n'affiche que `Text`/`Value` + `Icon` → à ajouter) : `booleanColumn` (case / `Toggle` / texte true/false selon `DisplayType`), `buttonColumn` (bouton primaire, `OnSelect`), `imageColumn` (image 20×20), `emailColumn`/`phoneColumn` (couleur lien), `urlColumn` (texte noir), `currencyColumn` (nombre localisé sans symbole), `numberColumn` (aligné). **Sans `FieldVariantName`, Boolean et Button n'affichent rien.**
- **`ShowAIRowSummary`** : aucun rendu.

## 5. `DataGrid` (classique, déprécié)

- En-tête hauteur **42** texte blanc (fond foncé) ; lignes **36** ; ligne active/sélectionnée `rgb(239,201,8)` ; **survol** `rgb(255,217,41)` (jaune clair), texte noir `rgb(0,0,0)` (`HoverColor`, normal `rgb(36,36,36)`).
- **Message vide** : « Aucun élément à afficher » (et « Cette table n'est connectée à aucunes données »), **24px**, couleur `Color`, `Font`, centré. (C'est le message du DataGrid vide, pas du formulaire.)

## 6. Formulaires

- **Message global multi-champs** : noms joints par `, `, **une seule paire de guillemets** autour de la liste : « Une entrée est obligatoire ou la valeur d'une entrée n'est pas valide. Champ(s) présentant des problèmes : « Ta, Tb ». Veuillez la corriger et réessayer. » (apostrophes typographiques ; pas de guillemets par nom).
- **Erreur de carte pour valeur non vide invalide** (le runtime ne rend que le requis vide → à ajouter) : contrainte de colonne → ex. « La valeur doit être de 0 à 1000000000 » ; **e-mail invalide ou conversion non numérique → aucune erreur de carte** (seul le champ requis vide est signalé).
- **Placeholder sans item** : centré (flex horizontal+vertical), **24px**, `rgb(115,115,115)`, weight 100, Segoe UI. Avec `Item` blank → « Obtention de vos données… » (chargement), pas « Aucun élément ».

## 7. Classiques — événements / comportement

- **`CheckBox`** : `OnSelect` à chaque clic **en plus** d'`OnCheck`/`OnUncheck` ; Espace inverse l'état + `OnSelect`.
- **`Toggle`** : `OnSelect` + `OnCheck` + `OnChange` au clic ; `Default` s'applique même en `Disabled`.
- **`Circle` / `Arrow` / `Icon`** : `OnSelect` au clic ; `DisplayMode.View` → pas d'`OnSelect`.
- **`Slider`** : `OnChange` au **premier affichage de l'écran** (1× pour `Default` 0, 2× pour `Default` 30), pas redéclenché au retour sur l'écran (le runtime ne le déclenche pas → à ajouter). `Value` mis à jour **en continu pendant le drag**, `OnChange` **au relâcher**.
- **`Timer`** : clic 1 démarre (`OnTimerStart`+`OnSelect`) ; clic 2 pendant le décompte **arrête et remet à 0** (`OnSelect`, pas d'`OnTimerStart`) ; clic 3 redémarre (`OnTimerStart`), `OnTimerEnd` à la fin. `Start` (entrée) non modifié par le clic. Texte mis à jour **chaque seconde** `HH:MM:SS`.
- **`DropDown`** : `AllowEmptySelection` vrai → clic sur la ligne choisie la **retire** (`Selected` blank, `OnChange`) ; `Items` vide → pas de liste ; `View` → aucun effet.
- **`ListBox`** : `SelectMultiple` faux → un clic remplace, clic sur la ligne choisie la **garde** ; vrai → `SelectedItems` ordre des clics, second clic retire.
- **`Radio`** : flèches clavier déplacent la sélection, **bouclent** aux extrémités (haut sur la 1re → dernière, bas sur la dernière → 1re).
- **`Rating`** : `Max` rend autant d'étoiles ; clic fixe `Value` (**pas de demi-étoile**) ; `ShowValue` n'affiche **aucun texte** ; clic sur l'étoile déjà choisie → pas d'`OnChange` ; flèches ±1.
- **`HtmlViewer`** : clic hors lien → `OnSelect` ; clic sur lien → ouvre un nouvel onglet, **pas d'`OnSelect`** ; `View` → pas d'`OnSelect` ; `HtmlText` blank → vide.

## 8. `ComboBox` / `DropDown` / `DatePicker`

- **`ComboBox`** :
  - `SelectMultiple` faux : choix ferme la liste, affiche le choix (pastille jaune, × au focus), `OnChange` ; autre choix remplace ; réouverture → choix en évidence + champ recherche.
  - vrai : liste **reste ouverte**, pastille par clic, `OnChange` à chaque clic, second clic retire ; `SelectedItems` ordre des clics, `Selected` = dernière choisie.
  - `IsSearchable` vrai : invite « Rechercher des éléments », frappe filtre (sous-chaîne, insensible à la casse, **seuls `SearchFields` comptent**) ; `SearchText` = saisie, reste après fermeture. Faux : pas de champ.
  - **`DisplayFields` multi → n'affiche que le 1er champ.** Liste de textes exige `DisplayFields`/`SearchFields` `["Value"]` sinon liste vide.
  - `DefaultSelectedItems` sélectionne au chargement ; `View` → boîte blanche sans chevron.
  - Géométrie : fermé multi « N éléments » ; ouvert volet largeur=contrôle, pastilles hauteur 30 radius 0 jaunes qui wrappent, × 22×30, champ recherche, lignes de liste 30.
- **`DropDown`** : chevron **34×40** (pas un carré de la hauteur) ; volet ligne 43, `max-height` 400 avant défilement ; **bascule vers le haut** si le contrôle est en bas d'écran ; **texte long wrap** multi-lignes (pas de rognage/ellipse).
- **`DatePicker`** : `IsEditable` vrai → saisie acceptée si elle suit le `Format` (`OnChange`), sinon le texte reste et `SelectedDate` devient blank ; `DefaultDate` blank → invite grise « 31 décembre 2001 », `SelectedDate` blank ; `Format` LongDate « jeudi 12 novembre 2026 », « dd/mm/yyyy » → « 12/11/2026 » ; `StartYear`/`EndYear` bornent la navigation (flèches grisées) ; liste des années pilotée au clavier (pas à la souris) ; bas du calendrier fixe (4/5/6 lignes de semaines). Calendrier Pikaday : semaine commence **dimanche**, **pas de jours des mois voisins** (cellules vides), aria-labels des jours **en anglais**, boutons OK/Annuler.

## 9. Survol / appui / focus — sémantique

- **`HoverColor`/`PressedColor` = le TEXTE** ; **`HoverFill`/`PressedFill` = le fond du contrôle entier** (libellé compris) ; **`HoverBorderColor`/`PressedBorderColor` = la bordure**.
- Par contrôle : **CheckBox** fond+libellé (la case SVG ne change pas) ; **Toggle** `FalseHoverFill`/`TrueHoverFill` sur la piste, bordure sur le cadre (pas de `PressedFill` distinct si non posé) ; **Icon** fond+glyphe+bordure (les 3) ; **Rectangle/Circle** polygone de remplissage ; **Image** bordure (+fond derrière l'image) ; **Radio** texte de l'option + fond de l'option **hors pastille** ; **ListBox** fond+texte de ligne, bordure du contrôle.
- **`Label` : aucun changement au survol.** **DropDown/ComboBox** : le survol colore la **bordure** (`HoverBorderColor`).
- **`ListBox`** : ligne choisie (souris ailleurs) = `SelectionFill` `rgb(122,102,24)` texte blanc ; **bordure au focus 4px** ; survol ligne jaune.
- **Appui** : la couleur pressée ne persiste pas après relâche+sortie ; **persiste tant que le clic est maintenu** même pointeur sorti ; **focus clavier = `PressedFill`** (un bouton focus garde la couleur pressée jusqu'à perte du focus) ; Espace active `OnSelect` ; **transition 0s** (instantané) ; **tactile = identique à la souris** (applique `PressedFill`).

## 10. Rendu — géométrie / styles à appliquer

- **`Toggle`** : piste 52×28 radius 14, poignée 20×20 marge 4, libellé **40 fixe** (`Width` = 40 + piste) ; `TextPosition` Gauche → libellé à gauche ; `BorderThickness` cadre tout le contrôle ; normal piste off `rgb(128,130,133)` / on `rgb(121,102,24)`, poignée blanche ; disabled piste `rgb(186,186,186)` poignée `rgb(70,68,64)`.
- **`CheckBox`** : case SVG viewBox 36, rect 28×28 stroke 2, coche polygon (opacity 0/1) ; case ≈ 24,9px pour `CheckboxSize` 40 ; libellé ≈ 4px après la case.
- **`Radio`** : pastille 0,8×`RadioSize`, SVG circle r16 stroke 2, point choisi r8 ; **`Align` = text-align du libellé** (ne déplace pas la pastille) ; espacement pastille→libellé ≈ 4px ; horizontal pitch ≈ 75–78, options contiguës alignées à gauche.
- **`Slider`** : rail 3px ; poignée 24×24 défaut, **`HandleSize` 42 → 42×42 déborde de la boîte** ; `ShowValue` = bulle au survol/drag ; vertical rail vertical.
- **`Rating`** : étoile = Hauteur ; glyphes Symbols pleine **U+E1CF** / vide **U+E1CE**, **même couleur** (`Color`), font 34px (c'est le glyphe qui change, pas la couleur).
- **`Icon`** : SVG fill = `Color` (toutes les formes) ; **`Rotation` sur le wrapper** ; boîte non carrée → dessin centré à l'échelle du plus petit côté ; **`PaddingLeft`/`Top` réduisent et décalent le SVG** ; **`Disabled` = blanc cassé `rgb(244,244,244)`** (pas gris foncé) ; `View` = normal ; `AccessibleLabel` → `aria-label`.
- **`Circle`/`Arrow`** : SVG viewBox = W×H, `preserveAspectRatio` meet/none ; bordure = ellipse séparée stroke = `BorderThickness` ; **`Arrow` = cercle + polygone flèche**.
- **`HtmlViewer` sanitisation** : retire `script`/`iframe`/`object`/`embed`/`svg`/`style`/`link`/`form` (garde l'`input` enfant), attributs `on*`, `href`/`src` `javascript:` ; garde `p`/`a`/`img`/`input`/`button`/`h1`/`table` ; **`style` inline CONSERVÉ** ; hérite `Size`/`Font`/`Color` ; pas de `target`/`rel` sur `<a>`. **`line-height: normal`** (pas 1,4), AutoHeight = n×line-height + 12.
- **`ModernText`/`ModernLink`** : line-height **1,4×fontSize**, AutoHeight = n×lh + 10 ; `ModernText` `<pre>`, `ModernLink` `<a>`. **`Label` classique** : line-height **1,2×fontSize**, AutoHeight + padding 5+5.
- **`DropShadow`** (conteneurs, radius 4px) : None `none` ; Light `rgba(0,0,0,.14) 0 1px 2px 0, rgba(0,0,0,.12) 0 0 2px 0` ; Semilight `…0 2px 4px…` ; Regular `…0 4px 8px…` ; Semibold `…0 8px 16px…` ; Bold `rgba(0,0,0,.24) 0 14px 28.8px 0, rgba(0,0,0,.2) 0 0 8px 0` ; ExtraBold `rgba(0,0,0,.24) 0 32px 64px 0, rgba(0,0,0,.2) 0 0 8px 0`.
- **`GroupContainer`** : radius 4px. **`FluidGrid`** : bordure 2px noire, **pas un tab stop** (`FocusedBorderThickness` ne s'applique pas, le focus sort du contrôle).

## 11. `Attachments` / `AddMedia` / `Lookup`

- **`Attachments`** : défaut hauteur 300, bordure 2px ; vide → « Il n'y a aucun fichier joint. » puis lien « Joindre un fichier » (span cliquable) ; avec pièce → ligne 38,5 (icône fichier 23×23 + nom=bouton 17,33px + statut « Non enregistré » 13px + bouton supprimer × 38,5×38,5 aria « Supprimer <nom> ») ; survol sans changement par défaut.
- **`AddMedia`** : défaut hauteur 246, label centré « Appuyer ou cliquer pour ajouter une image » ; avec image → « Modifier l'image », **l'image n'est PAS affichée**.
- **`Lookup`** : **déprécié** (absent de Studio), rendu comme un DropDown, non peuplable (`DataSource`/`DataField`) → **à ignorer**.
