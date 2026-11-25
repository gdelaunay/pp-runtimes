# Relevés Studio — fiche 1 : modernes, Table et pièces jointes

- **Date** : 25/11/2026.
- **Studio** : `v3.26112.12.388306728` (URL de l'iframe d'édition).
- **Environnement** : gd-dev (« Développement »), app canvas existante « Relevés », écran ajouté `scrModernes` (gardé).
- **Conditions** : tablette 1366×768, fr-FR, thème de l'app inchangé ; player web dans Chrome, échelle d'affichage 0,91 (les tailles ci-dessous sont en px d'app : `offsetWidth`/`offsetHeight`).
- **Méthode** : contrôles posés par le volet Insérer avec leurs défauts. Lecture du DOM de l'iframe `runtime-app.powerplatform.com` (`getComputedStyle`, chrome-devtools). Valeurs runtime lues par `Copy(JSON(…))`, puis le presse-papiers. Trois publications : la première avec `GroupBy` = `""` ; la deuxième avec `GroupBy` = `"Subtitle"` ; la troisième avec un `GroupBy` par enregistrement, `MaxInlineItems` = 3 sur `AvatarGroup2` (autorisé hors liste) et `CardGallery2` sur « Projets pp » pour tenter l'état de chargement.
- **Mise en page** : les défauts (galerie 680×600, Table 800×500, pièces jointes 400×300) ne tiennent pas ensemble à l'écran. Quatre boutons de vue posent `vVue`, et `Visible` de chaque contrôle en dépend : « Petits » montre Persona, MetricCard et AvatarGroup, « Galerie », « Table » et « PJ » montrent un gros contrôle chacun, en (16, 48). `MaxColumns` et `SelectMultiple` sont liés à des variables (`Coalesce(vCols, 0)`, `Coalesce(vMulti, false)`) pour basculer au player sans republier.
- **Hypothèses** : celles de `canvas/docs/fr/support.md` (rendu actuel du moteur) et les défauts de `canvas/reference/controls.json`.
- **Couleurs** : notées en hexadécimal, lues en `rgb()` (`#242424` = rgb(36, 36, 36), `#424242` = rgb(66, 66, 66), `#616161` = rgb(97, 97, 97), `#0F6CBD` = rgb(15, 108, 189), `#E0E0E0` = rgb(224, 224, 224), `#D1D1D1` = rgb(209, 209, 209)).

## 1. `ModernPersona` (1.2.2, défaut 220×75)

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 1.1 | Taille de l'avatar | défauts (`Persona1`) | `span.fui-Avatar.fui-Persona__avatar` 32×32, rond (`border-radius` 10000px) ; initiales 14px/600 blanc sur `#0F6CBD` | DOM | ➕ |
| 1.2 | `Name` | défauts | `span.fui-Persona__primaryText` 16px, 400, `line-height` 22.4px, `#242424` | DOM | ➕ |
| 1.3 | `Caption` | défauts | `span.fui-Persona__secondaryText` 14px, 400, `line-height` 19.6px, `#424242` | DOM | ➕ |
| 1.4 | `Details` | `Persona2` : `Details` = `"Détails test"` (vide par défaut, rien à mesurer) | `span.fui-Persona__tertiaryText` 12px, 400, `line-height` 16.8px, `#424242` | DOM | ➕ |
| 1.5 | Espacement avatar → texte | défauts | `margin-right` 8px sur l'avatar (texte à x = 48 = 8 + 32 + 8) | DOM | ➕ |
| 1.6 | Espacement entre lignes | `Persona2` (3 lignes) | aucun : lignes empilées sur leur `line-height` (y = 8 / 31 / 50 ; bloc 59 = 22,4 + 19,6 + 16,8) ; conteneur `div.fui-Persona` en `display: grid` | DOM | ➕ |
| 1.7 | Conteneur | défauts | wrapper 220×75 `padding` 8px, `display: flex` ; la persona (204×42 à 2 lignes) est centrée verticalement (y = 17) | DOM | ➕ |
| 1.8 | Badge de présence | `Persona2` : `Presence` = `PresenceBadge.Available` | `div.fui-PresenceBadge.fui-Avatar__badge` 10×10, position (22, 22) dans l'avatar 32 (bas-droite), fond blanc, rond, `padding` 1px, icône SVG `#13A10E` ; texte masqué « Disponible » pour l'accessibilité | DOM | ➕ |

## 2. `ModernMetricCard` (1.0.0, défaut 250×200)

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 2.1 | `padding` de la carte | défauts | `span.metric-card__surface` `padding` 20px, `display: flex` colonne, `gap` 8px, fond blanc, pas de bordure | DOM | ➕ |
| 2.2 | `border-radius` | défauts | 16px (surface et conteneur) ; ombre `rgba(0,0,0,.14) 0 1px 2px 0, rgba(0,0,0,.12) 0 0 2px 0` | DOM | ➕ |
| 2.3 | `Title` | défauts (« Revenu mensuel ») | `fui-Text` 14px, 600, `line-height` 20px, `#242424` | DOM | ✅ (14 supposé) |
| 2.4 | `DisplayText` | défauts (« 128 450 $ ») | `fui-Text` 32px, 600, `line-height` 40px, `#242424` | DOM | ✅ (32 supposé) |
| 2.5 | `Description` | défauts (« Septembre : Amérique du Nord ») | `fui-Text` 12px, 400, `line-height` 18px, `#424242` | DOM | ✅ (12 supposé) |
| 2.6 | Texte de tendance | défauts | pastille `fui-Badge.metric-card__trend-pill` 50×26 « +18,6 » 14px/600, `padding` 3px 8px, `border-radius` 14px, bordure 1px (`::after`) ; puis « % de plus que le mois dernier » 14px/400, `line-height` 20px, `#424242`, sous la pastille (écart 8px) | DOM | ➕ |
| 2.7 | Liseré | défauts | `span.metric-card__highlight` 250×4 en haut (top 0, left 0), `#0F6CBD` | DOM | ✅ (4px supposé) |
| 2.8 | Flèche `TrendType` Positive | `MetricCard1` (défaut `Positive`) | **aucune flèche** (0 SVG, pas de `::before`) ; pastille texte `#0E700E` sur `#F1FAF1`, bordure `#9FD89F` | DOM | ❌ (flèche supposée) |
| 2.9 | Flèche `TrendType` Negative | `MetricCard2` : `TrendType` = `MetricCardTrendType.Negative` | aucune flèche ; texte `#BC2F32` sur `#FDF6F6`, bordure `#F1BBBC` ; le texte reste « +18,6 » | DOM | ❌ |
| 2.10 | Flèche `TrendType` Neutral | `MetricCard3` : `TrendType` = `MetricCardTrendType.Neutral` | aucune flèche ; texte `#616161` sur `#FFFFFF`, bordure `#E0E0E0` | DOM | ❌ (trait supposé) |

## 3. `ModernAvatarGroup` (1.3.0, défaut 300×64, disposition « Pile »)

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 3.1 | Écart réel, `Gap` par défaut (vide) | `AvatarGroup1` défauts | 5 `button.fui-AvatarGroupItem` 44×44 aux x = 0/28/56/84/112 (`margin-left` −16px dès le 2ᵉ) ; avatars de 32 → recouvrement de 4px | DOM | ➕ |
| 3.2 | Écart réel, `Gap` = 8 | `AvatarGroup2` : `Gap` = 8 | identique : `margin-left` −16px, pas de 28px — `Gap` sans effet en disposition « Pile » | DOM | ➕ |
| 3.3 | Taille d'un avatar | défauts (`AvatarSize` 32) | `span.fui-Avatar.size-32` 32×32 à (0, 6) dans le bouton 44 ; anneau `box-shadow 0 0 0 2px #FAFAFA` ; initiales 14px/600 ; groupe 156×44 centré verticalement (y = 10) | DOM | ➕ |
| 3.4 | Badges | défauts (`ShowPresence` activé) | 10×10 à (22, 22) ; available `#13A10E`, busy et do not disturb `#D13438`, away `#EAA300`, offline `#616161` | DOM | ➕ |
| 3.5 | Bouton de débordement « +N » | défauts | absent : 5 éléments pour 5 au plus (`MaxInlineItems` 5), aucun débordement | DOM | — |
| 3.6 | Bouton « +N » | `AvatarGroup2` : `MaxInlineItems` = 3 (3ᵉ publication) | 3 avatars (groupe 100×44) puis `button.fui-Button` 44×44 en `margin-left` −16px, rond, `aria-label` « Afficher 2 personnes supplémentaires », `aria-haspopup=dialog` ; pastille interne 32×32 à (0, 6), fond blanc, bordure 1px `#D1D1D1`, rond ; texte « +2 » 14px/600, `line-height` 14px, `#424242` | DOM | ➕ |
| 3.7 | Fenêtre de débordement | clic sur « +2 » | `div[role=dialog]` en `position: fixed`, 260×320 (hors échelle de l'app), fond blanc, `border-radius` 4px, ombre `rgba(0,0,0,.12) 0 0 2px 0, rgba(0,0,0,.14) 0 8px 16px 0`, `padding` 8px ; `role=list` `padding` 4px `gap` 2px ; une ligne `role=listitem` par personne cachée : `button.fui-Button.overflow-row-button` 236×44, `border-radius` 4px, `padding` 4px 8px, `gap` 8px, avatar 32 avec badge de présence, nom 14px/600 `#424242` (« Dan Lee », « Eve Park ») | DOM, clic réel | ➕ |

## 4. `ModernCardGallery` (1.1.0, défaut 680×600)

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 4.a | Formule du défaut `Items` | défauts | `ModernCardGallerySample` | barre de formule | ✅ |
| 4.a | Valeur au player | `Copy(JSON(CardGallery1.Items))` refusé par Studio : « Le nom n'est pas valide. « Items » n'est pas reconnu. » ; `JSON(ModernCardGallerySample)` refusé : « La valeur transmise à la fonction JSON contient un fichier multimédia et n'est pas prise en charge par défaut. » → `Copy(JSON(ModernCardGallerySample, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))` | `[{"Body":null,"Subtitle":"Watercolor · Emma Carter","Title":"Watercolor Wonders"},{"Body":null,"Subtitle":"Digital · Liam Brooks","Title":"Sketch & Story"},{"Body":null,"Subtitle":"Acrylic · Ava Mitchell","Title":"Abstract Study"},{"Body":null,"Subtitle":"Mixed media · Noah Bennett","Title":"Gallery Highlights"},{"Body":null,"Subtitle":"Digital · Sophia Reed","Title":"Live Demo Piece"},{"Body":null,"Subtitle":"Watercolor · Mason Clark","Title":"Studio Collection"}]` ; colonnes image (`Image`, `HeaderImage`) écartées par le JSON, servies par le runtime en URL d'images | presse-papiers | ➕ |
| 4.b | Colonnes | défauts (`MaxColumns` 0, `MinCardWidth` 240) | 2 colonnes : lignes `role=row` en `display: grid`, `grid-template-columns` 316.5px 316.5px | DOM | ➕ |
| 4.b | Écart entre cartes | défauts (`Gap` 16) | 16px en colonne (`column-gap`) et en ligne (lignes en `transform: translateY` 0 / 216 / 432) | DOM | ➕ |
| 4.b | Padding du conteneur | défauts | 8px (wrapper 680×600) ; zone de lignes 649 de large | DOM | ➕ |
| 4.b | Carte | défauts | `div.fui-Card` 316,5×200, fond blanc, `border-radius` 16px, ombre `rgba(0,0,0,.14) 0 4px 8px 0, rgba(0,0,0,.12) 0 0 2px 0` ; aperçu `fui-CardPreview` 317×134 (image en `background-image`, `margin-bottom` −12px) ; en-tête `fui-CardHeader` 78 de haut, `padding` 0 12px, image d'en-tête 36×36 (ou 32×32) avec `margin-right` 12px ; titre 16px, `line-height` 22px, graisse 700 sur le `span` interne, `#242424` ; sous-titre 14px/400, `line-height` 20px, `#242424` ; description (`Body` null) de hauteur 0 | DOM | ➕ |
| 4.c | `MaxColumns` = 1 | bouton « Cols » → `vCols` = 1 | 1 colonne de 649px ; zone de lignes 649×1280 (6 × 200 + 5 × 16) | DOM | ➕ |
| 4.c | `MaxColumns` = 2 | `vCols` = 2 | 2 colonnes de 316,5px, identique au défaut | DOM | ➕ |
| 4.d | Défilement | défauts (6 cartes > 600) | élément qui défile : `div[role=grid]` (« Galerie de cartes », classe atomique `___1r5amyg`), `overflow-x: hidden`, `overflow-y: auto`, vertical ; barre native visible (15px : `clientWidth` 665 sur 680) ; `scrollHeight` 648 ; lignes virtualisées (en 1 colonne, 5 rangées montées sur 6) | DOM | ➕ |
| 4.e | Survol | défauts (`Selectable` vaut true par défaut) | fond de la carte `#F5F5F5`, ombre inchangée | DOM, survol réel | ➕ |
| 4.e | Clic puis sélection | défauts | cellule `role=gridcell` `aria-selected=true`, anneau `box-shadow 0 0 0 2px #0F6CBD` (radius 16) ; carte de nouveau blanche hors survol ; sélecteur rempli `#0F6CBD`. Re-cliquer sur la carte sélectionnée la garde ; cliquer sur une autre déplace la sélection | DOM, clics réels | ➕ |
| 4.e | Sorties (noms dans Studio) | — | `Selected`, `SelectedItems` (pas de `SelectedCard*` en sortie : `SelectedCardBorderColor`, `SelectedCardBorderThickness`, `SelectedCardFill` sont des entrées) | menu de la barre de formule | ➕ |
| 4.e | Valeurs | avant toute sélection, puis clic sur « Watercolor Wonders » | avant : `Selected` → `null`, `SelectedItems` → `null` ; après : `Selected` → `{"Body":null,"Subtitle":"Watercolor · Emma Carter","Title":"Watercolor Wonders"}`, `SelectedItems` → `[` même enregistrement `]` | presse-papiers | ➕ |
| 4.f | Sélecteur (`ShowSelector` vaut true par défaut) | défauts | `span[data-testid=card-gallery-affordance][data-affordance=radio]`, `aria-hidden`, 18×18 à (291, 8) : en haut à droite, à 8px des bords ; fond blanc, bordure 1px `#D1D1D1`, rond ; sélectionné : fond et bordure `#0F6CBD`, sans coche | DOM | ➕ |
| 4.g | `SelectMultiple` = true | bouton « Multi » → `vMulti` = true | grille `aria-multiselectable` ; sélecteur `data-affordance=checkbox`, `border-radius` 2px ; coché : fond `#0F6CBD` et coche `::after` 5×9, bordures droite et basse de 2px blanches, `rotate(45deg)`. Un clic bascule la carte (re-clic = désélection). La sélection simple faite avant est conservée | DOM | ➕ |
| 4.g | Sorties à deux cartes et plus | sélection « Sketch & Story » (gardée), « Watercolor Wonders », « Abstract Study » | `SelectedItems` → `[Sketch & Story, Watercolor Wonders, Abstract Study]` (ordre des clics, enregistrements complets) ; `Selected` → « Abstract Study » (dernière cliquée). Après désélection de « Watercolor Wonders » : `Selected` → « Abstract Study » | presse-papiers | ➕ |
| 4.h | `IsLoading` = true | — | **absente** des entrées : le menu de la barre passe de `Items` à `LoadingStateText`. `IsLoading` est une sortie (doc Microsoft : `Items` pas encore résolu) | menu de la barre de formule | ➕ |
| 4.h | État de chargement (`LoadingStateText` par défaut puis `"Test"`) | `CardGallery2` posée par le volet Insérer avec la source « Projets pp », puis `Items` = `Filter('Projets pp', StartsWith(Nom, vFiltre))`, `LoadingStateText` = `If(vTxt, "Test", "Chargement")` (formule acceptée), vue « Load » ; `MutationObserver` sur tout le document de l'iframe (états consignés à chaque mutation) | **non obtenu** en 4 scénarios : (1) changement de filtre, vide → `rel_1` : « Aucun élément » puis grille remplie, sans état intermédiaire ; (2) `Refresh('Projets pp')` : aucune mutation ; (3) filtre posé galerie masquée, puis affichage : la galerie se monte déjà remplie (`Items` évalué pendant qu'elle est masquée) ; (4) réseau « Slow 3G » et CPU ×10, `rel_1` → `rel_2` : l'ancien contenu reste 3 s puis est remplacé d'un coup. Aucun texte « Chargement », spinner, squelette ni `aria-busy` vu | DOM (observateur) | ⛔ (état jamais rendu dans ces scénarios) |
| 4.h | État vide | `CardGallery2`, `vFiltre` vide (`StartsWith(Nom, Blank())` ne renvoie rien) | wrapper `role=status` 680×600 `padding` 8px ; texte « Aucun élément » 664×584, 14px/400, `#616161` | DOM | ➕ |
| 4.i | Valeurs proposées pour `GroupBy` | défauts | aucune : « Grouper par » est un champ texte libre (source « Aucun »), défaut `""`. C'est une expression évaluée pour chaque enregistrement (`ThisItem.…`, doc Microsoft) ; Studio y refuse les variables : « Vous ne pouvez pas utiliser la fonction Coalesce dans les expressions de cette propriété. », « Vous ne pouvez pas accéder à vGrp dans les expressions de cette propriété. » | volet, barre de formule | ➕ |
| 4.i | Constante | `GroupBy` = `"Subtitle"` (2ᵉ publication) | la même valeur pour tous les enregistrements donne un seul groupe « Subtitle (6) » | DOM | ➕ |
| 4.i | Rendu groupé | `GroupBy` = `Left(ThisItem.Subtitle, Find(" ·", ThisItem.Subtitle) - 1)` (3ᵉ publication) | 4 groupes dans l'ordre de première apparition dans `Items` : « Watercolor (2) », « Digital (2) », « Acrylic (1) », « Mixed media (1) » ; dans un groupe, les cartes gardent leur ordre relatif (Watercolor Wonders puis Studio Collection). Chaque groupe démarre une nouvelle rangée (une carte seule laisse la 2ᵉ colonne vide). Ligne d'en-tête `role=row` 649×32 → `role=columnheader` → `button` `aria-expanded` (chevron SVG 16×16 `#242424`, `gap` 4px), libellé 16px/600 `#242424` (`role=heading`), compte « (n) » 16px/400 `#616161`. Pas vertical : en-tête 32 + 16, cartes 200 + 16 (y = 0 / 48 / 264 / 312 / 528 / 576 / 792 / 840 ; hauteur 1040). Un clic sur l'en-tête replie le groupe (`aria-expanded=false`, cartes retirées) | DOM, clic réel | ➕ |

## 5. `Table` (OneGrid 1.0.278) avec source

`Items` = `'Projets pp'` : la première table `pptst_` proposée, déjà présente dans l'app. Taille 800×500 par défaut. Rendu : grille ag-grid (`div.ag-theme-balham` dans `div.pcf-grid`, `ms-FocusZone`).

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 5.1 | Hauteur des lignes | défauts | 42px (`ag-row`, positionnées par `transform` 0 / 42 / 84…) | DOM | ➕ |
| 5.2 | Hauteur de l'en-tête | défauts | 42px (`ag-header-row`) | DOM | ➕ |
| 5.3 | Police et couleur de l'en-tête | défauts | libellé `label.ms-Label` (`padding` 5px 0) : Segoe UI 14px, 600, `line-height` 20px, `#242424`, à x = 12 ; chevron `ChevronDownSmall` (FabricMDL2Icons) 8px `#616161` après le libellé ; fond blanc | DOM | ➕ |
| 5.4 | Police et couleur des cellules | défauts | Segoe UI 14px, 400, `line-height` 20px, `#242424` ; contenu `ms-Stack`, `padding` 0 10px, centré verticalement ; option (Statut) en `label`, `padding` 4px 8px, `border-radius` 2px, sans fond | DOM | ➕ |
| 5.5 | Séparateurs | défauts | horizontaux seulement : `border-bottom` 1px `#E0E0E0` sous l'en-tête et sous chaque cellule ; aucun séparateur vertical | DOM | ➕ |
| 5.6 | Largeur des colonnes | défauts | colonne d'état de ligne 20 (sans libellé ni bordure), Nom 90, les 7 autres 89 → 733 ; libellés tronqués (« Date … », « Échéa… ») | DOM | ➕ |
| 5.7 | Ligne au survol | défauts | ligne `ag-row-hover` fond `#F5F5F5` ; la cellule survolée a en plus un fond `rgba(0,0,0,.1)` | DOM, survol réel | ➕ |
| 5.8 | Ligne sélectionnée | clic sur la cellule « rel_002 » | ligne `ag-row-selected ag-row-focus`, `aria-selected=true`, fond `#EBF3FC` ; cellule cliquée `ag-cell-focus` encadrée de 2px noirs (`#000`) | DOM, clic réel | ➕ |
| 5.9 | Défilement | défauts (307 lignes) | `ag-body-viewport` 733×411, `overflow-y: auto`, barre propre `ag-body-vertical-scroll` 15×411 ; pas de défilement horizontal ; chargement par page (`scrollHeight` 1092, soit 26 lignes, puis 2142 après défilement en bas) | DOM | ➕ |
| 5.10 | Pied | défauts | sous la grille (grille 454 + pied 46) : « Nb de lignes : 307 », 14px/400, `#424242` | DOM | ➕ |
| 5.11 | Colonnes par défaut | défauts | Nom, Statut, Date de début, Échéance, Budget, Priorité, Notes, Tags (`TableDataField@1.5.0`, variante `textualColumn`, champs `pptst_*`) | YAML de l'écran, DOM | ➕ |
| 5.12 | Sortie `Selected` après un clic | `Copy(JSON(Table1.Selected, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))` ; sans options, Studio refuse : « La fonction JSON ne peut pas sérialiser des tables/objets avec une propriété imbriquée appelée « _ownerid_value » de type « Polymorphic ». » | `{"pptst_budget":null,"pptst_datedebut":null,"pptst_echeance":null,"pptst_nom":"rel_002","pptst_notes":null,"pptst_ppprojetid":"<identifiant masqué>","pptst_priorite":null,"pptst_statut":null,"pptst_tags":null}` | presse-papiers | ➕ |

## 6. `ModernAttachments` (« Pièces jointes », Aperçu, 1.4.0)

Disponible dans le volet Insérer (catégorie « Entrée »), sans option à activer.

### Défauts lus dans Studio

Liste complète du menu de la barre de formule. Le volet Propriétés n'en montre pas d'autres.

| N° | Propriété | Valeur lue | Verdict (catalogue) |
|---|---|---|---|
| 6.1 | `AcceptedFileTypes` | vide | ✅ |
| 6.2 | `AccessibleLabel` | `""` | ✅ |
| 6.3 | `BasePaletteColor` | vide | ✅ |
| 6.4 | `BorderColor` | vide | ✅ |
| 6.5 | `BorderStyle` | `""` | ➕ (catalogue : pas de défaut) |
| 6.6 | `BorderThickness` | vide | ✅ |
| 6.7 | `ContentLanguage` | `""` | ✅ |
| 6.8 | `DisplayMode` | `DisplayMode.Edit` | ✅ |
| 6.9 | `DropShadow` | `DropShadow.Regular` (volet : « Normal ») | ✅ |
| 6.10 | `DropZoneText` | `"Faites glisser les fichiers ici ou cliquez pour parcourir"` | ✅ |
| 6.11 | `DropZoneVisibility` | `DropZoneVisibility.Auto` (volet : « Automatique ») | ➕ (absente du catalogue) |
| 6.12 | `Fill` | vide | ✅ |
| 6.13 | `Font` | `""` | ➕ (catalogue : pas de défaut) |
| 6.14 | `Height` | `300` | ✅ |
| 6.15 | `Items` | vide | ✅ |
| 6.16 | `MaxAttachments` | `10` | ✅ |
| 6.17 | `MaxAttachmentSize` | `10` | ✅ |
| 6.18 | `MaxAttachmentsText` | `"Nombre maximal de pièces jointes atteint"` | ✅ |
| 6.19 | `NoAttachmentsText` | `"Aucune pièce jointe"` | ✅ |
| 6.20 | `OnAddFile`, `OnError`, `OnRemoveFile`, `OnSelect`, `OnUndoRemoveFile` | `false` | ✅ |
| 6.21 | `PaddingBottom`, `PaddingLeft`, `PaddingRight`, `PaddingTop` | `8` | ✅ |
| 6.22 | `RadiusBottomLeft`, `RadiusBottomRight`, `RadiusTopLeft`, `RadiusTopRight` | `12` (volet « Rayon de la bordure » vide) | ✅ |
| 6.23 | `ShowFooter` | `true` | ✅ |
| 6.24 | `Tooltip` | `""` | ✅ |
| 6.25 | `Visible` | `true` | ✅ |
| 6.26 | `Width` | `400` | ✅ |
| 6.27 | `X`, `Y` | `220`, `220` à l'insertion (catalogue : 0, 0 — position d'insertion, pas un défaut) | ➕ |

