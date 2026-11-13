# Rapport — relevés DOM

- Date : 2026-11-13
- App « Relevés » (gd-dev), player publié (`apps.powerapps.com/play/…`, iframe `runtime-app.powerplatform.com`) ; propriétés posées dans Studio par l'utilisateur puis publiées.
- Conditions : tablette 1366×768, fr-FR, thème classiques ; contrôles classiques passés en `DisplayMode.Edit` pour la passe. Échelle ≈ 0,7877 (1076/1366).
- **Navigation player** : le player restaure le dernier écran ; le hub **Screen8** (StartScreen) est atteint au refresh. Screen10 porte des boutons de nav (`Screen12_btn_1`, `Screen13_btn_2`, `Screen14_btn`, `Screen21_btn_3`, `Screen22_btn_6`, `Screen23_btn_4`, `Screen24_btn_5`, `Screen27_btn_7`, `Screen9_btn_8`, `Screen29_btn_9`, `Screen30_btn_10`) + boutons « Back » sur chaque écran cible. Le deep-link `screen=` est ignoré.
- Méthode : `.releves/dom.md` — JS dans la frame via `Target.attachToTarget` ; **molette trusted** pour scroller les galeries (le `scrollTop` programmatique désynchronise la virtualisation) ; **`Input.dispatchMouseEvent`** pour survol/appui ; coordonnées = centre du rect dans la frame.
- Chantier : `NOUVEAUX-RELEVES-DOM.md`. Livrable autonome ; les poses Studio sont faites (section « Fixtures prêtes »), il reste leurs relevés CDP et les gestes listés en fin de fichier.

## Lots relevés

