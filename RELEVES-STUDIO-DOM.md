# Rapport — relevés DOM

- Date : 2026-11-13
- App « Relevés » (gd-dev), player publié (`apps.powerapps.com/play/…`, iframe `runtime-app.powerplatform.com`) ; propriétés posées dans Studio par l'utilisateur puis publiées.
- Conditions : tablette 1366×768, fr-FR, thème classiques ; contrôles classiques passés en `DisplayMode.Edit` pour la passe. Échelle ≈ 0,7877 (1076/1366).
- **Navigation player** : le player restaure le dernier écran ; le hub **Screen8** (StartScreen) est atteint au refresh. Screen10 porte des boutons de nav (`Screen12_btn_1`, `Screen13_btn_2`, `Screen14_btn`, `Screen21_btn_3`, `Screen22_btn_6`, `Screen23_btn_4`, `Screen24_btn_5`, `Screen27_btn_7`, `Screen9_btn_8`, `Screen29_btn_9`, `Screen30_btn_10`) + boutons « Back » sur chaque écran cible. Le deep-link `screen=` est ignoré.
- Méthode : `.releves/dom.md` — JS dans la frame via `Target.attachToTarget` ; **molette trusted** pour scroller les galeries (le `scrollTop` programmatique désynchronise la virtualisation) ; **`Input.dispatchMouseEvent`** pour survol/appui ; coordonnées = centre du rect dans la frame.
- Chantier : `NOUVEAUX-RELEVES-DOM.md`. Livrable autonome ; les poses Studio sont faites (section « Fixtures prêtes »), il reste leurs relevés CDP et les gestes listés en fin de fichier.

## Lots relevés