### Rendu au player, à vide

| N° | Point | Réglage posé | Valeur lue | Méthode de lecture | Verdict |
|---|---|---|---|---|---|
| 6.28 | Conteneur | défauts | 400×300, fond blanc, `border-radius` 12px, `padding` 8px, ombre `rgba(0,0,0,.14) 0 4px 8px 0, rgba(0,0,0,.12) 0 0 2px 0`, `overflow: hidden` | DOM | ➕ |
| 6.29 | Zone de dépôt | défauts | `<button>` 384×103, fond `#FAFAFA`, bordure 2px `dashed` `#D1D1D1`, `border-radius` 4px, `padding` 12px, `margin-bottom` 8px ; pastille ronde 34×34 `#F0F0F0` avec trombone SVG 24px `#0F6CBD` ; « Faites glisser les fichiers ici ou cliquez pour parcourir » 14px/400 `#242424` ; « Max 10 Mo par fichier » 12px/400 `#616161` (`margin-top` 2px) ; `input type=file` caché, `multiple`, sans `accept` | DOM | ➕ |
| 6.30 | État vide | défauts | bloc 384×148 ; contenu centré, `padding` 16px, `gap` 4px : icône document SVG 32px `#707070`, « Aucune pièce jointe » 14px/400 `#707070` | DOM | ➕ |
| 6.31 | Pied (`ShowFooter`) | défauts | 384×25, `border-top` 1px `#E0E0E0`, `padding-top` 8px : « 0 pièces jointes » 12px/400 `#242424` à gauche ; `button.fui-Link` « Joindre un fichier » 12px/600 `#0F6CBD` avec trombone SVG 12px, `gap` 2px, à droite | DOM | ➕ |