1. Galeries hors champ (virtualisation) — ✅
2. ShowNavigation (verticale + horizontale), WrapCount — ✅ (pad>0 / step>1 / WrapCount horizontal : relevés lots 2d/2e ; galeries flexibles lot 2f)
3. DataTable + ModernDataGrid — ✅ (NoDataText / AutoWidth faux / SelectMultiple faux : relevés lot 3b)
4. Classiques : géométrie — ✅
5. DropDown + DatePicker — ✅ ; ComboBox configuré, volet multi vu (géométrie à mesurer)
6. HtmlViewer + Icon — ✅ (sanitisation étendue / variantes d'icône : ✅ DOM confirmé lot 10)
7. AutoHeight (line-height) — ✅ ; formulaire « Aucun élément » : placeholder relevé + libellé = message du DataGrid vide (lot 7b) ; FluidGrid focus : ✅ CDP (lot 7b) ; DataGrid avec données : ✅ (lot 3c)
8. Conteneurs (rayons, DropShadow Light) + survol/appui — ✅ survol de tous les composés ; autres DropShadow : ✅ box-shadow (lot 10) ; appui : ✅ (lots 8d/8e/8f/8g)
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
- ✅ Artefact de butée basse (re-confirmé à la molette) : à `scrollTop` max exact (7055), `galB` rend **47–50** pour 49–50 visibles → **2 lignes au-dessus** au lieu de 1 (overscan borné à `[1,N]`). Artefact de bornage du calcul d'index à la butée exacte ; sans impact runtime (une ligne de plus rendue).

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
- ✅ `TemplatePadding` > 0, `NavigationStep` > 1 et galerie horizontale : relevés au **lot 2d** (Screen33). Pas = (`TemplateSize` + pad) × `NavigationStep`, calé sur la grille (`floor`).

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
- ✅ Table 900 + `AutoWidth` faux : relevé au **lot 3b** (`xdtW`). La dernière colonne absorbe le reste même `AutoWidth` faux.
- ✅ `NoDataText` (`Items` vide) : relevé au **lot 3b** (`xdtE`).

**Virtualisation** : **les 30 lignes sont toutes dans le DOM** (`tr.dyn-row` = 30, `scrollHeight` 1080 = 30×36). ✅ comme le runtime (pas de virtualisation).

- ✅ `NoDataText` (look/position quand `Items` vide) : relevé au lot 3b (`xdtE`).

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
- ✅ « cases rondes quand `SelectMultiple` faux » : relevé au **lot 3b** (`xmdgS`) → radios ronds.

**Ordre des colonnes** : rendu **Date, Texte, N** = inverse de l'ordre YAML (N, Texte, Date). ✅ confirme le relevé Studio (lot 6).

**Virtualisation** : 8 lignes de données toutes dans le DOM (`aria-rowindex` 2–9).

- ✅ Fond des lignes sélectionnées / survol : ligne sélectionnée (souris ailleurs) = **jaune `rgb(255,217,41)`** (`SelectionFill` thème) ; survol = **gris `rgb(245,245,245)`** ; ligne normale = transparent. Le survol **écrase** la sélection quand la souris est sur la ligne sélectionnée. (mdg passé en single-select radios depuis le lot 3.)

---

---

### Lot 3b — Tables : fixtures Screen34 (`NoDataText`, `AutoWidth` faux, `SelectMultiple` faux)

#### `xdtE` — `DataTable` `Items` vide (600×200) : `NoDataText` ✅
- **Texte par défaut** : « **Nous n’avons trouvé aucune donnée à afficher pour l’instant** ».
- Rendu = une **ligne unique** `tr.dyn-gridNoData` > `td.dataTable_928-no-data-cell` dans la table du corps, **juste sous l'en-tête** (pas centré verticalement dans tout le corps), `colspan` sur toutes les colonnes.
- **Look** : `font-size` **14px** (fixe, indépendant du `Size` du contrôle), couleur `rgb(0,0,0)` (= `Color`), `text-align: center`, `vertical-align: middle`, `padding: 1px`, `line-height` ≈ 19px. Hauteur de la ligne ≈ 21 px locaux.
- **Les en-têtes de colonnes restent affichés** (fond foncé, texte blanc) même sans données.

#### `xdtW` — `DataTable` 900 de large, `AutoWidth` faux, colonnes `Width` 100/300/200 ✅➕
- **Premières colonnes = `Width` exact** : N=100, Texte=300 (en-tête `th` et corps `td`).
- **Dernière colonne = complément à la largeur**, `Width` (200) **ignoré** ❌ (le runtime « rend chaque colonne à `Width` » est faux pour la dernière) :
  - en-tête (table 900) : Date = **500** = 900−100−300 ;
  - corps (table **885** = 900−15 scrollbar) : Date = **485** = 885−100−300.
- ➕ Décalage en-tête/corps sur la dernière colonne = **15px** (gouttière de scrollbar), comme `dtA` (lot 3). Le comportement « dernière colonne élastique » est donc **indépendant d'`AutoWidth`**.
- 10 lignes, toutes dans le DOM (pas de virtualisation).

#### `xmdgS` — `ModernDataGrid` `SelectMultiple` faux (8 lignes) ✅
- **Colonne sélecteur = radios** (`fui-Radio`, `input type=radio`), **pas des checkbox** (0 `fui-Checkbox`).
- Indicateur `fui-Radio__indicator` : **rond** (`border-radius: 10000px`), **16×16** px locaux, bordure 1px `rgb(224,224,224)`, fond transparent. ✅ confirme l'hypothèse runtime « cases rondes quand `SelectMultiple` faux ».
- Colonne sélecteur 44px ; hauteurs identiques à `mdg` (en-tête 33, données 45). En-tête : pas de case « tout sélectionner » (radio unique par ligne).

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
- ✅ `Layout` horizontal : relevé (lot 10, `xcRH`). ✅ `Align` (copies `xcRH_1` Right / `xcRH_2` Center) = **text-align du libellé** (left/right/center), ne déplace ni la pastille ni la boîte du libellé. Espacement pastille→libellé ≈ **4px** ; pastille ≈ 31px (0,8×`RadioSize`) ; pitch options ≈ 75px.

#### `Circle` / `Arrow` (`cCI` 100×100, `cAR` 50×50)
- SVG `viewBox = "0 0 Width Height"`, `preserveAspectRatio = "xMidYMid meet"` si `PreserveAspectRatio` vrai, sinon `"none"` (→ étirement dans boîte non carrée). ✅
- Bordure = **ellipse séparée**, `stroke-width` = `BorderThickness` (Circle 0 ici ; Arrow **2,25**), stroke = `BorderColor`. Le trait est en px locaux (viewBox = taille), pas mis à l'échelle proportionnellement.
- `Circle` = 2 ellipses (remplissage + bordure), rx=ry=W/2.
- **`Arrow` = ellipse (cercle) + `polygon` (flèche)** → bien « flèche dans un cercle cerclé » ; le DOM n'a pas qu'un polygone (contrairement à un relevé antérieur). Points flèche (50×50) : `13.75,22.75 28.15,22.75 21.4,16 28.15,16 38.5,25 28.15,34 21.4,34 28.15,27.25 13.75,27.25`.

#### `Classic/Slider` (`cSL`, 320×40, horizontal, ShowValue, Value 50)
- Rail : `near-rail` + `far-rail`, **hauteur 3px**, largeur = Value% (160/160 ici). Couleur `rgb(154,143,127)` (disabled).
- Poignée `appmagic-slider-handle` : **24×24**, radius 12 (cercle), fond blanc.
- ✅ `ShowValue` = bulle au survol/drag (lot 8b) ; `HandleSize` 42 → poignée 42×42, `Layout` vertical : relevés (lot 10) ; hover/pressed bordure poignée (lot 8b).

#### `Timer` (`cTM`, 160×40)
- `appmagic-borderfill-container` 162×42, **border-radius 10**, fond `rgb(244,244,244)`, bordure 1px.
- `BUTTON.timer-button` 160×40 (texte `00:00:00`), + `elapsed-time-message` (1×1, caché) et texte accessible « Sélectionnez ».
- ✅ Rendu du texte pendant le décompte : mis à jour **chaque seconde** (00:00:00 → 00:00:01 → …), format `HH:MM:SS` (clic démarre, texte `button.timer-button`).

#### `Rating` (`cRT`, 200×40, Max 5, Value 3)
- 5 × `appmagic-rating-star` **40×40** (= Hauteur ✅), classe `hasFill` si Value ≥ rang.
- Étoile = 2 spans glyphe **police Symbols** : pleine **U+E1CF**, vide **U+E1CE**, `font-size` **34px** ; `hasFill` bascule l'affichage filled/empty. + `input type=radio` par étoile.
- ✅ Couleur étoile vide en état normal (Edit) : **même couleur** que la pleine (`rgb(76,64,21)` = `Color`) ; c'est le **glyphe** qui change — pleine **U+E1CF**, vide **U+E1CE** (étoile contour), `hasFill` bascule le `display` des deux spans. Pas de couleur distincte pour le vide.

#### `ListBox` (`cLB`, 328×135, SelectMultiple)
- Bordure normale **1px** (borderfill 330×137) ; fond `rgb(242,242,242)`.
- Lignes `appmagic-listboxListItem` : **hauteur 41px**, **padding 10px**, pleine largeur 328.
- ✅ Bordure au focus (**4px**) et fond de la ligne choisie (`SelectionFill` `rgb(122,102,24)`, texte blanc, souris ailleurs) : relevés au **lot 8e** (`xlbH`).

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
- ✅ `WrapCount` sur galerie **horizontale** : relevé au **lot 2e** (Screen33) → N lignes, remplissage colonne-major. ✅ `VisibleIndex`/`AllItemsCount` : lot 2e (lecteur `Label3`).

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

### Lot 2d — `ShowNavigation` : `TemplatePadding` > 0 / `NavigationStep` > 1 (Screen33)

Fixtures : `xgPad` (vert, pad 10, step 1, taille 100, 8 items), `xgStep` (vert, pad 0, step 2, taille 60, 12 items), `xgPS` (vert, pad 10, step 2, taille 60, 12 items), `xgHN` (horiz, pad 10, step 2, taille 100, 10 items). Boutons : même look que lots 2/2c (69×39, fond `rgb(237,235,233)`, bordure 1px `rgb(96,94,92)`, glyphe U+E0E4 Symbols 9pt, z-index 5000, opacité 0,8).

**Pas de défilement** ✅ — le pas de ligne = `TemplateSize + TemplatePadding` (le pad **compte**). Règle mesurée (clics trusted ; `max` = `scrollHeight−clientHeight`) :
- **suivants** : `min(max, (floor(scroll/pas) + NavigationStep) × pas)`
- **précédents** : `max(0, (floor(scroll/pas) − NavigationStep) × pas)`

| Galerie | pas | scroll avant | clic | scroll après | calcul |
|---|---|---|---|---|---|
| xgStep | 60 | 0 | next | 120 | (0+2)×60 |
| xgStep | 60 | 100 | next | 180 | (floor(100/60)=1 +2)×60 |
| xgStep | 60 | 500 | prev | 360 | (floor(500/60)=8 −2)×60 |
| xgStep | 60 | 480 | next | 535 (=max) | clamp |
| xgPS | 70 | 0 | next | 140 | (0+2)×70 |
| xgPS | 70 | 100 | next | 210 | (1+2)×70 |
| xgHN (horiz) | 110 | 0 | next ×4 | 220→440→660→710 (=max) | clamp final |

- ✅ Question tranchée : **(`TemplateSize` + pad) × step**, pas `TemplateSize × step`.
- ✅ `NavigationStep` > 1 : saute bien `step` crans de la grille (2 lignes ici).
- ✅ Horizontal : même modèle sur `scrollLeft`.
- Visibilité aux extrémités identique lots 2/2c (haut/gauche next seul, milieu les deux, bas/droite prev seul ; bouton absent retiré du DOM).

---

---

### Lot 2e — `WrapCount` sur galerie **horizontale** (Screen33)

Fixtures : `xgWH` (horiz, `WrapCount` 2, 20 items, taille 120, pad 5, 400×300), `xgHW3` (horiz, `WrapCount` 3, 24 items, taille 100, pad 0, 400×180).

**Disposition** ➕ : `WrapCount` N → **N lignes**, remplissage **colonne-major** (haut→bas dans une colonne, puis colonne suivante vers la droite). Item 1 en haut-gauche, item 2 en dessous, item 3 en haut de la colonne 2… (miroir du vertical row-major du lot 2b).

| Galerie | WrapCount | pad | largeur item (=TemplateSize) | Hauteur | hauteur item | pas colonne | pas ligne |
|---|---|---|---|---|---|---|---|
| xgWH | 2 | 5 | 120 | 300 | 142,5 | 125 | 147,5 |
| xgHW3 | 3 | 0 | 100 | 180 | 60 | 100 | 60 |

- Largeur item = `TemplateSize` ; pas colonne = `TemplateSize + pad`.
- Hauteur item = `(Height − (WrapCount+1)×pad) / WrapCount` ; pas ligne = hauteur item + pad. (xgWH : (300−15)/2 = 142,5 ; xgHW3 : 180/3 = 60.)
- Le pad s'applique entre colonnes, entre lignes et en marge extérieure.
- Défilement **horizontal** ; largeur totale = `ceil(Nitems/WrapCount)` colonnes × pas colonne (+ pad). `ShowNavigation` désactivé sur ces deux galeries (aucun bouton).
- ✅ `VisibleIndex`/`AllItemsCount` en wrap horizontal (lecteur `Label3` sur `xgWH`) : `AllItemsCount` = total d'items (20), indépendant du défilement ; `VisibleIndex` = **premier item de la première colonne visible** = `floor(scrollLeft / pasColonne) × WrapCount + 1`. Mesuré : scroll 0 → vi 1 ; scrollLeft 400 (pas 125) → vi 7.

---

---

### Lot 2f — Galeries flexibles `VariableHeight` (Screen33)

Fixtures : `xgFL` (verticale flexible, 50 items, label `AutoHeight`, 320×400, pad 4), `xgVH` (`VariableHeight` + `Layout` Horizontal, 50 items, 320×400, pad 5).

**`xgVH` rendue en VERTICAL** ❌ (question « le player rend-il la hauteur variable en horizontal ? ») : `.appmagic-gallery.vertical`, `overflow: hidden auto`, items empilés verticalement (`left:0`, tops variables), défilement vertical. Le player ignore l'orientation horizontale pour les galeries flexibles — pas de largeur variable. Confirme la limite runtime (hauteur flexible = vertical seulement).

**Hauteur de ligne** (label `AutoHeight` classique) ✅ :
- `line-height` du nœud `.appmagic-label-text` = **1,2 × fontSize** (Size 13 → 17,33 px → 20,8 px).
- `.appmagic-label` : `padding: 5px 0` (haut/bas par défaut).
- Hauteur ligne = `round(nLignes × lineHeight) + PaddingTop + PaddingBottom`. Vérifié : 1→31, 2→52, 3→73, 4→93, 5→114, 6→135, 7→156.

**Virtualisation / estimation** ✅ (mécanisme, molette trusted) :
- Lignes non rendues **estimées** : `xgFL` 50 lignes, hauteur totale initiale **13359** px (11 lignes rendues/mesurées) ; après défilement complet, hauteur vraie **10956** px.
- La hauteur totale **converge** vers la vraie quand les lignes sont mesurées ; hauteurs mesurées **cachées** (retour en haut : total reste 10956).
- `scrollTop` **conservé** puis borné (`maxScroll` recalculé : 12959 → 10556).
- ✅ **Formule exacte d'estimation** : les lignes non mesurées sont estimées à **`TemplateSize` exactement** (= 340 pour `xgFL`). Vérifié : `innerH` init **13359** = `50×4` (pad) + somme(lignes 1–16 mesurées = **1599**) + **34×340**. Le player mesure un **buffer au-delà de la fenêtre rendue** (~16 lignes mesurées pour 11 rendues au départ) et estime le reste à `TemplateSize` ; quand les lignes sont mesurées, le total converge vers la vraie hauteur (10956), hauteurs cachées, `scrollTop` conservé. ✅ confirme l'hypothèse runtime « estime à `TemplateHeight` nominal, garde le scroll ».
- Espacement entre lignes = `TemplatePadding` (xgFL 4, xgVH 5), en marge + entre lignes.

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
- ✅ Volet en bas d'écran (`Dropdown1`, Y≈806) : le volet **bascule vers le HAUT** (attach top, `drop-abutted`) — flyout au-dessus du contrôle. ✅ Texte long : **wrap multi-lignes** (`white-space: normal`), la ligne grandit (66 vs 43 pour « court »), **pas de rognage ni ellipse** (`text-overflow: clip`, pas de débord horizontal).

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
- ⚠️ `cCMB` sans `DisplayFields`/`SearchFields` → **volet vide** (cf. rapport Studio lot 7). Pastilles (géométrie, ×, wrap) et hauteur du volet : ✅ relevés sur `xcmM`/`xcmS` (lot 10). ✅ Liste vide **résolue** : `ComboBox1` avec `Table({Name:…})` + `DisplayFields:["Name"]` affiche le texte (lot 10).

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
- ✅ `iframe`, `object`, `on*`, `javascript:` (href/src) : relevés au lot 10 (`xhtm`).

#### `Classic/Icon` (Screen13, 180 icônes 64×64, une par valeur de l'énum `Icon`)
- Dessin = **SVG** (`path`/`polygon`), `viewBox` = taille native de l'icône (24×24 ou 32×32 selon l'icône), **mis à l'échelle à Width×Height** (64×64).
- **`fill` = `Color`** (`rgb(76,64,21)` par défaut). **Toutes les formes suivent `Color`**, y compris les icônes multi-formes (icAddDocument 2, icAddToCalendar 3, icCamera 3 → fill uniforme, pas de forme blanche préservée). ✅
- **`Fill` (fond) transparent** par défaut.
- **Pas d'`aria-label`/`role` par défaut** (`AccessibleLabel` non posé).
- ✅ `Rotation`, boîte non carrée (centrage/échelle du plus petit côté), `PaddingLeft`/`Top`, `DisplayMode` View/Disabled (grisage), `AccessibleLabel` : relevés au lot 10 (`xic*`).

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