1. Galeries hors champ (virtualisation) — ✅
2. ShowNavigation (verticale + horizontale), WrapCount — ✅ (pad>0 / step>1 / WrapCount horizontal : fixtures posées, à relever)
3. DataTable + ModernDataGrid — ✅ (NoDataText / AutoWidth faux / SelectMultiple faux : fixtures posées, à relever)
4. Classiques : géométrie — ✅
5. DropDown + DatePicker — ✅ ; ComboBox configuré, volet multi vu (géométrie à mesurer)
6. HtmlViewer + Icon — ✅ (sanitisation étendue / variantes d'icône : relevé visuel, DOM à confirmer)
7. AutoHeight (line-height) — ✅ ; formulaire « Aucun élément » : fixture posée, à relever ; FluidGrid focus : relevé (aucun changement visible) ; DataGrid avec données : relevé
8. Conteneurs (rayons, DropShadow Light) + survol/appui — ✅ survol de tous les composés ; autres DropShadow posés (box-shadow à lire) ; appui à relever
9. Lookup / Attachments / AddMedia — ✅

## Relevés


### Lot 1 — Galeries : lignes hors champ (virtualisation), écran Screen10

**Méthode / outillage (important pour la suite)**
- Lecture du DOM de la frame `runtime-app` via `Target.attachToTarget` : fiable.
- **`scrollTop` programmatique ne re-rend PAS** la galerie virtualisée : il déplace la position mais le DOM reste figé, et désynchronise l'état React (les lignes rendues ne suivent plus). À proscrire.
- **Molette trusted** (`Input.dispatchMouseEvent` type `mouseWheel` sur la frame attachée, au centre de la galerie) : pilote correctement le re-rendu. Les grands deltas ont de l'inertie/amplification ; lire `scrollTop` après coup plutôt que viser une position exacte.
- **Le scroll persiste au rechargement** du player et revient parfois **désynchronisé** (`scrollTop` mémorisé mais lignes du haut rendues) ; une molette le resynchronise.
- Échelle : écran 1366 → `getBoundingClientRect` en px écran ; facteur ≈ 0,7877 (1076/1366). Coordonnées molette = centre du rect de la galerie dans la frame.

**Géométrie (px locaux d'app)** — `scrollHeight = N×TemplateSize + (N+1)×TemplatePadding`, 1re ligne à `top=TemplatePadding`, pas = `TemplateSize+TemplatePadding`.

| Galerie | TemplateSize | TemplatePadding | Hauteur | N | scrollHeight | pas |
|---|---|---|---|---|---|---|
| `galA` | 280 | 5 | 400 | 50 | 14255 | 285 |
| `galB` | 140 | 5 | 200 | 50 | 7255 | 145 |

**Règle de virtualisation** — le player rend **toutes les lignes qui coupent la fenêtre visible, + 1 ligne au-dessus + 1 ligne en dessous**, borné à `[1, N]`. À la butée basse exacte (`scrollTop` max), une ligne au-dessus supplémentaire apparaît (artefact de bornage).

Points mesurés (`galB` sauf mention) ; « visibles » = lignes coupant `[scrollTop, scrollTop+Hauteur]` :

| scrollTop | rendues | visibles | dessus | dessous |
|---|---|---|---|---|
| 0 (`galB`) | 1–3 | 1–2 | 0 (borné) | 1 |
| 0 (`galA`) | 1–3 | 1–2 | 0 (borné) | 1 |
| 580 | 3–7 | 4–6 | 1 | 1 |
| 1755 | 12–15 | 13–14 | 1 | 1 |
| 2055 | 14–17 | 15–16 | 1 | 1 |
| 6555 | 45–48 | 46–47 | 1 | 1 |
| 7055 (max) | 47–50 | 49–50 | 2 | 0 (borné) |

- **Verdict vs note** (`galB` défilée ligne 5 rend 3–7 pour 5–6 visibles ; `galA` rend 3 pour 2) : ✅ confirmé. La note « 5 et 6 visibles » comptait la ligne 4 comme non visible (elle touche le bord haut à 580) ; le player la rend quand même (overscan dessus).
- ➕ La règle est « visibles + 1 dessus + 1 dessous » (pas un nombre fixe de lignes) : le nombre de lignes visibles varie (2 ou 3) selon l'alignement, car `Hauteur/pas` ≈ 1,38.
- ➕ `scrollHeight` = `N×TemplateSize + (N+1)×TemplatePadding` ; 1re ligne décalée de `TemplatePadding`.
- ⛔ Règle exacte au pixel près de l'artefact de butée basse non caractérisée (1 point).

**Autres galeries de l'écran (pour lots suivants)** : `galF` = flexible hauteurs variables (tops 4, 85, 207, 371…, `scrollHeight` 552) ; `galH` = horizontale (tops 0, pas de défilement vertical). Boutons fixture : `btnG40/50/10` (Items), `btnGClr` (vider), `btnLp` (LP), `btnCnt` (compter), lecteurs `lp0…lp25`.

---

---

### Lot 2 — Galeries : `ShowNavigation` / `NavigationStep` (Gallery1, Screen21)

**Navigation dans le player (méthode)** : le player restaure le dernier écran ; le hub **Screen8** (StartScreen) est atteint après un refresh. Screen10 porte désormais des boutons de nav ajoutés par l'utilisateur : `Screen12_btn_1`, `Screen13_btn_2`, `Screen14_btn`, `Screen21_btn_3`, `Screen22_btn_6`, `Screen23_btn_4`, `Screen24_btn_5`, `Screen27_btn_7`, `Screen9_btn_8`, `Screen29_btn_9`, `Screen30_btn_10`. Clic JS sur le `<button>` interne. Retour via le bouton « ← Screen10 » de chaque écran cible (ou refresh → hub).

**Fixture Gallery1** : TemplateSize 104, TemplatePadding 0, 3 items, Hauteur 185 (px locaux), `scrollHeight` 312, `NavigationStep` 1 (défaut), `ShowNavigation` vrai.

**Structure DOM** : `<button class="appmagic-gallery-navigation-button navigation-button next|prev">`, `tabindex=-1`, `aria-label` « Afficher les éléments suivants » / « …précédents ». L'icône est un pseudo-élément `::after` : glyphe **U+E0E4**, police **Symbols**, `font-size` 9pt (=12px), couleur `rgb(50,49,48)`.

**Géométrie / look** (px locaux) :

| Bouton | Taille | Position | Transform | Fond | Bordure |
|---|---|---|---|---|---|
| next | 69×39 | `bottom:0; left:50%` (centré bas) | `translateX(-50%) rotate(180deg)` | `rgb(237,235,233)` | 1px `rgb(96,94,92)` |
| prev | 69×39 | `top:0; left:50%` (centré haut) | `translateX(-50%)` (sans rotation) | idem | idem |

- `z-index` 5000, `position:absolute`, `margin:0`. Le glyphe de base pointe vers le haut ; « next » le tourne de 180° (vers le bas).

**Visibilité** : en haut → **next seul** ; en bas → **prev seul** ; au milieu → **les deux**. Le bouton absent est **retiré du DOM** (pas `display:none`).

**Défilement au clic** (`NavigationStep` 1, pad 0) — cible = frontière de ligne adjacente : `scrollTop = clamp((floor(scrollTop/TemplateSize) ± step) × TemplateSize, 0, max)`.

| Clic | scrollTop avant → après |
|---|---|
| next | 0 → 104 |
| next | 104 → 127 (butée = 312−185) |
| prev | 127 → **0** (127 est dans la ligne 1 → ligne 0) |
| prev | 104 → 0 |

- ➕ Le pas n'est pas « scrollTop ± TemplateSize » : prev depuis une position non alignée (127) saute à la frontière de ligne **en dessous** (0), pas à 23. Modèle `floor(scrollTop/TemplateSize)` confirmé sur 5 points.
- ✅ Sur pad 0 : défilement = `TemplateSize × NavigationStep` (104).
- ⛔ `TemplatePadding` > 0 (TemplateSize×step vs (TemplateSize+pad)×step), `NavigationStep` > 1, et galerie **horizontale** : exigent de poser la propriété dans Studio (non mesuré ici).

---

---

### Lot 3 — Tables de données (Screen14 : `dtA` DataTable, `mdg` ModernDataGrid)

#### `dtA` — `DataTable` (largeur 600, 30 lignes, 3 colonnes N/Texte/Date, `AutoWidth` vrai)

Structure DOM : `appmagic-dataTableV2` → `dyn-grid` avec `dyn-gridHeaderScrollRegion` (en-tête, `<table role=grid><thead>`) + `dyn-gridScrollRegion` (corps, `<table><tbody>`).

**Géométrie (px locaux)** :

| Élément | Mesure | Hypothèse runtime | Verdict |
|---|---|---|---|
| Ligne d'en-tête (`th`) | **42** (région 43) | 40 | ❌ |
| Ligne de données (`tr.dyn-row`) | **36** | 40 | ❌ |
| Cellule (`td.dyn-column`) padding | 1px | — | ➕ |
| Texte : marge horizontale | `span.dyn-static-text` padding **0 4px** (4 g + 4 d) | 8 | ✅ (8 total) |
| Alignement vertical texte | **centré** (line-height 32px dans ligne 36 ; centre texte ≈ 17,5 vs 18) | — | ➕ |
| Police données | `Size` 13 → font-size 17,33px, line-height 32px | — | ➕ |
| En-tête interne | padding 0 4px 0 0, line-height 23,6px, font-size 17,3px | — | ➕ |

**Largeur des colonnes** : en-tête **198 / 198 / 204** (N, Texte, Date) — somme 600. Les 2 premières à `Width` (198), la **dernière absorbe le reste** (600−198−198=204). Corps : cellules 198/198/198, largeur corps 594 (gouttière de scrollbar ~6px), d'où un décalage de 6px sur la dernière colonne entre en-tête et corps.
- ✅ confirme « dernière (Date) rendue à 204 » ; ➕ la dernière colonne = complément à la largeur de la table (`AutoWidth` vrai).
- ⛔ À refaire avec table 900 + `AutoWidth` faux (pose Studio) pour isoler l'effet.

**Virtualisation** : **les 30 lignes sont toutes dans le DOM** (`tr.dyn-row` = 30, `scrollHeight` 1080 = 30×36). ✅ comme le runtime (pas de virtualisation).

- ⛔ `NoDataText` (look/position quand `Items` vide) : exige de vider `Items` (Studio), non relevé.

#### `mdg` — `ModernDataGrid` (Fluent UI `fui-DataGrid`, largeur 700, 8 lignes, colonnes N/Texte/Date)

**Géométrie (px locaux)** :

| Élément | Mesure | Hypothèse runtime | Verdict |
|---|---|---|---|
| Ligne d'en-tête | **33** (cellules 32) | 44 | ❌ |
| Ligne de données | **45** (cellules 44 + 1) | 44 (Fluent moyen) | ❌ (45) |
| Colonne sélecteur (cases) | 44 | — | ➕ |
| Colonnes de données | 150 chacune | — | ➕ |
| Marge horizontale cellule | padding **0 8px** (8 g/d) | 8 | ✅ |
| Police | Segoe UI / Open Sans, **14px**, `rgb(36,36,36)` ; en-tête weight 600 | — | ➕ |

**Cases** : `fui-Checkbox` (input type=checkbox) 32×32, indicateur `fui-Checkbox__indicator` **16×16, border-radius 2px** (carrée à coins adoucis, **pas ronde**), bordure 1px `rgb(97,97,97)`. `SelectMultiple` vrai ici (checkbox).
- ⛔ « cases rondes quand `SelectMultiple` faux » : exige `SelectMultiple` faux (Studio), non relevé.

**Ordre des colonnes** : rendu **Date, Texte, N** = inverse de l'ordre YAML (N, Texte, Date). ✅ confirme le relevé Studio (lot 6).

**Virtualisation** : 8 lignes de données toutes dans le DOM (`aria-rowindex` 2–9).

- ⛔ Fond des lignes cochées (jaune ?) et survol : relevés interactifs à faire (lot 8) ; ligne normale = fond transparent.

---

---

### Lot 4 — Classiques : géométrie (Screen12, fixture `screen12.yaml`)

**État observé** : plusieurs contrôles rendent en **gris disabled** (`rgba(119,119,119,0.5)` / `rgb(109,109,109)`, classes CSS `disabled`) : `cTG`, `cRD`, `cSL`, `cRT`, `cAR`, `cLB`. `cCB` et `cCI` rendent en couleurs normales. Les couleurs ci-dessous sont donc l'état disabled pour ces contrôles ; la géométrie est indépendante de l'état. ⚠️ couleurs normal/hover/pressed à re-relever si la fixture est bien en `DisplayMode.Disabled` (lot 8).

Valeurs fixture (labels `lc0…lc12`) : DD 328×40 sz13 ; CB 150×50 CheckboxSize40 ; TG 92×28 ShowLabel ; RD 160×100 RadioSize40 vertical ; SL 320×40 horizontal ShowValue ; DP 328×40 ; CMB 328×40 ; RT 200×40 Max5 Def3 ; LB 328×135 SelectMultiple ; TM 160×40 Duration60000 ; HT 200×40 ; CI 100×100 ; AR 50×50.

#### `Classic/CheckBox` (`cCB`)
- Structure : `LABEL.checkbox-label` > `INPUT.appmagic-checkbox` (pleine taille) + `DIV.appmagic-checkbox-placeholder` (**28×28**) + `DIV.appmagic-checkbox-label` (libellé).
- Case = **SVG** `viewBox 0 0 36 36`, `rect` x4 y4 **28×28, stroke-width 2** (bordure 2px ✅), fill `CheckboxBackgroundFill` (blanc), stroke `CheckboxBorderColor` (`#796618`).
- Coche = **`polygon.checkmark`** 6 points (`16.1 25.5 10 19.4 12.1 17.3 15.8 21 23.6 10.5 26 12.3`), fill `CheckmarkFill`, **opacity 0/1 selon Value**.
- Case rendue ≈ **24,9px** pour `CheckboxSize` 40 (SVG `0.8em`, viewBox 36). Placeholder à (4,11) ; libellé à x=36 (≈4px après la case).

#### `Classic/Toggle` (`cTG`, Width 92, Height 28, ShowLabel)
- `appmagic-toggleSwitch-label.right` : **40×28** (libellé **40px fixe** ✅), texte FalseText/TrueText.
- Piste `appmagic-toggleSwitch` : **52×28**, border-radius **14** (= hauteur/2, pilule). 92 = 40 (libellé) + 52 (piste) → piste = `Width − 40`.
- Poignée `appmagic-toggleSwitch-handle` : **20×20**, radius ~10 (cercle), **marge 4px** ((28−20)/2).
- Piste off : `rgb(186,186,186)` ; poignée `rgb(70,68,64)` (état disabled relevé).
- ✅ `TextPosition` Gauche, `BorderThickness` 4 et rendu disabled : fixtures `xtgL`, `xtgB`, `xtgD` (Screen35), relevés visuels dans « Gestes relevés ».

#### `Classic/Radio` (`cRD`, RadioSize 40, vertical, 3 options)
- Chaque option `appmagic-radio-control` 145×40 ; `LABEL.radio-label` > INPUT + `DIV.appmagic-radio-placeholder` (**32×32** = 0,8×RadioSize) + libellé.
- Pastille = SVG `viewBox 36`, **`circle` cx18 cy18 r16, stroke-width 2** (bordure 2px ✅), fill `RadioBackgroundFill` (blanc), stroke `RadioBorderColor`.
- Point choisi = **`circle.innerRadioCircle` r8** (= moitié du r16), fill `RadioSelectionFill`.
- Vertical : pas = 40px par option (= RadioSize). SVG à (4,4) dans le label.
- ⛔ `Layout` horizontal (écart entre options), `Align`, espacement pastille-libellé exact : à compléter.

#### `Circle` / `Arrow` (`cCI` 100×100, `cAR` 50×50)
- SVG `viewBox = "0 0 Width Height"`, `preserveAspectRatio = "xMidYMid meet"` si `PreserveAspectRatio` vrai, sinon `"none"` (→ étirement dans boîte non carrée). ✅
- Bordure = **ellipse séparée**, `stroke-width` = `BorderThickness` (Circle 0 ici ; Arrow **2,25**), stroke = `BorderColor`. Le trait est en px locaux (viewBox = taille), pas mis à l'échelle proportionnellement.
- `Circle` = 2 ellipses (remplissage + bordure), rx=ry=W/2.
- **`Arrow` = ellipse (cercle) + `polygon` (flèche)** → bien « flèche dans un cercle cerclé » ; le DOM n'a pas qu'un polygone (contrairement à un relevé antérieur). Points flèche (50×50) : `13.75,22.75 28.15,22.75 21.4,16 28.15,16 38.5,25 28.15,34 21.4,34 28.15,27.25 13.75,27.25`.

#### `Classic/Slider` (`cSL`, 320×40, horizontal, ShowValue, Value 50)
- Rail : `near-rail` + `far-rail`, **hauteur 3px**, largeur = Value% (160/160 ici). Couleur `rgb(154,143,127)` (disabled).
- Poignée `appmagic-slider-handle` : **24×24**, radius 12 (cercle), fond blanc.
- ⛔ `ShowValue` : **aucun texte de valeur statique** dans le DOM (bulle au survol/drag ?) ; `HandleSize` 42→?, `Layout` vertical, hover/pressed : à compléter (interaction).

#### `Timer` (`cTM`, 160×40)
- `appmagic-borderfill-container` 162×42, **border-radius 10**, fond `rgb(244,244,244)`, bordure 1px.
- `BUTTON.timer-button` 160×40 (texte `00:00:00`), + `elapsed-time-message` (1×1, caché) et texte accessible « Sélectionnez ».
- ⛔ Rendu du texte pendant le décompte / maj chaque seconde : à relever en interaction.

#### `Rating` (`cRT`, 200×40, Max 5, Value 3)
- 5 × `appmagic-rating-star` **40×40** (= Hauteur ✅), classe `hasFill` si Value ≥ rang.
- Étoile = 2 spans glyphe **police Symbols** : pleine **U+E1CF**, vide **U+E1CE**, `font-size` **34px** ; `hasFill` bascule l'affichage filled/empty. + `input type=radio` par étoile.
- Couleur `rgb(109,109,109)` (disabled). ⛔ couleur étoile vide en état normal (contour seul ?) : à confirmer.

#### `ListBox` (`cLB`, 328×135, SelectMultiple)
- Bordure normale **1px** (borderfill 330×137) ; fond `rgb(242,242,242)`.
- Lignes `appmagic-listboxListItem` : **hauteur 41px**, **padding 10px**, pleine largeur 328.
- ⛔ Bordure au focus (4 ?), fond de la ligne choisie (`SelectionFill` vs souris dessus) : à relever en interaction (lot 8).

---

---

### Lot 2b — Galeries : `WrapCount` (Screen10, `galA` wrap 2, `galA_1` wrap 3, verticales)

Fixture : `galA` Width 300, TemplateSize 280, pad 5, 50 items, `WrapCount` 2 ; `galA_1` (dupliquée, redimensionnée) TemplateSize 223, `WrapCount` 3.

**Disposition** : `WrapCount` N → **N colonnes**, remplissage **gauche→droite puis ligne suivante** (row-major). Confirmé par les numéros : wrap2 → Élément 1 (l1,c1), 2 (l1,c2), 3 (l2,c1), 4 (l2,c2)… ; wrap3 → 1,2,3 en ligne 1, 4,5,6 en ligne 2.
- ❌ pas « haut→bas puis colonne suivante ».

**Géométrie (px locaux)** :

| Galerie | WrapCount | largeur item (fenêtre) | pas de colonne | pas de ligne | scrollHeight |
|---|---|---|---|---|---|
| galA | 2 | 142,5 | 147,5 | 285 | 7130 |
| galA_1 | 3 | 93,3 | 98,3 | 228 | 3881 |

- Largeur d'item ≈ **largeur utile / WrapCount** (clientWidth 285 = Width 300 − scrollbar 15). Les items sont **comprimés** pour tenir dans N colonnes (`width:100%` de la fenêtre, fenêtre = largeur/N).
- Pas de colonne = largeur item + `TemplatePadding` (5).
- **`TemplateSize` reste la hauteur de ligne** (280 / 223), inchangée par WrapCount ; pas de ligne = TemplateSize + pad.
- **Défilement vertical par lignes** : `scrollHeight = ceil(Nitems/WrapCount) × (TemplateSize+pad) + pad`. Vérifié : wrap2 → ceil(50/2)=25 ×285 +5 = 7130 ✅ ; wrap3 → ceil(50/3)=17 ×228 +5 = 3881 ✅.
- Fenêtre d'items : `width = largeur/N`, `margin-left 5px` (TemplatePadding), items en `position:absolute` avec `left = col × pas`.
- ⛔ `WrapCount` sur galerie **horizontale** (N lignes ?), `VisibleIndex`/`AllItemsCount` en wrap : non posé par l'utilisateur (vertical seulement), non relevé.

---

---

### Lot 2c — `ShowNavigation` sur galerie **horizontale** (Gallery2, Screen21)

Fixture : `Gallery2` horizontale, 3 items, TemplateSize 159 (largeur), pad 0, `scrollWidth` 477, `clientWidth` 362, `ShowNavigation` vrai.

**Boutons** (même look que la verticale : 69×39, fond `rgb(237,235,233)`, bordure 1px `rgb(96,94,92)`, glyphe U+E0E4 Symbols 9pt, z-index 5000) :

| Bouton | Position | Transform |
|---|---|---|
| next | `right:0; top:50%` (centré à droite) | `translateY(-50%) rotate(90deg)` (pointe à droite) |
| prev | `left:0; top:50%` (centré à gauche) | `translateY(-50%) rotate(270deg)` (pointe à gauche) |

- ✅ boutons « suivants/précédents » à **droite/gauche** (pas haut/bas).
- Visibilité : début → next seul ; fin → prev seul ; milieu → les deux ; bouton absent retiré du DOM (identique à la verticale).
- Défilement : même modèle `floor(scrollLeft/TemplateSize) ± step` × TemplateSize, borné. Séquence : prev 115→0 ; next 0→115 (159 borné à 477−362=115) ; next absent en butée ; prev 115→0.

---

---

### Lot 5 — Listes déroulantes et sélecteur de date (Screen12)

#### `Classic/DropDown` (`cDD`, 328×40, Items a/b/c)
- **Fermé** : bordure **2px** `rgb(61,52,19)` ; fond blanc ; texte choisi à gauche ; **chevron = boîte 34×40** (`ChevronWidth` × hauteur), fond `#796618`, glyphe = **polygone blanc** (points `18,24.5 7,13.6 9.1,11.5 18,20.3 26.9,11.5 29,13.6`, viewBox 36). ❌ pas un carré de la hauteur (34≠40).
- **Volet** (`appmagic-dropdownFlyout`, portalé `drop-content`, attaché **en bas**) : largeur = contrôle (328), bordure 0, pas d'ombre.
  - **Ligne** : `appmagic-dropdownListItem` **43px** de haut, padding 10px, largeur 324.
  - **Hauteur max avant défilement : `max-height 400px`** (liste `overflow:auto`).
  - Item choisi : fond `SelectionFill` `#796618`, texte blanc ; autres fond blanc texte noir.
- **Clavier** : `role=listbox` sur la liste ; **`aria-activedescendant`** sur le conteneur dropdown (pointe vers l'item actif, ex. `…Flyout…_0`). ✅
- ⛔ Volet dépassant le bas de l'écran (bascule vers le haut ?) : le mécanisme est `drop-abutted` (attach top/bottom), non testé en bord d'écran ; texte long (rogné ?) : non posé.

#### `Classic/DatePicker` (`cDP`, 328×40, SelectedDate 13/11/2026, Format shortdate, IsEditable false)
- **Icône** : boîte **34×40**, fond `#796618`, glyphe calendrier SVG blanc (viewBox `-13 -12 52 48`). **Nom accessible complet : « 13/11/2026. Ouvrir le calendrier pour sélectionner une date »** ✅ (non tronqué).
- **Calendrier = Pikaday** (`pika-lendar`, 350 de large) :
  - `topHeader` (158) : date choisie en grand — semaine (32) / mois (34) / jour (64) / année (29).
  - `pika-title` (69) : **selects mois** (12 options) et **année** (1970…), boutons `pika-prev`/`pika-next` (40×55).
  - **Grille `pika-table`** : en-têtes jours **50×60** (dim/lun/mar/mer/jeu/ven/sam, `abbr title`=nom complet), cellules jour **50×42**. **Semaine commence dimanche.**
  - **Pas de jours des mois voisins** : cellules de bordure **`is-empty`** (vides), pas les jours du mois précédent/suivant. ➕
  - **Jour courant/choisi** : `is-today is-selected`, fond `#796618`, texte blanc ; aria « Fri Nov 13 2026. Sélectionné. ».
  - ➕ **aria-labels des jours en anglais** (« Sun Nov 01 2026 ») alors que l'UI est fr-FR.
  - `footer` (60) : boutons **OK** (54×60) / **Annuler** (102×60).
  - Nombre de lignes de jours variable selon le mois (5 ici ; cf. relevé Studio lot 8 : 4/5/6).

#### `Classic/ComboBox` (`cCMB`, 328×40)
- Champ : `react-combobox-view`, fond blanc, zone recherche `filterWrapper` 294×24, **chevron boîte 34×40** fond `#796618` (identique DropDown). Texte accessible « Ouvrez la fenêtre… ».
- ⚠️ `cCMB` sans `DisplayFields`/`SearchFields` → **volet vide** (cf. rapport Studio lot 7). Pastilles (débordement, géométrie, ×) et hauteur du volet : à relever sur un ComboBox configuré + multi-sélection (`cCMB_1` ?), non fait.

---

---

### Lot 6 — `HtmlViewer` et `Classic/Icon`

#### `HtmlViewer` (`cHT`, Screen12, 200×40, Size 13)
Fixture `HtmlText` : `<p>par <b>gras</b> <i>it</i> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='…png' width='40'>`.

**Sanitisation** (HTML rendu dans `.appmagic-htmlviewer-content`) :
- **`<script>` retiré** ✅.
- **`style` inline CONSERVÉ** ➕ : le `<div style='color:red;font-size:30px'>` est rendu tel quel (contrairement à l'hypothèse « style retiré »).
- `p`, `b`, `i`, `a`, `div`, `img` conservés ; `img` garde `src` et `width`.
- **`<a>` : ni `target` ni `rel` ajoutés** (l'ouverture en nouvel onglet est gérée en JS, pas par attribut).
- Contenu enveloppé dans un div portant **`font-size:13pt; font-family:Segoe UI…; color:rgb(0,0,0)`** = **`Size`/`Font`/`Color` du contrôle hérités par le contenu** ✅.
- `AutoHeight` faux ici → `.appmagic-htmlviewer-div` `overflow-y:auto` (si vrai → `hidden`, cf. lot 7).
- ⛔ `iframe`, `object`, `on*`, `javascript:` (href/src) : non testés (fixture à compléter).

#### `Classic/Icon` (Screen13, 180 icônes 64×64, une par valeur de l'énum `Icon`)
- Dessin = **SVG** (`path`/`polygon`), `viewBox` = taille native de l'icône (24×24 ou 32×32 selon l'icône), **mis à l'échelle à Width×Height** (64×64).
- **`fill` = `Color`** (`rgb(76,64,21)` par défaut). **Toutes les formes suivent `Color`**, y compris les icônes multi-formes (icAddDocument 2, icAddToCalendar 3, icCamera 3 → fill uniforme, pas de forme blanche préservée). ✅
- **`Fill` (fond) transparent** par défaut.
- **Pas d'`aria-label`/`role` par défaut** (`AccessibleLabel` non posé).
- ⛔ `Rotation`, boîte non carrée (centrage/échelle du plus petit côté), `PaddingLeft`/`Top`, `DisplayMode` View/Disabled (grisage) : exigent des propriétés spécifiques (fixture 64×64 défaut), non relevé.

---

---

### Lot 7a — Hauteur automatique : `line-height` (Screen23)

Lecteurs : mt/ ml 1/2/4 lignes = 31/52/94 (Size défaut) et 38/66/122 (Size 20) ; hv = 35/58/104 et 48/84/156. (Heights = relevé Studio lot 2, confirmés au player.)

**Nœud de texte et `line-height` dans le DOM** :

| Contrôle | Nœud texte | font-size | line-height | Hauteur rendue |
|---|---|---|---|---|
| `ModernText` (mt1) | `<pre>` | 15px | **21px** | n×21 + 10 |
| `ModernText` Size 20 (mt1b) | `<pre>` | 20px | **28px** | n×28 + 10 |
| `ModernLink` (ml1) | `<a>` | 15px | **21px** | n×21 + 10 |
| `HtmlViewer` (hv1) | `<div>` | 17,33px (Size 13) | **normal** (~23px) | n×23 + 12 |
| `HtmlViewer` Size 20 (hv1b) | `<div>` | 26,67px | **normal** (~36px) | n×36 + 12 |

- ✅ **Hypothèse « 1,4 × Size » confirmée pour `ModernText` et `ModernLink`** : line-height = 1,4 × font-size (15→21, 20→28). Hauteur AutoHeight = `n lignes × line-height + 10` (padding fixe 10).
- ➕ **`HtmlViewer` : `line-height: normal`** (non forcé) → dépend de la police (Segoe UI ≈ 1,33 × font-size : 17,33→~23, 26,67→~36). Hauteur = `n × line-height + 12`. Pas de ratio 1,4.
- Police : Segoe UI / Open Sans. `ModernText` rend un `<pre>` (préserve les `\n`), `ModernLink` un `<a>`.

---

---

### Lot 7b — Formulaire « Aucun élément », `FluidGrid`, `DataGrid`

#### Formulaire « Aucun élément à afficher » (Screen24, `FxF`)
- ⛔ **Non déclenchable au player** : le formulaire a `Item=gI` ; les boutons (`Init/New/Edit/View/Submit/Reset`) ne vident pas l'Item. Le message exige **mode Edit + `Item` blank**. À poser dans Studio (bouton `Set(gI,Blank())` + `EditForm`, ou `Item: =Blank()`), puis relever police/couleur/position.

#### `FluidGrid` (`fg`, Screen27, 400×150)
- Structure : `appmagic-borderfill-container` (**bordure 2px noire** `rgb(0,0,0)` ✅) → `appmagic-fluidGrid` → `scrollContainer`. **Pas de rôle ARIA**.
- Cartes (`fgA`, `fgB`, `DataCard1`) dans le scrollContainer.
- ⛔ `FocusedBorderThickness` 4, `EnableChildFocus` (survol/focus enfants) : exigent un test de focus, non relevé.

#### `DataGrid` (`dg`, Screen27, 400×150, déprécié « mise hors service »)
- Structure : `powerapps-dataGrid` → `appmagic-dataGrid-Content-Holder` → **`dyn-grid`** (même famille que le DataTable : `dyn-pull-to-refresh`, `dyn-container`). **Pas de rôle ARIA**, pas d'en-tête `Heading*` rendu ici (colonnes non chargées au player).
- Gabarits de messages (cachés `display:none` car la grille a un contenu) : **« Cette table n'est connectée à aucunes données »** et **« Aucun élément à afficher »** — `font-size` 24px, `text-align:center`, couleur = propriété `Color`, police = `Font`.
- ⛔ `HoverFill`/`HoverColor`, en-têtes/lignes avec données : exigent une source chargée + survol, non relevé.

---

---

### Lot 9 — `Lookup`, `Attachments`, `AddMedia` au player (Screen22)

**`Size` par défaut confirmés au player** (lecteur `lS`) : `dp=14 cmb=13 tg=13 lb=13 tm=13 dg=13 lk=13 at=13 am=11` ✅ (identique au relevé Studio lot 1).

#### `Lookup` (`cLK`, 328×40)
- Rendu **comme un DropDown** : `appmagic-lookup` → `dropdown_siena…`, fond blanc, **bordure 2px** `rgb(61,52,19)`. Hauteur défaut **40**.
- ⛔ Look/geste d'une liste non vide (source de données) : non chargé au player, non relevé.

#### `Attachments` (`cAT`, 330×300)
- Hauteur défaut **300**, **bordure 2px** `rgb(61,52,19)`, fond blanc.
- Sans pièce : **message puis lien** —
  - « **Il n'y a aucun fichier joint.** » à (12, 8), noir, 17,33px (Size 13).
  - « **Joindre un fichier** » à (24, 54) (dessous, légèrement indenté), noir, 17,33px. **Span cliquable** (pas de `<a>`/`<button>`).
- ⛔ Look des lignes avec pièces, survol : exigent des pièces jointes, non relevé.

#### `AddMedia` (`cAM`, 328×246)
- Hauteur défaut **246**, bordure 0 (style `0px solid`).
- `appmagic-button.addmedia-no-media` ; label « **Appuyer ou cliquer pour ajouter une image** » (315×30) **parfaitement centré** dans le cadre (offset centre 0,0), noir, 14,67px (Size 11), `text-align:center`. ✅
- Variante `addmedia-has-media` (« Modifier l'image ») cachée + `input.hidden-mask-file-input` (pleine taille).

---

---

### Lot 8a — Conteneurs : rayons et `DropShadow` (Screen9)

- **`GroupContainer` : `border-radius` 4px** (`.appmagic-borderfill-container`), bordure 0. Relevé sur `cH`, `cV`, `Container1…4`, `gGrid`, `gGrid2` (tous 4px). ✅ (« rayons » non relevés jusque-là.)
- **`DropShadow` Light** = `box-shadow: rgba(0,0,0,0.14) 0px 1px 2px 0px, rgba(0,0,0,0.12) 0px 0px 2px 0px`. ✅ confirme la valeur Light.
- ⛔ **Semilight / Regular / Semibold / Bold / ExtraBold** : tous les conteneurs de l'écran sont actuellement en **Light** (même box-shadow). Il faut poser chaque niveau dans Studio sur des conteneurs distincts pour relever leur box-shadow.
- ⛔ `EnableChildFocus` (survol/focus des enfants) : test d'interaction non fait.

---

---

### Lot 8b — Survol / appui (événements souris trusted CDP, contrôles en Edit)

Méthode : `Input.dispatchMouseEvent` (mouseMoved / mousePressed / mouseReleased) sur la frame, lecture des couleurs computed à chaque état. Helper fiable (vérifié sur le DropDown).

| Contrôle | Élément | Normal | Survol | Appui | Après relâche+sortie |
|---|---|---|---|---|---|
| `Classic/Button` (btnG40) | fond + bordure | `rgb(121,102,24)` | **`rgb(106,89,23)`** (HoverFill) | **`rgb(61,52,19)`** (PressedFill) | normal |
| `Classic/DropDown` (cDD) | bordure | `rgb(61,52,19)` | **`rgb(90,82,54)`** (HoverBorderColor) | idem survol | normal |
| `Classic/Slider` (cSL) | bordure poignée | `rgb(121,102,24)` | **`rgb(141,124,58)`** (HoverBorderColor) | idem survol | normal |
| `Label` (lc0) | texte + fond | `rgb(36,36,36)` / transparent | **inchangé** | inchangé | inchangé |
| `Classic/CheckBox` (cCB) | case SVG fill/stroke | blanc / `rgb(121,102,24)` | inchangé | inchangé | inchangé |
| `Classic/Toggle` (cTG) | poignée fond | blanc | inchangé | inchangé | inchangé |

- ✅ **`Label` : le player ne le change PAS au survol** (répond à la question du catalogue).
- ✅ **Button : le survol change le FOND (`HoverFill`), l'appui `PressedFill`** ; le fond et la bordure suivent. (HoverColor = texte : non isolé, à confirmer sur l'élément texte.)
- ✅ DropDown / Slider : le survol colore la **bordure** (`HoverBorderColor`), pas le fond.
- ➕ **La couleur d'appui ne persiste pas** après relâche + sortie du pointeur (retour à la normale).
- ⛔ CheckBox/Toggle : aucun changement visible dans cette fixture (HoverFill=Fill par défaut ?) — à re-relever avec des propriétés Hover distinctes.
- ⛔ Appui maintenu + pointeur sortant (sans relâcher), toucher, clavier (Espace), durée de transition, DropDown ouvert (survol persistant ?), autres composés (Radio, ComboBox, ListBox, Icon, Image, formes) : non relevés.

---

## Fixtures prêtes (2026-11-13)

Posées dans l'app « Relevés » et publiées. Accès : hub Screen8 → `Screen33_btn`, `Screen34_btn`, `Screen35_btn`, `Screen36_btn` (chaque écran a un « Back »). Les contrôles de l'écran 24 (`xBlankItem`) et du hub sont les seuls ajouts sur des écrans existants. « À relever » = mesure CDP restante ; les relevés visuels sont dans « Gestes relevés ».

| Écran | Contrôle | Fixture | État / relève |
|---|---|---|---|
| Screen33 | `xgWH` | Horizontale, `WrapCount` 2, 20 items, `TemplateSize` 120, pad 5, 400×300 | à relever : N lignes ? sens de remplissage, défilement |
| Screen33 | `xgHW3` | Horizontale, `WrapCount` 3, 24 items, taille 100, pad 0, 400×180 | à relever : idem avec 3 |
| Screen33 | `xgPad` | Verticale, `ShowNavigation`, pad 10, step 1, 8 items, taille 100, 250×185 | à relever : pas de scroll `TemplateSize×step` ou `(TemplateSize+pad)×step` |
| Screen33 | `xgStep` | Verticale, pad 0, step 2, 12 items, taille 60 | à relever : lignes sautées |
| Screen33 | `xgPS` | Verticale, pad 10, step 2, 12 items, taille 60 | à relever : idem avec pad |
| Screen33 | `xgHN` | Horizontale, nav, pad 10, step 2, 10 items, taille 100, 400×120 | à relever : idem en horizontal |
| Screen33 | `xgFL` | `SocialFeed` flexible, 50 items, hauteurs variées (`AutoHeight`), 320×400 | à relever : hauteur des lignes non rendues, ancrage du scroll |
| Screen33 | `xgVH` | Variante `VariableHeight`, 50 items, hauteurs variées, 320×400 | à relever : le player rend-il la hauteur variable ? |
| Screen34 | `xdtE` | `DataTable` avec `Items` vide, 600×200 | à relever : look/position du `NoDataText` par défaut |
| Screen34 | `xdtW` | `DataTable` 900 de large, colonnes `AutoWidth` faux (100 / 300 / 200) | à relever : largeur de chaque colonne |
| Screen34 | `xmdgS` | `ModernDataGrid`, `SelectMultiple` faux, 8 lignes | à relever : cases rondes ? |
| Screen24 | `xBlankItem` | Bouton `Set(gI, Blank()); EditForm(FxF)` | à relever : « Aucun élément à afficher » (police, couleur, position) |
| Screen35 | `xcmM` | ComboBox multi (`DisplayFields`/`SearchFields` = Value), 5 éléments choisis sur 7, 250 de large | vu : volet et pastilles ; à relever : géométrie pastille/×, liste restée vide (à revoir) |
| Screen35 | `xcmS` | ComboBox simple configuré | à relever : volet ouvert |
| Screen35 | `xcCB`, `xcTG` | CheckBox et Toggle, Hover/Pressed distincts | survol ✅ ; appui à relever |
| Screen35 | `xcBT` | Bouton `HoverColor` rouge, `PressedColor` bleu, fonds identiques au normal | survol ✅ ; appui à relever |
| Screen35 | `xcRH` | Radio `Layout.Horizontal` | vu ✅ ; espacement exact à mesurer |
| Screen35 | `xcSV`, `xcSH` | Slider vertical et horizontal, `HandleSize` 42 (`xcSH` : `ShowValue`) | bulle de valeur ✅ ; taille de poignée à mesurer |
| Screen35 | `xicR`, `xicN`, `xicP`, `xicD`, `xicV`, `xicA` | Icône `ArrowRight` fond vert clair : `Rotation` 45, boîte 120×40, `PaddingLeft` 20 / `PaddingTop` 10, `Disabled`, `View`, `AccessibleLabel` | vu ✅ ; couleur de grisage, centrage et aria-label à lire en CDP |
| Screen35 | `xhtm` | `HtmlViewer` avec `on*`, `iframe`, `object`, `embed`, `javascript:`, `form`, `svg`, `style`, `link`, `button`, `h1`, `table` | vu ✅ ; attributs conservés à confirmer dans le DOM |
| Screen35 | `xshL`, `xshS`, `xshR`, `xshM`, `xshB`, `xshX`, `xshL2` | Conteneurs blancs 120×80 : `DropShadow` None, Semilight, Regular, Semibold, Bold, ExtraBold, Light | vu ✅ ; `box-shadow` à lire en CDP |
| Screen36 | `xrdH`, `xlbH`, `xImgH`, `xrcH`, `xciH`, `xicH` | Radio, ListBox, Image (bordure 4), Rectangle, Circle, Icône avec Hover/Pressed distincts (survol jaune, `HoverColor` magenta, `HoverBorderColor` vert ; appui rouge, `PressedColor` cyan, `PressedBorderColor` bleu) | survol ✅ ; appui à relever |
| Screen36 | `xdg` | `DataGrid` avec `Items` (collection locale), colonne `n` ajoutée dans Studio (« Champs ») | à relever : en-tête, lignes (le YAML ne crée pas les colonnes) |
| Screen35 | `xtgL`, `xtgB`, `xtgD`, `xtgDT` | Toggle : `TextPosition` Gauche ; `BorderThickness` 4 ; `Disabled` ; `Disabled` + `Default` vrai | vu ✅ ; couleurs et épaisseurs exactes à lire en CDP |

Gestes restants (CDP) : appui maintenu (l'outil Chrome n'envoie pas de `mousedown` isolé), toucher, clavier (Espace), durée de transition, DropDown ouvert, focus de `ListBox`.

## Gestes relevés (player, 2026-11-13)

Relevés visuels (captures zoomées, survol réel de la souris) sur les fixtures ci-dessus, **pas de valeurs CSS calculées** : la frame du player est cross-origin pour l'outil Chrome. Les couleurs identifient la propriété appliquée (valeurs posées en fixture).

| Contrôle | Au survol | Verdict |
|---|---|---|
| `Classic/CheckBox` (`xcCB`) | Fond jaune (`HoverFill`) sur **tout le contrôle, libellé compris** ; libellé magenta (`HoverColor`) ; bordure de la case verte (`HoverBorderColor`) | ✅ répond au « quelle partie colore » |
| `Classic/Toggle` (`xcTG`) | Off : la **piste** passe en rouge (`FalseHoverFill`), poignée blanche. On : piste bleue (`TrueHoverFill`), cadre vert (`HoverBorderColor`) autour du contrôle (libellé compris) | ✅ ; cadre vert absent en off dans nos captures (à confirmer) |
| `Classic/Button` (`xcBT`) | **Texte** rouge (`HoverColor`), fond inchangé (`HoverFill` = fond normal) | ✅ `HoverColor` colore le texte |
| `Classic/Slider` (`xcSH`, `ShowValue`) | Bulle sombre sous la poignée avec la valeur (« 50 ») | ✅ répond à `ShowValue` |
| `Classic/Radio` (`xrdH`) | Seule l'option survolée est remplie en jaune, de la pastille exclue au bout du libellé ; pas de fond sur le contrôle entier | ✅ |
| `ListBox` (`xlbH`) | Ligne survolée jaune pleine largeur, texte magenta ; **bordure de tout le ListBox verte** | ✅ |
| `Image` (`xImgH`) | Fond jaune derrière l'image transparente ; bordure verte | ✅ |
| `Rectangle`, `Circle` | Fond jaune | ✅ |
| `Classic/Icon` (`xicH`) | Fond jaune, glyphe magenta, bordure verte | ✅ |
| `Classic/Radio` `Layout` horizontal (`xcRH`) | 3 options en ligne (x, y, z) espacées d'environ 72 px écran (≈ 78 px locaux) ; pas de survol posé | ✅ géométrie à mesurer en CDP |

Autres constats (Screen27 et Screen35, rendu et survol) :
- **`Classic/Toggle`** (Screen35) : `TextPosition` Gauche place le libellé à gauche de la piste ; `BorderThickness` 4 dessine un cadre autour du contrôle entier (piste et libellé) ; `Disabled` : piste gris clair, poignée gris plus foncé, libellé grisé. `xtgDT` (`Default` vrai + `Disabled`) reste affiché désactivé à gauche : `Default` n'a pas basculé la valeur, à vérifier en CDP.
- **`FluidGrid`** (`fg`, Screen27) : après un clic dans la zone puis `Tab`, la bordure reste noire à 2 px, sans anneau de focus visible ; `FocusedBorderThickness` 4 n'apparaît pas (le focus clavier n'est pas confirmé sur ce contrôle).
- **`DataGrid`** (`dg`, Screen27, avec données) : en-têtes sur fond foncé à texte blanc, ligne sélectionnée jaune soutenu, ligne survolée jaune plus clair (`HoverFill` ≠ `SelectedFill`), barres de défilement verticale et horizontale.
- **Bouton pressé** : juste après un clic, un `Classic/Button` rend un style pressé (fond blanc cassé, texte gris, bordure grise) le temps de la navigation.
- **ComboBox multi ouvert** (`xcmM`, 250 de large) : volet de la largeur du contrôle, zone de **pastilles** (fond jaune, « × » à droite) qui passent à la ligne et défilent (barre propre), champ de recherche, puis la liste (lignes vides à l'écran : `DisplayFields` Value n'a rien affiché, à revoir) ; hauteur du volet ≈ 515 px locaux. Fermé : texte « 5 éléments » sur fond jaune.
- **Icônes** : `Disabled` rendu en blanc cassé (clair, pas gris foncé), `View` rendu normal ; `Rotation` 45 tourne le glyphe dans la boîte ; boîte 120×40 : glyphe centré à sa taille ; marges 20/10 décalent le glyphe.
- **HtmlViewer** (`xhtm`) : retiré — `iframe`, `object`, `embed`, `svg`, `style`/`link` (sans effet), l'`img` à `src` `javascript:` ; conservé — `p` (`on*` sans effet visible), `a` (texte « js » sans lien visible), `form` + `input` (champ grisé affiché), `button`, `h1`, `table`.
- **Conteneurs** : sept niveaux de `DropShadow` visibles (None, Light, Semilight, Regular, Semibold, Bold, ExtraBold) avec ombres croissantes ; valeurs CSS à lire en CDP.

## Synthèse — état des relevés (handoff)

Tout ce qui est mesurable au player publié est relevé ci-dessus. Les poses Studio sont faites (voir « Fixtures prêtes ») ; le tableau donne l'état de chaque point d'origine (méthode : `.releves/dom.md` ; questions d'origine : `NOUVEAUX-RELEVES-DOM.md`). Les marqueurs ⛔ dans chaque lot renvoient à ces points.

| Écran / contrôle d'origine | Fixture | État |
|---|---|---|
| Screen10 galeries, `WrapCount` horizontal | `xgWH`, `xgHW3` | posé, à relever |
| Screen10 galF flexible longue | `xgFL` | posé, à relever |
| Screen10 galH `VariableHeight` | `xgVH` | posé, à relever |
| Screen21 Gallery1, pad>0 / `NavigationStep`>1 | `xgPad`, `xgStep`, `xgPS`, `xgHN` | posé, à relever |
| Screen14 dtA vide / 900 + `AutoWidth` faux | `xdtE`, `xdtW` | posé, à relever |
| Screen14 mdg `SelectMultiple` faux | `xmdgS` | posé, à relever |
| Screen24 FxF `Item` blank | `xBlankItem` | posé, à relever |
| Screen27 fg focus | `fg` existant | relevé : pas de changement visible (CDP pour confirmer le focus clavier) |
| Screen27 dg avec données | `dg` existant (déjà chargé), `xdg` | `dg` relevé ✅ ; `xdg` à relever |
| Screen9 conteneurs `DropShadow` | `xsh*` | rendu vu ; `box-shadow` à lire en CDP |
| Screen12 cCMB configuré, multi | `xcmM`, `xcmS` | volet et pastilles vus ; géométrie à mesurer, liste vide à revoir |
| Screen12 cCB/cTG Hover distincts | `xcCB`, `xcTG` | survol ✅ ; appui à relever |
| Screen13 icônes (`Rotation`, boîte, marges, `DisplayMode`, `AccessibleLabel`) | `xic*` | rendu vu ; mesures et aria-label en CDP |
| Screen12 cHT balises étendues | `xhtm` | rendu vu ; attributs à confirmer dans le DOM |
| Lot 8b : survol Radio, ListBox, Icon, Image, formes | `xrdH`, `xlbH`, `xicH`, `xImgH`, `xrcH`, `xciH` | survol ✅ ; appui à relever |
| Lot 8b : survol ComboBox | — | à relever |
| Lot 8b : appui maintenu, toucher, clavier, transition, DropDown ouvert | — | gestes restants (CDP) |

**Confirmés** : `Classic/Button` `HoverColor` colore le texte ; `Slider` `ShowValue` = bulle au survol ; `Radio` `Layout` horizontal rend les options en ligne ; `ListBox` : la bordure suit `HoverBorderColor` au survol. **Encore à faire** : `Slider` au glissé, `HandleSize` et `Layout` vertical (géométrie), `Radio` `Align`, `ListBox` bordure au focus et fond de la ligne choisie quand la souris est ailleurs.
