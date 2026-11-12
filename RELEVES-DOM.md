# Relevés DOM du player

Mesures qui demandent d'évaluer du JavaScript **dans l'iframe du player** (`#fullscreen-app-host`, origine `runtime-app.powerplatform.com`). Elles complètent [RELEVES-STUDIO.md](RELEVES-STUDIO.md) (relevés faits en formule), dont elles reprennent les titres de section.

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

## Form / DataCard

Écran `Screen11`. `Form1` sur `Tâches pp` (cartes Projet, Version Number, Titre requis), labels de lecture à droite, boutons NewForm / EditForm / ViewForm / SubmitForm / ResetForm / Item=First. Cliquer d'abord « Item=First ».

À relever :

| Mesure | Détail |
|---|---|
| Structure | `dump('Form1')` : grille des cartes (`display`, colonnes), marges entre cartes |
| Look par mode | Edit / View / New : zone de saisie Titre (bordure, fond), liste Projet ; en View : apparence des zones (blanches sans bordure à l'œil) |
| Erreur | après SubmitForm à vide en New : couleur et taille du message, bordure rouge (épaisseur), bandeau global (structure, rôle `alert` ?) |
| Accessibilité | rôle et nom de `Form1`, des cartes ; `aria-required` sur Titre ; `aria-invalid` et lien au message d'erreur ; `aria-live` du message (`Live.Assertive` dans le YAML) ; ordre de tabulation |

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

## Icônes

Écran `Screen13` : les 180 valeurs de l'énumération `Icon` (liste du catalogue `canvas/reference/controls.json`), un `Classic/Icon` 64×64 chacune, nommé `ic<Nom>` (`icAdd`, `icAddDocument`…).

À relever : pour chaque icône, le SVG rendu par le player (`viewBox`, `path d`, `fill`), extrait en masse par :

```js
copy(JSON.stringify([...document.querySelectorAll('[data-control-name^="ic"] svg')].map(s => ({name: s.closest('[data-control-name]').getAttribute('data-control-name'), viewBox: s.getAttribute('viewBox'), paths: [...s.querySelectorAll('path')].map(p => p.getAttribute('d'))}))));
```


## DataTable et ModernDataGrid

Écran `Screen14`. `dtA` (DataTable) et `mdg` (ModernDataGrid), 30 lignes en mémoire.

| Mesure | Détail |
|---|---|
| `dtA` | structure (`table` ? `div` + `role="grid"`), largeur réelle des colonnes (`AutoWidth` true, `Width` 198 lu), séparateurs d'en-tête, surlignage sélection/survol, rôle et `aria-selected` des lignes, clavier (flèches, Entrée) |
| `mdg` | pourquoi les cellules sont vides (contenu DOM des cellules) ; ordre des colonnes dans le DOM ; rendu Fluent (classes `fui-*`) ; case « tout » ; tri : `aria-sort` ; sélection : `aria-selected` / `aria-checked` |