#### Formulaire « Aucun élément à afficher » (Screen24, `FxF`, bouton `xBlankItem`) ➕⛔
- **Placeholder sans item** (`.form-no-item-placeholder`) : `display:flex`, `justify-content:center`, `align-items:center` → message **centré horizontalement et verticalement** dans le formulaire.
- **Texte** (`.form-no-item-placeholder-text`) : `font-size` **24px**, couleur **`rgb(115,115,115)`**, `font-weight` **100** (fin), `font-family` **Segoe UI**.
- ⚠️ **Texte exact non obtenu** : avec `Item` blank — `Set(gI,Blank())` **ou `Item: =Blank()` en dur** — le player affiche **« Obtention de vos données… »** (état de chargement) en modes **Edit (0) comme View (2)**, et non « Aucun élément à afficher ». Le chargement ne se résout pas (item blank), même après attente. Le style/position du placeholder est relevé (centré, 24px, `rgb(115,115,115)`, weight 100). ⛔ « Aucun élément à afficher » **non déclenchable via Item blank** ; ce libellé est celui du `DataGrid` sans données (lot 9 Studio / `dg`), pas du formulaire dans cet état.

#### `FluidGrid` (`fg`, Screen27, 400×150)
- Structure : `appmagic-borderfill-container` (**bordure 2px noire** `rgb(0,0,0)` ✅) → `appmagic-fluidGrid` → `scrollContainer`. **Pas de rôle ARIA**.
- Cartes (`fgA`, `fgB`, `DataCard1`) dans le scrollContainer.
- ✅ `FocusedBorderThickness` 4 / focus clavier (CDP) : après clic dans `fg` + `Tab`, la bordure **reste 2px noire** (`rgb(0,0,0)`), aucun anneau ; le focus saute au **DataGrid voisin** (en-tête `TH`) — le FluidGrid **n'est pas un tab stop**, `FocusedBorderThickness` 4 ne s'applique pas. `EnableChildFocus` : les cartes ne prennent pas le focus au Tab (focus sort du contrôle).

