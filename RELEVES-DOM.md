# Relevés DOM du player

Mesures qui demandent d'évaluer du JavaScript **dans l'iframe du player** (`#fullscreen-app-host`, origine `runtime-app.powerplatform.com`). Elles complètent [RELEVES-STUDIO.md](RELEVES-STUDIO.md) (relevés faits en formule), dont elles reprennent les titres de section.

## Conditions du relevé

- **Date** : 2026-11-12
- **Player** : URL ci-dessous, app « Relevés » publiée, environnement gd-dev « Développement ». Bandau « ancienne version » : non apparu (seulement l'avis « Developer environment »).
- **Fenêtre** : Chrome 1920×911 (viewport), iframe player 1920×863, `devicePixelRatio` 1, fr-FR.
- **Échelle** : écran rendu 1534,97 px de large pour 1366 px d'app → facteur **1,12370** (`getBoundingClientRect().width / 1366`). Toutes les tailles « px d'app » = px écran ÷ 1,12370.
- **Méthode** : cible iframe `runtime-app.powerplatform.com` attachée en CDP (`Target.attachToTarget`), `Runtime.evaluate` / `callOnTarget`. `data-control-name` **présent** sur tous les contrôles. Clics via le `<button>` interne (`el.querySelector('button').click()`), pas le wrapper `div` (le wrapper ne déclenche pas la navigation).
- **Verdicts** : ✅ confirmée · ❌ contredite · ➕ comportement nouveau · ⛔ non relevé.

## Consignes pour l'agent qui relève

- **App** : « Relevés », environnement gd-dev « Développement », player publié : `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/ce1172ca-98be-42b4-a415-cf4c7c87a618`. Si le bandeau « Vous utilisez une ancienne version » apparaît, cliquer « Actualiser ».
- **Écrans** : l'app démarre sur `Screen8` ; ses boutons « → ScreenN » mènent à chaque écran de relevé. Pas de retour : recharger le player pour revenir à `Screen8`.
- **Conditions** : Chrome maximisé (iframe 1401×852 ce jour), disposition Fixe 1366×768 mise à l'échelle, fr-FR. Noter le facteur d'échelle (`getBoundingClientRect` de l'écran / 1366) et ramener les tailles en px d'app.
- **Repérage d'un contrôle** : `document.querySelector('[data-control-name="<nom>"]')`. Si cet attribut n'existe pas, le noter dans le rapport et repérer le contrôle par son texte ; ne pas deviner.
- **Look** : pour chaque élément, `getComputedStyle` (`font-family`, `font-size`, `font-weight`, `color`, `background-color`, `border-*`, `border-radius`, `padding-*`, `box-shadow`, `outline`), et les états normal / hover / pressed (`:active`) / focus (Tab) / disabled. Pour forcer un état sans souris : DevTools « Force element state », sinon évènements `pointerover`/`pointerdown`.
- **Accessibilité** : `role`, `aria-*`, `tabindex`, nom accessible (onglet Accessibility de DevTools), ordre réel de tabulation (Tab répété, `document.activeElement`).
- **Rapport** : compléter ce fichier sous chaque section, à la suite de « À relever », avec le snippet exact, la sortie brute et le verdict (✅ ❌ ➕ ⛔), comme dans RELEVES-STUDIO.md. Aucune proposition de code.

Snippet générique d'extraction (à coller dans la console, contexte de l'iframe) :

```js
const pick = (el, props) => { const s = getComputedStyle(el); return Object.fromEntries(props.map(p => [p, s.getPropertyValue(p)])); };
const look = ['font-family','font-size','font-weight','color','background-color','border-top-width','border-top-style','border-top-color','border-radius','padding-top','padding-right','padding-bottom','padding-left','box-shadow','outline','width','height'];
const dump = (name) => { const el = document.querySelector(`[data-control-name="${name}"]`); if (!el) return name + ': introuvable';
  const all = [el, ...el.querySelectorAll('*')];
  return all.map(e => ({tag: e.tagName, cls: e.className?.toString().slice(0,80), role: e.getAttribute('role'), aria: [...e.attributes].filter(a => a.name.startsWith('aria-') || a.name === 'tabindex').map(a => a.name + '=' + a.value).join(' '), rect: (r => [r.x, r.y, r.width, r.height].map(Math.round).join(','))(e.getBoundingClientRect()), ...pick(e, look)})); };
copy(JSON.stringify(dump('NOM'), null, 1));
```

## GroupContainer

Écran `Screen9`. Contrôles : `cH` (auto horizontal, enfants `h1`–`h3`), `cV` (auto vertical, `v1`–`v3`), `gGrid` (grille, `gR1`–`gR3`), `gGrid2` (grille, `gP1`–`gP3`), `Container1` (manuel inséré par le menu), `Container2` / `Container3` (auto insérés), `Container4` (grille insérée). Les boutons « Pas » / « Lire » / « Go » pilotent `cH`/`cV` (voir RELEVES-STUDIO.md).

À relever :

| Mesure | Détail |
|---|---|
| Structure DOM | `dump('cH')`, `dump('gGrid')`, `dump('Container1')` : éléments, classes, `display` (flex/grid ?), styles du conteneur (fond, bordure 0, rayon 4, ombre `DropShadow.Light`) |
| Ombre | `box-shadow` exacte de `Container1` (`DropShadow` = light par défaut) |
| Débordement | config « scroll fp 1 1 1 » (bouton Pas jusqu'au libellé, l'étiquette en bas de l'écran l'affiche) : `overflow-x` de `cH`, épaisseur de la barre, `scrollWidth`/`clientWidth` |
| Accessibilité | `role` et nom accessible de `cH`, `gGrid`, `Container1` ; ordre de tabulation des boutons dans un conteneur (en poser si besoin : non fait) |

### Relevé (2026-11-12)

Snippet : dump DOM via `pp-dump.js` (équivalent du snippet générique, `return JSON.stringify(...)` au lieu de `copy()`), props calculées dont `display`, `flex-*`, `grid-template-*`, `gap`, `overflow-*`. Pilotage des configs : `btnGcGo` (initialise `cfgs` + auto-run), attendre la fin (`lblGcLive` = « jcCenter gap10 »), puis `btnGcStep` jusqu'à « scroll fp 1 1 1 » (config 18).

**Structure DOM** — chaque `GroupContainer` est imbriqué ainsi :

```
div[data-control-name]            position:absolute; display:flex
└─ div.appmagic-borderfill-container   ← styles visuels (fond, bordure, rayon, ombre, overflow:hidden)
   └─ div.appmagic-border-inner
      └─ div (anonyme, sans classe)    ← conteneur de défilement si Overflow=Scroll (overflow:auto)
         └─ div.appmagic-group[.appmagic-autolayout .horizontal|.vertical]   ← le layout réel
            └─ enfants (rectangles = div.appmagic-svg > svg > g > polygon×2, aria-hidden=true)
```

Styles calculés bruts (px d'app) :

| Contrôle | `.appmagic-group` | `grid-template` / `flex` | `gap` | `padding` |
|---|---|---|---|---|
| `cH` (auto horizontal) | `display:flex` | `flex-direction:row` | `0px` | `0px` |
| `cV` (auto vertical) | `display:flex` | `flex-direction:column` | `0px` | `0px` |
| `gGrid` (grille collée) | `display:grid` | `grid-template-columns:90px 90px 90px 90px` ; `rows:88px 88px` | `8px` | `8px` |
| `Container1` (manuel) | `display:block` (pas de classe autolayout) | — | — | `0px` |
| `Container2` (auto H inséré) | `display:flex` | `row` | `0px` | `8px` |
| `Container3` (auto V inséré) | `display:flex` | `column` | `0px` | `8px` |
| `Container4` (grille insérée) | `display:grid` | `columns:115px 115px 115px 115px` | `8px` | `8px` |

- ✅ L'auto-layout est du **vrai flexbox CSS** (`display:flex`), la grille du **vrai CSS grid** (`display:grid`) — confirme le modèle flexbox de RELEVES-STUDIO. Cellules `gGrid` 90×88 = calcul STUDIO ((400−16−24)/4, (200−16−8)/2). `Container4` : (500−16−24)/4 = 115.
- Enfants rectangles rendus en **SVG** (`polygon`), `aria-hidden=true`.

**Ombre** — `box-shadow` exacte sur `.appmagic-borderfill-container` (identique sur `cH`, `gGrid`, `Container1/2/3/4`) :

```
rgba(0, 0, 0, 0.14) 0px 1px 2px 0px, rgba(0, 0, 0, 0.12) 0px 0px 2px 0px
```

✅ C'est `DropShadow.Light`. Avec `border-radius:4px`, `border-top-width:0px`, `background-color:rgba(0,0,0,0)` (Fill transparent). Le wrapper et `.appmagic-group` ont `box-shadow:none` ; l'ombre est portée par le seul `.appmagic-borderfill-container`.

**Débordement** (config « scroll fp 1 1 1 », enfants 150/150/150, total 450 > 400) :

| Élément | `overflow-x` | `scrollWidth` | `clientWidth` | `offsetHeight` | `clientHeight` |
|---|---|---|---|---|---|
| `.appmagic-borderfill-container` | `hidden` | 400 | 400 | 100 | 100 |
| div anonyme (scroll) | **`auto`** (`overflow-y:auto` aussi) | **450** | **400** | 100 | **85** |
| `.appmagic-group` | `visible` | 450 | 400 | 85 | 85 |

- ✅ Le défilement est porté par un **div anonyme sans classe** inséré entre `.appmagic-border-inner` et `.appmagic-group`, `overflow:auto` sur les deux axes. Le `borderfill-container` reste `overflow:hidden`.
- **Barre de défilement native Chrome** : `scrollbar-width:auto`, `scrollbar-color:auto`, aucun style `::-webkit-scrollbar` (track/thumb transparents, `width/height:auto`). Épaisseur = `offsetHeight − clientHeight` = **15 px d'app** (≈ 16,9 px écran). `offsetHeight`/`clientHeight`/`scrollWidth` sont en px locaux (d'app), insensibles au transform d'échelle ; seul `getBoundingClientRect` est en px écran. Barre horizontale présente (`scrollWidth>clientWidth`), pas de verticale (`scrollHeight==clientHeight==85`). La barre horizontale réduit la hauteur utile du contenu à 85 px d'app.

**Accessibilité** :

| Contrôle | `role` | `aria-label` | `tabindex` |
|---|---|---|---|
| `cH`, `gGrid`, `Container1` (wrapper et `.appmagic-group`) | `null` | `null` | `null` |

- ➕ Les conteneurs ne portent **aucun rôle ARIA, nom accessible ni tabindex** : non exposés comme groupe/landmark à l'arbre d'accessibilité. Enfants rectangles `aria-hidden=true`.
- **Ordre de tabulation des boutons dans un conteneur** (posé par l'utilisateur : `Container5`, Screen21, manuel `display:block`, contenant `Button2/3/4`) : les 3 boutons sont des `<button>` natifs `tabindex=0`. Tab depuis Button2 → **Button3 → Button4** (ordre du DOM, contrôle par contrôle). Le conteneur lui-même reste sans rôle/tabindex (cf. ci-dessus) : il n'ajoute pas d'étape de tabulation.

## Gallery

Écran `Screen10`. Contrôles : `galA` (verticale, 50 lignes, label `lblA` + bouton `btnA` par ligne), `galB` (verticale, `Default` ligne 5), `galH` (horizontale, 10 éléments), `galF` (flexible, 4 lignes de hauteurs différentes, `lblF` + `btnF`). Boutons « Items 40 / 50 / 10 » à droite.

À relever :

| Mesure | Détail |
|---|---|
| Structure | `dump('galA')` : conteneur de défilement, élément par ligne, `overflow`, barre de défilement (épaisseur, couleur, visible au repos ou au survol) |
| Hauteur rendue des lignes | `galF` : `getBoundingClientRect().height` de chaque ligne ; formule : `lblF.Height` 52 / 93 / 135, bouton de 24 dessous, `TemplatePadding` 5 ; écart rendu ≈ 122 / 163 px d'app, à expliquer |
| Ligne sélectionnée | style de la ligne sélectionnée vs les autres (fond, bordure) dans `galA` : aucun style de sélection posé dans le YAML |
| Accessibilité | `role` de la galerie (`list` ?), `aria-label`, `role` d'une ligne (`listitem` ?), `aria-posinset` / `aria-setsize`, `tabindex` d'une ligne ; Tab : ligne par ligne ou contrôle par contrôle ; Entrée sur une ligne : `Selected` change-t-il, `OnSelect` part-il (le label `lblA.Text` ne le dit pas : lire `galA.Selected.Value` dans le label `lp9` en bas de l'écran) |
| Navigation | aucune galerie avec `ShowNavigation: true` posée ; si besoin, la poser et relever les flèches |

### Relevé (2026-11-12)

**Structure** (`galA`, verticale 300×400, 50 lignes) :

```
div[data-control-name=galA]
└─ .appmagic-borderfill-container        overflow:hidden
   └─ .appmagic-border-inner
      └─ .container_w3lqqm.accessibility-container
         └─ .appmagic-gallery.vertical
            └─ .virtualized-gallery      role="list" aria-label="Galerie" ; overflow-y:auto, overflow-x:hidden
               └─ .react-gallery-items-window
                  └─ .virtualized-gallery-item   role="listitem" (× lignes rendues)
                     └─ .canvasContentDiv > .container_1f0sgyp > lblA / btnA
```

- ➕ **Virtualisation** : 50 items mais **3 lignes seulement dans le DOM** (fenêtre visible). `scrollHeight` = 14255 px d'app = 50 × 285 + 5 (pas de 285 = `TemplateHeight` 280 + `TemplatePadding` 5 ; premier offset 5). Largeur de ligne 290 = 300 − 2×5.
- **Barre de défilement** : native Chrome (`scrollbar-width:auto`, aucun `::-webkit-scrollbar` custom), épaisseur `offsetWidth − clientWidth` = 300 − 285 = **15 px d'app**, visible au repos (barre classique, pas overlay).
- `galH` (horizontale) : `.appmagic-gallery.horizontal`, `overflow-x:auto` / `overflow-y:hidden`, 3 items rendus sur 10, même rôle `list`.

**Hauteur rendue des lignes `galF`** (flexible, 4 lignes) — px d'app :

| Ligne | `lblF.Height` | bouton | hauteur ligne DOM | pas jusqu'à la suivante |
|---|---|---|---|---|
| 1 | 52 | 24 | 77 | **81** |
| 2 | 93 | 24 | 118 | **122** |
| 3 | 135 | 24 | 160 | **164** |
| 4 | 156 | 24 | 181 | (185) |

- ✅ **Pas = `lblF.Height` + 24 (bouton) + 5 (`TemplatePadding`)**. `scrollHeight` 552 = 81+122+164+185. Hauteur de ligne = contenu + 1 (arrondi), espacement inter-lignes 4, somme = 5.
- ❌ Le « rendu dépasse le contenu d'environ 46 px » de RELEVES-STUDIO : artefact de capture (décalage d'une ligne — 122 est le pas de la ligne 2, pas de la 1). L'excédent réel est `TemplatePadding` = **5 px**.
- `TemplateHeight` reste nominal en formule (`lp21` : `f.th=340`) alors que le DOM dimensionne chaque ligne au contenu.

**Ligne sélectionnée** (`galA`, ligne 1 sélectionnée au chargement) : `background-color:rgba(0,0,0,0)`, bordure 0, identique aux lignes non sélectionnées. ➕ **Aucun style visuel de sélection** (rien de posé dans le YAML) ; la sélection n'est exposée que par le **nom accessible** : `pa-gallery-label-N` = « Élément N. Sélectionné. » vs « Élément N » (élément `opacity:0`, `font-size:2px`, `pointer-events:none`, couvrant la ligne, ciblé par `aria-labelledby`).

**Accessibilité** :

| Élément | rôle | attributs |
|---|---|---|
| `.virtualized-gallery` | `list` | `aria-label="Galerie"` (générique, pas le nom du contrôle) |
| `.virtualized-gallery-item` | `listitem` | `aria-labelledby=pa-gallery-label-N`, `aria-posinset=N`, `aria-setsize=50` (total réel malgré la virtualisation), **pas de tabindex** |
| `btnA` (`<button>`) | bouton natif | `tabindex=0` |
| `lblA` | `presentation` | — |

- **Tab** : contrôle par contrôle (btnA ligne 1 → btnA ligne 2 → …), pas ligne par ligne (lignes non focalisables).
- ➕ **Entrée sur le bouton focalisé ne déclenche pas `OnSelect`** (testé 2×, aucun évènement) ; **Espace le déclenche** (`child:2/2`). Contrairement au bouton HTML natif (Entrée + Espace).
- Clic zone vide ligne 2 : `a.sel=2`, `ev=gal:2/` ✅ (OnSelect galerie). Clic btnA ligne 1 : `a.sel=1`, `ev=… child:1/1` ✅ (Selected déjà sur sa ligne, OnSelect galerie non parti).
- `galB` (`Default` ligne 5) : `scrollTop` 580 px d'app, lignes 3–7 rendues, ligne 5 « Élément 5. Sélectionné. », `b.sel=5`, `b.vi=5` ✅.
- IDs `pa-gallery-label-N` globaux à l'écran (galA 1–3, galB 4–8…).
- **`ShowNavigation`** (posé par l'utilisateur sur `Gallery1`, Screen21, publié) : boutons de navigation natifs `<button class="appmagic-gallery-navigation-button">`, sans attribut `role`, `aria-label` « **Afficher les éléments suivants** » / « **Afficher les éléments précédents** ». En haut (`scrollTop` 0) : seul « suivants » visible ; un clic → `scrollTop` 0 → **104** (un `TemplateSize`, `NavigationStep` 1) et « précédents » apparaît. `scrollHeight` 312 / `clientHeight` 185.

## Form / DataCard

Écran `Screen11`. `Form1` sur `Tâches pp` (cartes Projet, Version Number, Titre requis), labels de lecture à droite, boutons NewForm / EditForm / ViewForm / SubmitForm / ResetForm / Item=First. Cliquer d'abord « Item=First ».

À relever :

| Mesure | Détail |
|---|---|
| Structure | `dump('Form1')` : grille des cartes (`display`, colonnes), marges entre cartes |
| Look par mode | Edit / View / New : zone de saisie Titre (bordure, fond), liste Projet ; en View : apparence des zones (blanches sans bordure à l'œil) |
| Erreur | après SubmitForm à vide en New : couleur et taille du message, bordure rouge (épaisseur), bandeau global (structure, rôle `alert` ?) |
| Accessibilité | rôle et nom de `Form1`, des cartes ; `aria-required` sur Titre ; `aria-invalid` et lien au message d'erreur ; `aria-live` du message (`Live.Assertive` dans le YAML) ; ordre de tabulation |

### Relevé (2026-11-12)

Après clic « Item=First » (`bItem`) : `fp0` mode=0, `fp1` dm=edit, `fp2` valid=true, `fp7` upd=Cadrage : rel_001, `fp8` cols=? (illisible), `fp9/10` 800×500.

**Structure** — px d'app :

```
div[data-control-name=Form1]          display:flex ; 800×500
└─ .powerapps-form.form_ctz3yu        display:block   ← PAS de CSS grid
   └─ .powerapps-form-item.formItem_1qwr9le   (hauteur 0)
      └─ div[data-control-name=<carte>]   position:absolute ; 266×99
         └─ .appmagic-typed-card.card_c5uw0h   display:block
            ├─ DataCardKey   (label, padding 5px)   offset carte (30,10), 206×34
            ├─ DataCardValue                        offset (30,49), 206×40
            └─ ErrorMessage  (label)                offset (30,89), 206×10
```

| Carte | X (px d'app, écran) | Y | Largeur | Hauteur |
|---|---|---|---|---|
| `Projet_DataCard1` | 211,32 | 40 | 266 | 99 |
| `Version Number_DataCard1` | 477,32 | 40 | 266 | 99 |
| `Titre_DataCard1` | 743,32 | 40 | 266 | 99 |

- ➕ La disposition n'est **pas une grille CSS** : `.powerapps-form` est `display:block`, les cartes sont `position:absolute`, placées à `index_colonne × 266` (pas 266, **marge 0** entre cartes ; 3×266 = 798 sur 800). Confirme le « X = index de colonne » du YAML converti en pixels.
- Offsets internes conformes au YAML : DataCardKey (30,10), DataCardValue Y = 10+34+5 = 49, ErrorMessage Y = 49+40 = 89.

**Look par mode** (styles calculés sur `.appmagic-borderfill-container`) :

| Mode | Titre (`DataCardValue3`) | Projet (`DataCardValue1`) | Version Number (`DataCardValue2`) |
|---|---|---|---|
| Edit | fond `rgb(255,255,255)`, bordure **2px solid `rgb(89,0,0)`**, rayon 0 | bordure 2px solid `rgb(89,0,0)`, fond transparent | bordure 0, fond transparent (carte vue) |
| View | fond blanc, **bordure 0** | bordure 0, transparent | bordure 0, transparent, valeur en label DIV |
| New | champs vides, étoile présente | — | — |

- ✅ View = zones blanches sans bordure (Titre) / transparentes (autres). `StarVisible2` en View : rect **0×0** (`visibility:visible`, « * » encore dans le DOM) — l'étoile disparaît par la taille, pas par `Visible`.
- ➕ **Tailles de police en points** : le `Size` Power Apps est écrit en `pt` dans le DOM (`font-size:13pt` → **17,33 px**, `14pt` → **18,67 px** ; conversion ×4/3). `ErrorMessage` `Size:14` → 18,67 px.

**Erreur** (`NewForm` + `SubmitForm` à vide) : `fp2` valid=false, `fp5` errkind=**11**.

| Élément | Rendu |
|---|---|
| Bordure Titre | **2px solid `rgb(255,0,0)`** (rouge pur `Color.Red`) |
| `ErrorMessage2` | « Titre est obligatoire. », couleur `rgb(168,0,0)`, 18,67 px (14 pt), `font-weight:600` |
| `aria-live` du message | `assertive`, `aria-atomic=true` |
| Bandeau global | ⛔ **absent du player publié** : aucun `role=alert`/`alertdialog` ni texte du bandeau rendu, ni dans l'iframe ni dans la coquille `apps.powerapps.com` (recherche par texte + rôle). Le bandeau décrit dans RELEVES-STUDIO (aperçu Studio) ne se reproduit pas ici. |

- L'erreur persiste après repassage en Edit (`fp4` garde le message) — conforme STUDIO.

**Accessibilité** :

| Élément | rôle / attributs |
|---|---|
| `Form1` | aucun `role`, aucun `aria-label` |
| Titre `<input>` | nom accessible via **`title="Titre"`** ; `maxlength=100`, `tabindex=0` ; **pas d'`aria-required`** (malgré `Required:true`), **pas d'`aria-invalid`** (même en erreur), **pas d'`aria-describedby`** (non lié au message) |
| Projet (ComboBox) | **`role=button`** (pas `combobox`), `aria-expanded=false`, `aria-haspopup=dialog`, `title=Projet`, `aria-describedby=react-combobox-view-0-instructions`, `tabindex=0` |
| `DataCardKey` (labels) | `role=presentation`, non associés aux champs |
| `ErrorMessage` | `aria-live=assertive`, `aria-atomic=true`, **pas d'`id`** (donc pas de lien `describedby` possible) |

- ➕ Lacunes a11y notables : champ requis sans `aria-required`, erreur sans `aria-invalid` ni lien `aria-describedby` vers le message ; le message est annoncé via `aria-live` seul.
- **Ordre de tabulation** (DOM, `tabindex=0`) : Projet → Titre → bouton « Effacer la valeur » (`aria-label`, masqué tant que non pertinent) ; Version Number (vue) non focalisable.

## Classiques restants

Écran `Screen12`. Contrôles : `cDD` (DropDown a/b/c), `cCB` (CheckBox), `cTG` (Toggle), `cRD` (Radio x/y/z), `cSL` (Slider), `cDP` (DatePicker), `cCMB` (ComboBox p/q/r), `cRT` (Rating), `cLB` (ListBox l1/l2/l3), `cTM` (Timer), `cHT` (HtmlViewer), `cCI` (Circle), `cAR` (Arrow). Labels de lecture `lc0`–`lc12` à droite (compteurs d'évènements `n=`).

À relever, pour chaque contrôle : `dump('<nom>')` à l'état normal, puis hover, pressed, focus (Tab), et disabled si on pose `DisplayMode: =DisplayMode.Disabled` sur une copie.

| Contrôle | En plus |
|---|---|
| `cDD` | liste ouverte : structure, rôle (`listbox` ? `option` ?), `aria-selected`, fond jaune de la zone ouverte (couleur exacte) ; nom accessible composé (« étiquette. valeur » ?) |
| `cCB`, `cTG` | rôle (`checkbox` / `switch`), `aria-checked` ; libellé rogné « tivée » du Toggle (largeur du libellé) |
| `cRD` | rôle `radiogroup` / `radio`, flèches clavier dans le groupe, `RadioSize` 40 rendu |
| `cSL` | rôle `slider`, `aria-valuenow/min/max`, affichage de `ShowValue` ; **glissé à la main** : nombre d'`OnChange` (label `lc4`, `n=`) pendant un glissé de bout en bout |
| `cDP` | calendrier ouvert : structure, rôle `dialog` / `grid`, jour courant, focus ; champ fermé : `readonly` (`IsEditable` false) |
| `cCMB` | pourquoi « Item 1… » s'affiche (texte rendu dans le DOM vs `Items` = p / q / r) ; étiquettes de sélection ; recherche ; rôle `combobox`, `aria-expanded` |
| `cRT` | étoiles : SVG ou police, couleurs pleine/vide ; **survol** : `Value` change-t-il (label `lc7`) |
| `cLB` | rôle `listbox`, `aria-multiselectable`, rendu sélectionné |
| `cTM` | rôle, nom accessible, texte affiché pendant le décompte |
| `cHT` | DOM rendu de `HtmlText` : `<script>` retiré ?, `style` inline gardé ?, `<img>` chargée ?, `<a>` : `target`, clic ; barre de défilement |
| `cCI`, `cAR` | forme (SVG ? `border-radius` ?), chemin de la flèche |

### Relevé (2026-11-12)

Thème moderne `OrLibre` (Primary `#796618` = `rgb(121,102,24)`). Bordures des contrôles `rgb(61,52,19)` (olive foncé). Tailles de police en **points** (`13pt` = 17,33 px ; cf. Form).

**État normal — rôle / structure / look** :

| Contrôle | Rôle / attributs clés | Structure / rendu |
|---|---|---|
| `cDD` DropDown | `role=button`, `aria-haspopup=listbox`, `aria-expanded`, **`aria-label=". a"** (nom composé « étiquette. valeur », étiquette vide) | bordure 2px `rgb(61,52,19)` ; chevron SVG `polygon` |
| `cCB` CheckBox | **`<input type=checkbox>` natif**, `tabindex=0`, pas de rôle wrapper | coche SVG `polygon` ; bordure 0 au repos |
| `cTG` Toggle | **`role=switch`**, `aria-checked=false`, `aria-describedby=…label`, `tabindex=0` | libellé « Désactivée » largeur fixe **40 px d'app** → rogné (« tivée »), nom accessible complet |
| `cRD` Radio | **`role=radiogroup`** (`aria-label` vide), 3× `<input type=radio>` natifs, `tabindex=0` | pastille `.appmagic-radio-placeholder` **32 px d'app** (`RadioSize` 40 → 32), SVG `viewBox 0 0 36 36`, cercle fond blanc |
| `cSL` Slider | **`<input type=range>` natif**, `min=0 max=100`, `tabindex=0`, `aria-label` lié à `AccessibleLabel` (null) | `ShowValue` true ; pas de rôle wrapper (slider implicite) |
| `cDP` DatePicker | `role=button`, **`aria-label="12/11/2026. Ouvrir le calendrier pour sé…"`**, `aria-controls=…popup`, `tabindex=0` | `<input type=text>` **`readonly=true`** `tabindex=-1` (`IsEditable` false) ; fond blanc, bordure 2px |
| `cCMB` ComboBox | **`role=button`** (pas `combobox`), `aria-expanded`, `aria-haspopup=dialog`, `aria-describedby=…instructions`, `tabindex=0`, `role=status` | bordure 2px ; chevron SVG |
| `cRT` Rating | **`role=radiogroup`**, 5× `<input type=radio>`, **`aria-label="N sur 5"`**, `title="N sur 5"` | étoiles = **police** (SPAN `filled`/`empty`, `font-family:"Symbols"`, 34 px, couleur `rgb(76,64,21)`), pas SVG |
| `cLB` ListBox | **`role=listbox`**, **`aria-multiselectable=true`**, `tabindex=0` ; options `role=option` | bordure 4px `rgb(90,82,54)` |
| `cTM` Timer | rendu **bouton**, `aria-label="00:00:00"`, région live « Dernier état du minuteur : » | fond Primary `rgb(121,102,24)`, bordure 2px Primary |
| `cHT` HtmlViewer | pas de rôle | `.appmagic-htmlviewer-container > .appmagic-htmlviewer > .appmagic-htmlviewer-div` (`overflow-y:auto`) ; **pas d'iframe** |
| `cCI` Circle | `aria-hidden` | SVG **`ellipse`** rx50 ry50 cx50 cy50, `fill rgba(121,102,24,1)`, `viewBox 0 0 100 100` |
| `cAR` Arrow | `aria-hidden` | SVG **`polygon`** `fill` Primary, `viewBox 0 0 50 50`, points `13.75,22.75 28.15,22.75 21.4,16 28.15,16 38.5,25 28.15,34 21.4,34 28.15,27.25 13.75,27.25` (flèche droite) |

**Comportements spécifiques** :

- **`cDD` liste ouverte** : flyout `role=listbox` (`.dropdown_siena…`, `aria-label=" éléments"`, `aria-activedescendant`), options `role=option`. Sélectionnée « a » : `aria-selected=true`, fond **Primary `rgb(121,102,24)`**, texte blanc ; flyout fond blanc, bordure 2px `rgb(90,82,54)`. (Pas de « jaune vif » sous ce thème : le surlignage est le Primary.)
- **`cSL` glissé** (50 → 98, souris trusted bout en bout) : `lc4` `val=98 n=1` → ✅ **+1 `OnChange` par glissé continu** (confirme STUDIO player).
- **`cDP` calendrier** : bibliothèque **Pikaday** (`.pika-single`, `.pika-lendar` 350 px), `role=dialog`, `<table>` **sans `role=grid`**. Semaine commençant **dimanche** (dim lun mar…) malgré fr-FR. En-tête fond Primary. Focus sur le jour 12 (`aria-label="Thu Nov 12 2026. Sélectionné."`). ➕ **`aria-label` des jours en anglais** (« Sun Nov 01 2026 ») alors que l'UI est en français. Boutons « OK » / « Annuler ».
- **`cCMB` liste ouverte** : flyout `role=dialog` `aria-modal=true` (Fluent `ms-FocusZone`), liste `role=listbox` `aria-multiselectable=true`, recherche `role=searchbox` « Rechercher des éléments ». ➕ **15 lignes vides** (`aria-setsize=15`, `itemTemplateLabel` vide), **pas p/q/r** → confirme l'artefact d'état caché de RELEVES-STUDIO (liste alimentée par les données d'exemple du catalogue, pas par `Items`).
- **`cRT` survol** (5ᵉ étoile, souris trusted) : remplissage visuel des 5 étoiles (aperçu) mais **`Value` reste 3** (`lc7` `val=3`, radio 3 cochée). ✅ conforme STUDIO.
- **`cLB` sélection** (clic l2) : `aria-selected=true`, fond **`rgb(239,201,8)`** (`#EFC908`, jaune vif), texte noir, classe `selected` ; autres lignes fond blanc.
- **`cTM` décompte** : texte « 00:00:17 » + région live « 15 secondes écoulées » (annonces périodiques) ; `Value` en ms, `Text` = écoulé.
- **`cHT` HtmlText** : **`<script>` retiré** ✅ ; **`style` inline gardé** (`<div style="color:red;font-size:30px">`) ✅ ; **`<img>` gardée** (src wikimedia, width 40) ✅ ; **`<a href="https://example.com">` gardé, `target=""`** (pas de `target=_blank`) ; barre de défilement verticale (`overflow-y:auto`).

**États hover / pressed / focus / disabled** :

- ➕ **Méthode** : les états hover/pressed sont **pilotés en JS** (évènements pointeur), **pas par pseudo-classes CSS** — `CSS.forcePseudoState` (`:hover`/`:active`) reste **sans effet** sur tous les contrôles testés. Relevé par évènements souris trusted (`Input.dispatchMouseEvent`).
- `cTM` : Fill normal `rgb(121,102,24)` → **hover `rgb(106,89,23)`** → **pressed `rgb(61,52,19)`** (bordure suit).
- `cDD` : hover bordure `rgb(61,52,19)` → `rgb(90,82,54)` (fond transparent inchangé).
- **Focus** : pas d'`outline` ni `box-shadow` (classe `no-focus-outline`) ; l'indicateur est un **épaississement de bordure** sur `.appmagic-borderfill-container`, couleur `rgb(61,52,19)` : `cCB` **0 → 2px**, `cDD` **2 → 4px** (vérifié blur/focus).
- **Disabled** (Screen12, tous les classiques passés `DisplayMode.Disabled` par l'utilisateur, publié) : gris disabled **`rgb(166,166,166)`** (`#A6A6A6`) pour bordures/texte ; fond disabled **`rgb(244,244,244)`** (`#F4F4F4`) pour les contrôles pleins (`cDP`, `cTM`). `opacity` reste 1 (grisage par couleur, pas par opacité).

| Contrôle | Indicateur disabled | Bordure / texte / fond | Tabindex |
|---|---|---|---|
| `cDD` | `aria-disabled=true` | bordure 2px gris, texte gris | retiré |
| `cCB` | `<input>` `disabled=true` | texte `rgb(84,84,84)` | −1 |
| `cTG` | `switch` `aria-disabled` + `disabled=true` | — | retiré |
| `cRD` | `radiogroup` `aria-disabled`, 3 radios `disabled` | — | retiré |
| `cSL` | `<input>` `disabled=true` | texte `rgb(197,197,197)` | attribut 0, focus bloqué |
| `cDP` | `<input>` `disabled` + `aria-disabled` | fond `#F4F4F4`, bordure 2px gris | −1 |
| `cCMB` | `aria-disabled=true` | bordure 2px gris, texte gris | retiré |
| `cRT` | `radiogroup` `aria-disabled`, 5 radios `disabled` | étoiles `rgb(109,109,109)` | retiré |
| `cLB` | `listbox` `aria-disabled=true` | bordure 2px gris | retiré |
| `cTM` | `<button>` `disabled=true` | fond/bordure `#F4F4F4`, texte gris | attribut 0, focus bloqué |
| `cHT` | classe `disabled` seule | contenu/couleurs inchangés, pas d'`aria-disabled` | — |
| `cCI` | aucun | **fill inchangé** (Primary) | — |
| `cAR` | aucun attribut | **fill `rgba(119,119,119,0.5)`** (grisé ~50 %) | — |

- ✅ Interaction bloquée : clic `cDD` n'ouvre pas (`aria-expanded` reste false) ; `cSL`/`cTM` non focalisables (le `disabled` natif bloque le focus malgré `tabindex=0`).
- ➕ Formes : `DisplayMode.Disabled` agit sur **Arrow** (grisé ~50 %) mais **pas sur Circle** (fill inchangé).

## Icônes

Écran `Screen13` : les 180 valeurs de l'énumération `Icon` (liste du catalogue `canvas/reference/controls.json`), un `Classic/Icon` 64×64 chacune, nommé `ic<Nom>` (`icAdd`, `icAddDocument`…).

À relever : pour chaque icône, le SVG rendu par le player (`viewBox`, `path d`, `fill`), extrait en masse par :

```js
copy(JSON.stringify([...document.querySelectorAll('[data-control-name^="ic"] svg')].map(s => ({name: s.closest('[data-control-name]').getAttribute('data-control-name'), viewBox: s.getAttribute('viewBox'), paths: [...s.querySelectorAll('path')].map(p => p.getAttribute('d'))}))));
```

### Relevé (2026-11-12)

**180/180 icônes extraites** vers [`canvas/reference/icons-rendered.json`](canvas/reference/icons-rendered.json) (222 Ko ; `icAdd` → `icZoomOut`). Snippet adapté : `return JSON.stringify(...)` + écriture fichier (au lieu de `copy()`), capture `path/polygon/circle/rect` avec `d`/`points`/attributs géométriques et **`fill` calculé** (pas seulement `path`).

| Mesure | Valeur |
|---|---|
| Rendu | chaque `Classic/Icon` = un `<svg>` (180/180), `aria-hidden` |
| `viewBox` | ➕ **non uniformes** : 30 valeurs distinctes ; majoritaires `0 0 32 32` (83), `0 0 24 24` (33), `0 0 32 28` (10) ; contrôle posé en 64×64 mais `viewBox` intrinsèque variable |
| Formes | `path` **180** (sur 160 icônes ; 20 sans `path`, ex. `icAdd`), `rect` 39, `polygon` 36, `circle` 3 |
| `fill` | **`rgb(76,64,21)`** (255 formes — olive foncé, couleur d'icône du thème, ≠ Primary `rgb(121,102,24)`), blanc (2), `none` (1) |

Exemples (sortie brute, points tronqués) :

```json
{ "name": "icAdd", "viewBox": "0 0 32 32", "shapes": [
  { "tag": "polygon", "points": "15,29 17,29 17,17 29,17 29,15 17,15 17,3 15,3 15,15 3,15 3,17 15,17", "fill": "rgb(76, 64, 21)" } ] }
{ "name": "icAddDocument", "viewBox": "0 0 32 32", "shapes": [
  { "tag": "path", "d": "m26.75,9.25l-7,-7h-15v28h22v-21l0,0zm-7,-4.2l4.2,4.2h-4.2v-4.2l0,0zm-13,23.2v-24h11v7h7v17h-18l0,0z", "fill": "rgb(76, 64, 21)" },
  { "tag": "polygon", "points": "16.66,14.65 14.94,14.65 … (croix)", "fill": "rgb(76, 64, 21)" } ] }
```

- ✅ Le player rend les icônes en **SVG vectoriel** (`path`/`polygon`/`rect`/`circle`), pas en police ni image ; le `fill` est porté par les formes (couleur d'icône `rgb(76,64,21)`).
- Le détail complet (`viewBox` + `d`/`points` + `fill` par icône) est dans le JSON référencé.

## DataTable et ModernDataGrid

Écran `Screen14`. `dtA` (DataTable) et `mdg` (ModernDataGrid), 30 lignes en mémoire.

| Mesure | Détail |
|---|---|
| `dtA` | structure (`table` ? `div` + `role="grid"`), largeur réelle des colonnes (`AutoWidth` true, `Width` 198 lu), séparateurs d'en-tête, surlignage sélection/survol, rôle et `aria-selected` des lignes, clavier (flèches, Entrée) |
| `mdg` | pourquoi les cellules sont vides (contenu DOM des cellules) ; ordre des colonnes dans le DOM ; rendu Fluent (classes `fui-*`) ; case « tout » ; tri : `aria-sort` ; sélection : `aria-selected` / `aria-checked` |

### Relevé (2026-11-12)

**`dtA` (DataTable)** — px d'app :

- **Structure** : vrai **`<table role="grid">`**. En-tête = `<table class="dyn-gridHeader">` séparé, **fond Primary `rgb(121,102,24)`** (le remplissage d'en-tête est sur la table d'en-tête, cellules transparentes par-dessus), texte **blanc `rgb(255,255,255)`**. Lignes de données `<tr class="dyn-row">`, cellules `td > div.dyn-container`.
- **Largeur des colonnes** : N **198**, Texte **198**, Date **204** (`AutoWidth` true mais ~198 ; `ld1` : `w=198 aw=true ord=-1` pour les trois).
- **Séparateurs d'en-tête** : `th` `border-right:1px rgb(239,201,8)` (jaune `#EFC908`).
- **Sélection** : ligne 1 au chargement, classe **`dyn-activeRow`**, fond **`rgb(239,201,8)`** (`#EFC908` = `SelectedFill`), texte `rgb(36,36,36)`. ➕ **Pas d'`aria-selected` ni de `role=row` sur les lignes de données** (seule la ligne d'en-tête a `role=row`) : sélection par classe, pas par ARIA.
- **Survol** : fond **`rgb(255,217,41)`** (`#FFD929` = `HoverFill`), classe `hoveredInactiveRow`.
- **Dates** : rendues « **01/01/2026** » (format court jj/mm/aaaa dans le player ; l'aperçu Studio affichait « 1 janvier 2026 »).
- **Clavier** : ➕ conteneur grille focalisable (`tabindex=-1`) mais **les flèches ne déplacent ni la ligne active ni un focus de cellule** (testé évènements trusted + synthétiques, `aria-activedescendant` null) ; un clic sélectionne la ligne mais le focus retombe sur `BODY` (pas de focus de cellule), Entrée sans effet. Navigation clavier non fonctionnelle dans cette configuration.
- `ld0` : `sel=1 hf=#796618ff hc=#ffffffff sf=#efc908ff hov=#ffd929ff fill=#00000000 sz=13` + `NoDataText`.

**`mdg` (ModernDataGrid)** :

- **Structure** : Fluent UI DataGrid, `role=grid`, classes **`fui-DataGrid` / `fui-Table` / `fui-DataGridHeader` / `fui-DataGridRow` / `fui-TableRow`**.
- **Ordre des colonnes** : **Date, Texte, N** (inverse du YAML ✅), largeurs **150/150/150** ✅.
- **Cellules vides** : `role=gridcell`, cellule de donnée = **`div.fui-TableCellLayout` vide** (+ `<span hidden>`) → ✅ confirme l'artefact YAML de RELEVES-STUDIO (jetons `%QUALIFIED_DATACARD_FIELD_VALUE.ID%`), le DOM ne contient aucun texte. Cellules de sélection = `fui-Checkbox` (`fui-DataGridSelectionCell`).
- **Virtualisation** : 30 items, ~8 lignes rendues (9 `role=row` en-tête compris, 9 cases).
- **Case « tout »** : dans la cellule de sélection d'en-tête (`role=gridcell`, pas `columnheader`), `fui-Checkbox` ; après sélection d'une ligne → **`indeterminate=true`** ✅ (état intermédiaire).
- **Tri** : `aria-sort="none"` au repos sur les 3 en-têtes ; clic sur « N » → **`aria-sort="ascending"`** ✅ (les autres restent `none`).
- **Sélection** : clic case d'une ligne → ligne **`aria-selected=true`**, `<input type=checkbox>` natif **`checked=true`** (pas d'attribut `aria-checked`), `ld2` `sel=2 nsel=1 n=1` (`OnChange`). Sélection multiple par cases ✅.
- `ld2` : `sz=14 c=null`, colonnes `150/150/150`.