## Hors périmètre

- Insérer `Table` affiche dans le volet Propriétés : « Une nouvelle version de ce contrôle est disponible. » (bouton « Mettre à jour », non cliqué). L'écran signale : « Cet écran contient 1 contrôles pouvant être mis à jour vers des versions plus récentes. »
- Insérer `ModernCardGallery` ou `Table` ouvre « Sélectionner une source de données » (« Projets pp », « Users » dans l'app). Si on choisit une source pour la galerie, Studio mappe seul les champs : `Title` = `ThisItem.'Code (maker)'`, `Subtitle` = `ThisItem.Courriel`, `Description` = `ThisItem.'Fx libellé'`, `Image` et `HeaderImage` = `ThisItem.Photo`.
- Une galerie masquée (`Visible` faux) évalue quand même son `Items` : affichée ensuite, elle est déjà remplie.
- Le volet de la galerie affiche « Aucune valeur » pour Titre, Sous-titre et Description, alors que les formules par défaut sont `ThisItem.*`. « Grouper par » reste à « Aucune valeur » après `GroupBy` = `"Subtitle"`.
- Le volet de la galerie affiche « pouvant être sélecti… » (minuscule) pour `Selectable`.
- 1ʳᵉ publication : notification « Publish failed » (« Something went wrong. We weren't able to publish your app, try again. ») à 14:11:04, puis « Publish successful » à 14:11:19 sans nouvelle action.
- Player : bannières « Une nouvelle version de cette application s'annonce. Nous vous informerons quand elle sera disponible. » puis « Vous utilisez une ancienne version de cette application. Actualisez pour utiliser la version la plus récente. ».
- Galerie : juste après une publication, les cartes s'affichent un instant sans image (chargement différé).
- `MetricCard` : l'accessibilité annonce « Plus 18,6; Positif|Négatif|Neutre ». Le texte « +18,6 » ne change pas avec `TrendType`.
- `ModernAvatarGroup` : `Cara Singh` (sans couleur) est rendue sur `#0F6CBD` ; les autres lignes utilisent leur couleur Fluent (rouge `#F1BBBC`/`#751D1F`, bleu `#A9D3F2`/`#004377`…).

## Annexe — YAML de `scrModernes`

Obtenu par « Copier » sur l'écran dans l'arborescence (même contenu que « Afficher code »).

```yaml
Screens:
  scrModernes:
    Properties:
      LoadingSpinnerColor: =RGBA(56, 96, 178, 1)
    Children:
      - btnModVersR6:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Navigate(scrR6)
            Text: ="← R6"
            Width: =110
            X: =1246
            Y: =8
      - Persona1:
          Control: ModernPersona@1.2.2
          Properties:
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =16
            Y: =48
      - Persona2:
          Control: ModernPersona@1.2.2
          Properties:
            Details: ="Détails test"
            Presence: =PresenceBadge.Available
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =16
            Y: =130
      - MetricCard1:
          Control: ModernMetricCard@1.0.0
          Properties:
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =250
            Y: =48
      - MetricCard2:
          Control: ModernMetricCard@1.0.0
          Properties:
            TrendType: =MetricCardTrendType.Negative
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =516
            Y: =48
      - MetricCard3:
          Control: ModernMetricCard@1.0.0
          Properties:
            TrendType: =MetricCardTrendType.Neutral
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =782
            Y: =48
      - CardGallery1:
          Control: ModernCardGallery@1.1.0
          Properties:
            GroupBy: =Left(ThisItem.Subtitle, Find(" ·", ThisItem.Subtitle) - 1)
            MaxColumns: =Coalesce(vCols, 0)
            SelectMultiple: =Coalesce(vMulti, false)
            Visible: =vVue = "G"
            X: =16
            Y: =48
      - AvatarGroup1:
          Control: ModernAvatarGroup@1.3.0
          Properties:
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =1048
            Y: =48
      - AvatarGroup2:
          Control: ModernAvatarGroup@1.3.0
          Properties:
            Gap: =8
            MaxInlineItems: =3
            Visible: =IsBlank(vVue) || vVue = "P"
            X: =1048
            Y: =128
      - Table1:
          Control: Table@1.0.278
          Properties:
            Items: ='Projets pp'
            Visible: =vVue = "T"
            X: =16
            Y: =48
          Children:
            - Nom1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Nom"
                  FieldName: ="pptst_nom"
                  FieldType: ="s"
                  Order: =1
            - Statut1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Statut"
                  FieldName: ="pptst_statut"
                  FieldType: ="l"
                  Order: =2
            - Date de début1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Date de début"
                  FieldName: ="pptst_datedebut"
                  FieldType: ="D"
                  Order: =3
            - Échéance1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Échéance"
                  FieldName: ="pptst_echeance"
                  FieldType: ="d"
                  Order: =4
            - Budget1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Budget"
                  FieldName: ="pptst_budget"
                  FieldType: ="$"
                  Order: =5
            - Priorité1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Priorité"
                  FieldName: ="pptst_priorite"
                  FieldType: ="n"
                  Order: =6
            - Notes1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Notes"
                  FieldName: ="pptst_notes"
                  FieldType: ="s"
                  Order: =7
            - Tags1:
                Control: TableDataField@1.5.0
                Variant: textualColumn
                IsLocked: true
                Properties:
                  FieldDisplayName: ="Tags"
                  FieldName: ="pptst_tags"
                  FieldType: ="*[Value:l]"
                  Order: =8
      - Attachments1:
          Control: ModernAttachments@1.4.0
          Properties:
            Visible: =vVue = "A"
            X: =16
            Y: =48
      - btnVuePetits:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vVue, "P")
            Text: ="Petits"
            Width: =88
            X: =16
            Y: =8
      - btnVueGalerie:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vVue, "G")
            Text: ="Galerie"
            Width: =88
            X: =112
            Y: =8
      - btnVueTable:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vVue, "T")
            Text: ="Table"
            Width: =88
            X: =208
            Y: =8
      - btnVuePJ:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vVue, "A")
            Text: ="PJ"
            Width: =88
            X: =304
            Y: =8
      - btnMulti:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vMulti, !Coalesce(vMulti, false))
            Size: =10
            Text: ="Multi " & Coalesce(vMulti, false)
            Width: =88
            X: =420
            Y: =8
      - btnCols:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vCols, Mod(Coalesce(vCols, 0) + 1, 3))
            Size: =10
            Text: ="Cols " & Coalesce(vCols, 0)
            Width: =88
            X: =516
            Y: =8
      - btnCpItems:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Copy(JSON(ModernCardGallerySample, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))
            Size: =10
            Text: ="C:Items"
            Width: =88
            X: =708
            Y: =8
      - btnCpSel:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Copy(JSON(CardGallery1.Selected, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))
            Size: =10
            Text: ="C:Sel"
            Width: =88
            X: =804
            Y: =8
      - btnCpSelItems:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Copy(JSON(CardGallery1.SelectedItems, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))
            Size: =10
            Text: ="C:SelIt"
            Width: =88
            X: =900
            Y: =8
      - btnCpTable:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Copy(JSON(Table1.Selected, JSONFormat.IgnoreBinaryData & JSONFormat.IgnoreUnsupportedTypes))
            Size: =10
            Text: ="C:Table"
            Width: =88
            X: =996
            Y: =8
      - CardGallery2:
          Control: ModernCardGallery@1.1.0
          Properties:
            Description: =ThisItem.'Fx libellé'
            HeaderImage: =ThisItem.Photo
            Image: =ThisItem.Photo
            Items: =Filter('Projets pp', StartsWith(Nom, vFiltre))
            LoadingStateText: =If(vTxt, "Test", "Chargement")
            Subtitle: =ThisItem.Courriel
            Title: =ThisItem.'Code (maker)'
            Visible: =vVue = "L"
            X: =16
            Y: =48
      - btnVueLoad:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vVue, "L")
            Size: =10
            Text: ="Load"
            Width: =88
            X: =16
            Y: =704
      - btnFiltre:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vFiltre, If(vFiltre = "rel_1", "rel_2", "rel_1"))
            Size: =10
            Text: ="F:" & vFiltre
            Width: =88
            X: =112
            Y: =704
      - btnRefresh:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Refresh('Projets pp')
            Size: =10
            Text: ="Refresh"
            Width: =88
            X: =208
            Y: =704
      - btnTxt:
          Control: Classic/Button@2.2.0
          Properties:
            Height: =32
            OnSelect: =Set(vTxt, !Coalesce(vTxt, false))
            Size: =10
            Text: ="Txt " & Coalesce(vTxt, false)
            Width: =88
            X: =304
            Y: =704
```

Sur `scrR6` (écran de départ), ajout du bouton de navigation `btnVersModernes` (`Classic/Button`, `OnSelect: =Navigate(scrModernes)`, X 16, Y 540, 163×40).

## État final

Aucune option de l'app ni de Studio n'a été changée. L'app est enregistrée et publiée (3ᵉ publication, 14:38:42), `scrModernes` est gardé. Émulation réseau et CPU du navigateur de relevé coupée.