#### `DataGrid` (`dg`, Screen27, 400×150, déprécié « mise hors service »)
- Structure : `powerapps-dataGrid` → `appmagic-dataGrid-Content-Holder` → **`dyn-grid`** (même famille que le DataTable : `dyn-pull-to-refresh`, `dyn-container`). **Pas de rôle ARIA**, pas d'en-tête `Heading*` rendu ici (colonnes non chargées au player).
- Gabarits de messages (cachés `display:none` car la grille a un contenu) : **« Cette table n'est connectée à aucunes données »** et **« Aucun élément à afficher »** — `font-size` 24px, `text-align:center`, couleur = propriété `Color`, police = `Font`.
- ✅ En-têtes/lignes avec données : relevés au lot 3c (`xdg`). ✅ `HoverFill`/`HoverColor` (`dg`, survol trusted) : ligne survolée = **`rgb(255,217,41)`** (jaune clair, classe `hoveredInactiveRow`), texte **noir `rgb(0,0,0)`** (`HoverColor`, normal `rgb(36,36,36)`) ; ligne sélectionnée = `rgb(239,201,8)` (`SelectionFill`, jaune plus soutenu). ✅ **« Aucun élément à afficher »** (gabarit `dg`) : **24px**, couleur `rgb(0,0,0)` (= `Color`), `Font` Segoe UI, weight 400, centré (masqué quand des données sont présentes).

---

---

### Lot 9 — `Lookup`, `Attachments`, `AddMedia` au player (Screen22)

**`Size` par défaut confirmés au player** (lecteur `lS`) : `dp=14 cmb=13 tg=13 lb=13 tm=13 dg=13 lk=13 at=13 am=11` ✅ (identique au relevé Studio lot 1).

#### `Lookup` (`cLK`, 328×40)
- Rendu **comme un DropDown** : `appmagic-lookup` → `dropdown_siena…`, fond blanc, **bordure 2px** `rgb(61,52,19)`. Hauteur défaut **40**.
- ⛔ Look/geste d'une liste non vide : **abandonné**. Le `Classic/Lookup` est **déprécié** (absent du volet Insérer de Studio) ; il n'a pas d'`Items` mais `DataSource`/`DataField`, et les essais (table en DataSource, `Value` en DataField) n'affichent aucune option. Non peuplable, on l'oublie.

#### `Attachments` (`cAT`, 330×300)
- Hauteur défaut **300**, **bordure 2px** `rgb(61,52,19)`, fond blanc.
- Sans pièce : **message puis lien** —
  - « **Il n'y a aucun fichier joint.** » à (12, 8), noir, 17,33px (Size 13).
  - « **Joindre un fichier** » à (24, 54) (dessous, légèrement indenté), noir, 17,33px. **Span cliquable** (pas de `<a>`/`<button>`).
- ✅ Look des lignes avec pièces (upload `releve-test.txt` via l'input file) : ligne `.fileItem` **317,9×38,5** ; **icône fichier** SVG 23×23 à gauche ; **nom = bouton** (17,33px, noir) + statut **« Non enregistré »** (13px) ; **bouton supprimer ×** 38,5×38,5 à droite (`aria-label` « Supprimer <nom> », SVG 15×15) ; lien « Joindre un fichier » en dessous. **Survol** : aucun changement visible par défaut (fond transparent, nom noir).

#### `AddMedia` (`cAM`, 328×246)
- Hauteur défaut **246**, bordure 0 (style `0px solid`).
- `appmagic-button.addmedia-no-media` ; label « **Appuyer ou cliquer pour ajouter une image** » (315×30) **parfaitement centré** dans le cadre (offset centre 0,0), noir, 14,67px (Size 11), `text-align:center`. ✅
- Variante `addmedia-has-media` (« Modifier l'image ») cachée + `input.hidden-mask-file-input` (pleine taille, `accept="image/*"`).
- ✅ **Avec une image** (upload PNG via l'input file) : bascule sur `addmedia-has-media`, label **« Modifier l'image »** ; **l'image n'est PAS affichée** (ni `<img>` ni background) — comportement déjà connu, le contrôle ne rend pas l'image.

---

---

### Lot 8a — Conteneurs : rayons et `DropShadow` (Screen9)

- **`GroupContainer` : `border-radius` 4px** (`.appmagic-borderfill-container`), bordure 0. Relevé sur `cH`, `cV`, `Container1…4`, `gGrid`, `gGrid2` (tous 4px). ✅ (« rayons » non relevés jusque-là.)
- **`DropShadow` Light** = `box-shadow: rgba(0,0,0,0.14) 0px 1px 2px 0px, rgba(0,0,0,0.12) 0px 0px 2px 0px`. ✅ confirme la valeur Light.
- ✅ **Semilight / Regular / Semibold / Bold / ExtraBold** : relevés au lot 10 (`xsh*`, box-shadow de chaque niveau).
- ✅ `EnableChildFocus` / focus : relevé au lot 7b (le FluidGrid n'est pas un tab stop, bordure 2px inchangée).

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
- ✅ **Button : le survol change le FOND (`HoverFill`), l'appui `PressedFill`** ; le fond et la bordure suivent. (`HoverColor` = texte : ✅ confirmé lot 8d, `xcBT`.)
- ✅ DropDown / Slider : le survol colore la **bordure** (`HoverBorderColor`), pas le fond.
- ➕ **La couleur d'appui ne persiste pas** après relâche + sortie du pointeur (retour à la normale).
- ✅ CheckBox/Toggle avec Hover/Pressed distincts : relevés au lot 8d (`xcCB`, `xcTG`).
- ✅ Appui maintenu + pointeur sortant, clavier (Espace), durée de transition (0s), DropDown ouvert, autres composés (Radio, ComboBox, ListBox, Icon, Image, formes) : relevés (lots 8d/8e/8f/8g). ✅ **Toucher** (geste utilisateur réel, émulation tactile Chrome, capture DOM) : le toucher applique **`PressedFill` `rgb(61,52,19)`** sur `btnG40` (normal `rgb(121,102,24)`), texte blanc inchangé — **identique à la souris**. (Le harness seul ne peut pas l'envoyer : `Input.dispatchTouchEvent` absent, synthétique sans effet ; relevé via geste utilisateur.)

---

### Lot 10 — Fixtures Screen35 : relevés CSS (DropShadow, Toggle, icônes, HtmlViewer, ComboBox, Radio, Slider)

#### `DropShadow` — 7 niveaux (`xsh*`, conteneurs blancs 120×80) ✅

Tous : `border-radius` 4px, bordure 0, fond blanc. `box-shadow` de `.appmagic-borderfill-container` :

| Niveau | Fixture | box-shadow |
|---|---|---|
| None | xshL | `none` |
| Light | xshL2 | `rgba(0,0,0,0.14) 0 1px 2px 0, rgba(0,0,0,0.12) 0 0 2px 0` |
| Semilight | xshS | `rgba(0,0,0,0.14) 0 2px 4px 0, rgba(0,0,0,0.12) 0 0 2px 0` |
| Regular | xshR | `rgba(0,0,0,0.14) 0 4px 8px 0, rgba(0,0,0,0.12) 0 0 2px 0` |
| Semibold | xshM | `rgba(0,0,0,0.14) 0 8px 16px 0, rgba(0,0,0,0.12) 0 0 2px 0` |
| Bold | xshB | `rgba(0,0,0,0.24) 0 14px 28.8px 0, rgba(0,0,0,0.2) 0 0 8px 0` |
| ExtraBold | xshX | `rgba(0,0,0,0.24) 0 32px 64px 0, rgba(0,0,0,0.2) 0 0 8px 0` |

➕ Light→Semibold : 1re ombre opacité 0,14, blur 1→2→4→8px ; 2e ombre constante 0,12 0 0 2px. Bold/ExtraBold : opacités 0,24/0,2, blur 14/32px, 2e ombre 0 0 8px.

#### `Classic/Toggle` variantes (`xtg*`) ✅

Géométrie (Width 92, Height 28) : piste **52×28** radius 14, poignée **20×20** radius 10 marge 4, libellé **40 fixe** (92 = 40+52).
- `xtgL` `TextPosition` Gauche → libellé à **gauche** de la piste (`.appmagic-toggleSwitch-label.left`).
- `xtgB` `BorderThickness` 4 → bordure **4px** `rgb(61,52,19)` autour du contrôle entier (piste + libellé).
- **Couleurs normales (Edit)** : piste off (`FalseFill`) `rgb(128,130,133)`, piste on (`TrueFill`) `rgb(121,102,24)`, poignée blanche.
- **Disabled** (`xtgD`) : piste `rgb(186,186,186)`, poignée `rgb(70,68,64)`.
- `xtgDT` Disabled + `Default` vrai → valeur **TRUE** (poignée à droite, TrueText « Activée »). ✅ `Default` bascule bien la valeur même en Disabled (corrige la note visuelle « n'a pas basculé »).
- ➕ Mécanisme : 2 divs de remplissage coulissants (`.appmagic-toggleSwitch-off` porte `TrueFill`, `-on` porte `FalseFill`), largeur animée 0↔52.

#### `Classic/Icon` variantes (`xic*`, ArrowRight, fond vert clair `rgb(200,230,200)`) ✅

Dessin SVG `viewBox 0 0 32 32`, `fill` = `Color` `rgb(76,64,21)`.
- `xicR` `Rotation` 45 → `transform: rotate(45deg)` sur **`.powerapps-icon`** (pas le svg) ; le dessin tourne dans la boîte (bbox élargie).
- `xicN` boîte **120×40** → svg 120×40, `viewBox` meet → dessin **centré à l'échelle du plus petit côté** (40).
- `xicP` `PaddingLeft` 20 / `PaddingTop` 10 → svg `width = Width−PaddingLeft` (44), `height = Height−PaddingTop` (54), **décalé de (20,10)**.
- `xicD` `Disabled` → fill **`rgb(244,244,244)`** (blanc cassé, pas gris foncé).
- `xicV` `View` → fill normal `rgb(76,64,21)`.
- `xicA` `AccessibleLabel` → **`aria-label` « Étiquette icône »** (autres icônes : pas d'aria par défaut).

#### `HtmlViewer` sanitisation étendue (`xhtm`) ✅

- **Retirés** : `iframe`, `object`, `embed`, `svg`, `style`, `link`, `form` (mais l'`input` enfant est conservé), `script` ; attributs **`on*` retirés** ; **`href` `javascript:` retiré** (`<a>` conservé sans href) ; **`src` `javascript:` retiré** (`<img>` conservée, `width` gardé).
- **Conservés** : `p`, `a`, `img`, `input`, `button`, `h1`, `table`/`tbody`/`tr`/`td`.
- Wrapper : `font-size:13pt; font-family:Segoe UI…; color:rgb(0,0,0)` = `Size`/`Font`/`Color` hérités.

#### `Classic/ComboBox` multi (`xcmM`, 250 de large, 5 choisis) ✅

- **Fermé** : texte « **5 éléments** » (pas de pastilles visibles), bordure 2px `rgb(61,52,19)`, `aria-label` « Sélectionné(s) : 5 éléments ».
- **Ouvert** : volet `.powerapps-flyout-content`, largeur = contrôle (**252**), hauteur **516**, attaché sous le contrôle.
- **Pastilles** (`.flyoutTag`) : hauteur **30**, fond `rgb(239,201,8)` (jaune thème), `border-radius` **0**, largeur selon le texte ; **wrap à la ligne** (pas ≈ 35). **×** (`.flyoutTagClose`) **22×30** à droite de chaque pastille.
- **Champ recherche** : 238×24,9, placeholder « Rechercher des éléments », sous les pastilles.
- **Liste** : lignes **30** de haut ; ⚠️ texte des options vide sur `xcmM`/`xcmS` (`DisplayFields=["Value"]` sur tableau de textes simples). ✅ **Résolu** : `ComboBox1` avec `Items: =Table({Name:"alpha"},…)` + `DisplayFields`/`SearchFields: =["Name"]` affiche bien le texte (alpha/bravo/charlie), lignes ~53 de haut. La liste vide venait de la config `DisplayFields`, pas du runtime.
- **`xcmS` (simple, 328)** : volet **330×444**, lignes **30**, champ recherche 25 ; ⚠️ texte des options vide aussi (même problème `DisplayFields`).

#### `Classic/Radio` `Layout` horizontal (`xcRH`, 400×50) ✅

3 options x/y/z en ligne, chaque option ≈ **78×40**, **pitch 78** (contiguës, pas d'écart supplémentaire), alignées à gauche (le `Width` 400 ne les étire pas).

#### `Classic/Slider` (`xcSV` vertical 40×160, `xcSH` horizontal 320×40, `HandleSize` 42) ✅

Poignée **42×42** (`HandleSize` 42) même pour une boîte de 40 de large → **déborde de la boîte**. Vertical : rail vertical, poignée 42×42.

---

---

### Lot 8d — Appui (pressed) — fixtures Screen35 (`xcBT`, `xcCB`, `xcTG`) ✅

Méthode : `mouseMoved` / `mousePressed` / `mouseReleased` trusted, lecture des couleurs computed à chaque état (normal / survol / appui / relâche+sortie).

| Contrôle | Survol | Appui | Après relâche+sortie |
|---|---|---|---|
| `xcBT` Button (`HoverColor` rouge, `PressedColor` bleu, fonds=normal) | texte **rouge** `rgb(255,0,0)` (`HoverColor`) | texte **bleu** `rgb(0,0,255)` (`PressedColor`) | texte blanc (normal) |
| `xcCB` CheckBox (Hover/Pressed distincts) | fond contrôle **jaune** `rgb(255,200,0)` (`HoverFill`) + libellé **magenta** `rgb(255,0,255)` (`HoverColor`) | fond **rouge** `rgb(255,0,0)` (`PressedFill`) + libellé **cyan** `rgb(0,255,255)` (`PressedColor`) | normal ; le clic a **coché** la case (check opacity 0→1) |
| `xcTG` Toggle (Hover/Pressed distincts) | piste off **rouge** `rgb(255,0,0)` (`FalseHoverFill`), piste on **bleue** `rgb(0,0,255)` (`TrueHoverFill`), cadre **vert** `rgb(0,160,0)` (`HoverBorderColor`) | cadre **bleu** `rgb(0,0,255)` (`PressedBorderColor`) ; piste **revient au normal** (pas de `PressedFill` distinct posé) | normal ; le clic a **basculé** la valeur |

- ✅ **`HoverColor`/`PressedColor` colorent le TEXTE** (Button, libellé CheckBox).
- ✅ **`HoverFill`/`PressedFill` colorent le fond du contrôle entier** (CheckBox, libellé compris) ; la **case SVG** (fill blanc / stroke) ne change pas au survol/appui.
- ✅ Toggle : `FalseHoverFill`/`TrueHoverFill` sur la piste, `HoverBorderColor`/`PressedBorderColor` sur le **cadre** ; pas de remplissage « pressed » distinct si non posé.
- ➕ La couleur d'appui **ne persiste pas** après relâche + sortie du pointeur (retour à la normale).

---

---

### Lot 8e — Appui (pressed) — composés Screen36 (`xrcH`, `xciH`, `xImgH`, `xicH`, `xrdH`, `xlbH`) ✅

Fixtures : survol jaune `rgb(255,200,0)` / `HoverColor` magenta `rgb(255,0,255)` / `HoverBorderColor` vert `rgb(0,160,0)` ; appui rouge `rgb(255,0,0)` / `PressedColor` cyan `rgb(0,255,255)` / `PressedBorderColor` bleu `rgb(0,0,255)`. Méthode : souris trusted, lecture computed normal/survol/appui/relâche+sortie.

| Contrôle | Partie colorée au survol / à l'appui |
|---|---|
| `xrcH` Rectangle (SVG 2 polygones) | `HoverFill`/`PressedFill` → **polygone de remplissage** (jaune/rouge). Bordure (stroke) inchangée car `BorderThickness` 0. |
| `xciH` Circle (SVG 2 ellipses) | idem Rectangle (remplissage jaune/rouge). |
| `xImgH` Image (bordure 4) | `HoverBorderColor`/`PressedBorderColor` → **bordure** (vert/bleu). `HoverFill` = fond derrière l'image (visuel). |
| `xicH` Icon | `HoverFill`→fond, `HoverColor`→**glyphe**, `HoverBorderColor`→bordure ; `PressedFill`→fond, `PressedColor`→glyphe, `PressedBorderColor`→bordure (**les 3**). |
| `xrdH` Radio | `HoverColor`/`PressedColor` → **texte de l'option** (magenta/cyan) ; fond jaune sur l'option **hors pastille** (visuel) ; pastille SVG inchangée. |
| `xlbH` ListBox | `HoverFill`→fond ligne, `HoverColor`→texte ligne, `HoverBorderColor`→bordure contrôle ; appui `PressedFill` rouge / `PressedColor` cyan / `PressedBorderColor` bleu. |

- ➕ **ListBox après clic** (ligne sélectionnée, souris ailleurs) : fond **`SelectionFill` `rgb(122,102,24)`**, texte **blanc** ; **bordure du contrôle 4px** (focus). ✅ résout le ⛔ du lot 4 : `SelectionFill` ≠ `HoverFill` (jaune), bordure focus 4px.
- ➕ La couleur d'appui ne persiste pas après relâche+sortie ; le clic sélectionne la ligne (ListBox) / coche (CheckBox) / bascule (Toggle).

---

---

### Lot 3c — `DataGrid` avec données (`xdg`, Screen36, 500×250, colonne `n`) ✅

- Structure : `powerapps-dataGrid` → **`dyn-grid`** (même famille que le DataTable). **8 lignes** dans le DOM.
- **En-tête** `.dataGrid_974-col-header` : hauteur **42**, texte **blanc** `rgb(255,255,255)` (fond foncé, visuel).
- **Lignes** `.dyn-row` : hauteur **36**, texte noir 17,33px (`Size` 13). (Mêmes hauteurs que le DataTable, lot 3.)
- **Ligne active/sélectionnée** `.dyn-activeRow` : fond **`rgb(239,201,8)`** (jaune).
- Gabarits de messages (« Cette table n'est connectée à aucunes données », « Aucun élément à afficher ») présents mais cachés, 24px.

---

---

### Lot 8f — Gestes complémentaires (bouton `btnG40`, Screen10) ✅

- **Transition** : `transition-duration` **0s** (`transition-property: all`) → changement d'état **instantané**, pas d'animation.
- **Appui maintenu + sortie du pointeur SANS relâcher** : la couleur `PressedFill` (`rgb(61,52,19)`) **persiste** tant que le clic est maintenu, même quand le pointeur sort du bouton.
- **Focus clavier** : un bouton focus (`.focus()` / Tab) prend le fond **`PressedFill` `rgb(61,52,19)`** (état focus = couleur pressée). **Espace** active le bouton (`OnSelect`) sans changement de couleur supplémentaire.
- ➕ Après un clic, le bouton reste **focus** → garde la couleur `PressedFill` jusqu'à perte du focus (explique un « après-relâche » encore pressé).

---

---

### Lot 8g — Gestes : survol ComboBox, DropDown ouvert, Slider glissé (Screen12) ✅

- **ComboBox (`cCMB`) survol** : bordure **`HoverBorderColor` `rgb(90,82,54)`** (comme le DropDown) ; appui/focus bordure **4px**.
- **DropDown ouvert (`cDD`)** : volet ouvert + pointeur **sur la boîte** → bordure hover `rgb(90,82,54)` **persiste** ; pointeur **sur un item du volet** (hors boîte) → bordure de la boîte **revient à la normale** `rgb(61,52,19)`. Le survol ne persiste pas quand le pointeur quitte la boîte.
- **Slider glissé (`cSL`)** : `Value` mis à jour **en continu pendant le drag** (50→91) ; **`OnChange` déclenché au relâcher** (n=1). Bulle `ShowValue` pendant le drag (lot 8b).

---

---

## Fixtures prêtes (2026-11-13)

Posées dans l'app « Relevés » et publiées. Accès : hub Screen8 → `Screen33_btn`, `Screen34_btn`, `Screen35_btn`, `Screen36_btn` (chaque écran a un « Back »). Les contrôles de l'écran 24 (`xBlankItem`) et du hub sont les seuls ajouts sur des écrans existants. « À relever » = mesure CDP restante ; les relevés visuels sont dans « Gestes relevés ».

| Écran | Contrôle | Fixture | État / relève |
|---|---|---|---|
| Screen33 | `xgWH` | Horizontale, `WrapCount` 2, 20 items, `TemplateSize` 120, pad 5, 400×300 | ✅ relevé (lot 2e) : 2 lignes, colonne-major |
| Screen33 | `xgHW3` | Horizontale, `WrapCount` 3, 24 items, taille 100, pad 0, 400×180 | ✅ relevé (lot 2e) : 3 lignes, colonne-major |
| Screen33 | `xgPad` | Verticale, `ShowNavigation`, pad 10, step 1, 8 items, taille 100, 250×185 | ✅ relevé (lot 2d) : pas = (taille+pad)×step |
| Screen33 | `xgStep` | Verticale, pad 0, step 2, 12 items, taille 60 | ✅ relevé (lot 2d) : 2 crans, calé grille |
| Screen33 | `xgPS` | Verticale, pad 10, step 2, 12 items, taille 60 | ✅ relevé (lot 2d) : idem avec pad |
| Screen33 | `xgHN` | Horizontale, nav, pad 10, step 2, 10 items, taille 100, 400×120 | ✅ relevé (lot 2d) : idem en horizontal |
| Screen33 | `xgFL` | `SocialFeed` flexible, 50 items, hauteurs variées (`AutoHeight`), 320×400 | ✅ relevé (lot 2f) : estimation + ancrage scroll |
| Screen33 | `xgVH` | Variante `VariableHeight`, 50 items, hauteurs variées, 320×400 | ✅ relevé (lot 2f) : rendue en vertical |
| Screen34 | `xdtE` | `DataTable` avec `Items` vide, 600×200 | ✅ relevé (lot 3b) : NoDataText 14px centré, ligne sous l'en-tête |
| Screen34 | `xdtW` | `DataTable` 900 de large, colonnes `AutoWidth` faux (100 / 300 / 200) | ✅ relevé (lot 3b) : dernières colonne = complément (500/485) |
| Screen34 | `xmdgS` | `ModernDataGrid`, `SelectMultiple` faux, 8 lignes | ✅ relevé (lot 3b) : radios ronds |
| Screen24 | `xBlankItem` | Bouton `Set(gI, Blank()); EditForm(FxF)` | ➕ placeholder relevé (lot 7b) : centré, 24px gris ; « Aucun élément » = message DataGrid vide, pas du form |
| Screen35 | `xcmM` | ComboBox multi (`DisplayFields`/`SearchFields` = Value), 5 éléments choisis sur 7, 250 de large | ✅ géométrie (lot 10) ; liste vide résolue via `ComboBox1` Table+Name |
| Screen35 | `xcmS` | ComboBox simple configuré | ✅ volet relevé (lot 10) : 330×444 ; ⚠️ texte options vide |
| Screen35 | `xcCB`, `xcTG` | CheckBox et Toggle, Hover/Pressed distincts | survol ✅ ; appui ✅ (lot 8d) |
| Screen35 | `xcBT` | Bouton `HoverColor` rouge, `PressedColor` bleu, fonds identiques au normal | survol ✅ ; appui ✅ (lot 8d) : texte rouge/bleu |
| Screen35 | `xcRH` | Radio `Layout.Horizontal` | ✅ espacement relevé (lot 10) : pitch 78 |
| Screen35 | `xcSV`, `xcSH` | Slider vertical et horizontal, `HandleSize` 42 (`xcSH` : `ShowValue`) | ✅ poignée 42×42 relevée (lot 10) ; bulle de valeur ✅ |
| Screen35 | `xicR`, `xicN`, `xicP`, `xicD`, `xicV`, `xicA` | Icône `ArrowRight` fond vert clair : `Rotation` 45, boîte 120×40, `PaddingLeft` 20 / `PaddingTop` 10, `Disabled`, `View`, `AccessibleLabel` | ✅ relevé (lot 10) : grisage blanc cassé, centrage, aria-label |
| Screen35 | `xhtm` | `HtmlViewer` avec `on*`, `iframe`, `object`, `embed`, `javascript:`, `form`, `svg`, `style`, `link`, `button`, `h1`, `table` | ✅ sanitisation confirmée dans le DOM (lot 10) |
| Screen35 | `xshL`, `xshS`, `xshR`, `xshM`, `xshB`, `xshX`, `xshL2` | Conteneurs blancs 120×80 : `DropShadow` None, Semilight, Regular, Semibold, Bold, ExtraBold, Light | ✅ box-shadow relevés (lot 10) |
| Screen36 | `xrdH`, `xlbH`, `xImgH`, `xrcH`, `xciH`, `xicH` | Radio, ListBox, Image (bordure 4), Rectangle, Circle, Icône avec Hover/Pressed distincts (survol jaune, `HoverColor` magenta, `HoverBorderColor` vert ; appui rouge, `PressedColor` cyan, `PressedBorderColor` bleu) | survol ✅ ; appui ✅ (lot 8e) |
| Screen36 | `xdg` | `DataGrid` avec `Items` (collection locale), colonne `n` ajoutée dans Studio (« Champs ») | ✅ relevé (lot 3c) : en-tête 42, lignes 36, ligne active jaune |
| Screen35 | `xtgL`, `xtgB`, `xtgD`, `xtgDT` | Toggle : `TextPosition` Gauche ; `BorderThickness` 4 ; `Disabled` ; `Disabled` + `Default` vrai | ✅ couleurs/épaisseurs relevées (lot 10) ; Default bascule bien la valeur |

Gestes restants : **aucun**. ✅ Toucher : applique `PressedFill` comme la souris (geste utilisateur, lot 8b). Appui maintenu, clavier Espace, durée de transition, DropDown ouvert, focus ListBox, survol ComboBox, Slider glissé, `Radio` `Align` : ✅ relevés (lots 8e/8f/8g + lot 4).

## Gestes relevés (player, 2026-11-13)

Relevés visuels (captures zoomées, survol réel de la souris) sur les fixtures ci-dessus, **pas de valeurs CSS calculées** : la frame du player est cross-origin pour l'outil Chrome. Les couleurs identifient la propriété appliquée (valeurs posées en fixture).

| Contrôle | Au survol | Verdict |
|---|---|---|
| `Classic/CheckBox` (`xcCB`) | Fond jaune (`HoverFill`) sur **tout le contrôle, libellé compris** ; libellé magenta (`HoverColor`) ; bordure de la case verte (`HoverBorderColor`) | ✅ répond au « quelle partie colore » |
| `Classic/Toggle` (`xcTG`) | Off : la **piste** passe en rouge (`FalseHoverFill`), poignée blanche. On : piste bleue (`TrueHoverFill`), cadre vert (`HoverBorderColor`) autour du contrôle (libellé compris) | ✅ ; cadre vert en off confirmé au CDP (lot 8d) |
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
- **ComboBox multi ouvert** (`xcmM`, 250 de large) : volet de la largeur du contrôle, zone de **pastilles** (fond jaune, « × » à droite) qui passent à la ligne et défilent (barre propre), champ de recherche, puis la liste (lignes vides avec `DisplayFields` Value — **résolu** : `ComboBox1` Table+Name affiche le texte, lot 10) ; hauteur du volet ≈ 515 px locaux. Fermé : texte « 5 éléments » sur fond jaune.
- **Icônes** : `Disabled` rendu en blanc cassé (clair, pas gris foncé), `View` rendu normal ; `Rotation` 45 tourne le glyphe dans la boîte ; boîte 120×40 : glyphe centré à sa taille ; marges 20/10 décalent le glyphe.
- **HtmlViewer** (`xhtm`) : retiré — `iframe`, `object`, `embed`, `svg`, `style`/`link` (sans effet), l'`img` à `src` `javascript:` ; conservé — `p` (`on*` sans effet visible), `a` (texte « js » sans lien visible), `form` + `input` (champ grisé affiché), `button`, `h1`, `table`.
- **Conteneurs** : sept niveaux de `DropShadow` visibles (None, Light, Semilight, Regular, Semibold, Bold, ExtraBold) avec ombres croissantes ; valeurs CSS à lire en CDP.

## Synthèse — état des relevés (handoff)

Tout ce qui est mesurable au player publié est relevé ci-dessus. Les poses Studio sont faites (voir « Fixtures prêtes ») ; le tableau donne l'état de chaque point d'origine (méthode : `.releves/dom.md` ; questions d'origine : `NOUVEAUX-RELEVES-DOM.md`). Les marqueurs ⛔ dans chaque lot renvoient à ces points.

| Écran / contrôle d'origine | Fixture | État |
|---|---|---|
| Screen10 galeries, `WrapCount` horizontal | `xgWH`, `xgHW3` | ✅ relevé (lot 2e) |
| Screen10 galF flexible longue | `xgFL` | ✅ relevé (lot 2f) ; estimation = `TemplateSize` (340) |
| Screen10 galH `VariableHeight` | `xgVH` | ✅ relevé (lot 2f) : rendue en vertical |
| Screen21 Gallery1, pad>0 / `NavigationStep`>1 | `xgPad`, `xgStep`, `xgPS`, `xgHN` | ✅ relevé (lot 2d) |
| Screen14 dtA vide / 900 + `AutoWidth` faux | `xdtE`, `xdtW` | ✅ relevé (lot 3b) |
| Screen14 mdg `SelectMultiple` faux | `xmdgS` | ✅ relevé (lot 3b) |
| Screen24 FxF `Item` blank | `xBlankItem` | ➕ placeholder centré 24px gris (lot 7b) ; « Aucun élément » = message du DataGrid vide (lot 7b), pas du form |
| Screen27 fg focus | `fg` existant | relevé : pas de changement visible (CDP pour confirmer le focus clavier) |
| Screen27 dg avec données | `dg` existant (déjà chargé), `xdg` | `dg` relevé ✅ ; `xdg` ✅ (lot 3c) |
| Screen9 conteneurs `DropShadow` | `xsh*` | ✅ box-shadow relevés (lot 10) |
| Screen12 cCMB configuré, multi | `xcmM`, `xcmS`, `ComboBox1` | ✅ géométrie (lot 10) ; liste vide résolue (Table+Name) |
| Screen12 cCB/cTG Hover distincts | `xcCB`, `xcTG` | survol ✅ ; appui ✅ (lot 8d) |
| Screen13 icônes (`Rotation`, boîte, marges, `DisplayMode`, `AccessibleLabel`) | `xic*` | ✅ relevé (lot 10) |
| Screen12 cHT balises étendues | `xhtm` | ✅ sanitisation confirmée (lot 10) |
| Lot 8b : survol Radio, ListBox, Icon, Image, formes | `xrdH`, `xlbH`, `xicH`, `xImgH`, `xrcH`, `xciH` | survol ✅ ; appui ✅ (lot 8e) |
| Lot 8b : survol ComboBox | `cCMB` | ✅ relevé (lot 8g) : bordure HoverBorderColor |
| Lot 8b : appui maintenu, toucher, clavier, transition, DropDown ouvert | — | gestes restants (CDP) |

**Confirmés** : `Classic/Button` `HoverColor` colore le texte ; `Slider` `ShowValue` = bulle au survol ; `Radio` `Layout` horizontal rend les options en ligne ; `ListBox` : la bordure suit `HoverBorderColor` au survol. **Poses B relevées** : `Radio` `Align` (lot 4), `WrapCount` `VisibleIndex`/`AllItemsCount` (lot 2e), `TemplateSize` flexible (lot 2f), DropDown bas d'écran + texte long (lot 5), ComboBox liste (lot 10). **Tout est relevé, y compris le tactile** (geste utilisateur : applique `PressedFill` comme la souris, lot 8b). **Clos aussi** : Lookup (déprécié, non peuplable) ; « Aucun élément à afficher » = message du **DataGrid vide** (24px noir centré, lot 7b), pas du formulaire (Item blank → chargement) ; Attachments/AddMedia avec données ✅ (lot 9) ; estimation flexible = `TemplateSize` (lot 2f) ; `HoverFill`/`HoverColor` DataGrid ✅ (lot 7b).
