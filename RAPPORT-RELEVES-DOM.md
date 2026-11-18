# Rapport de relevés DOM

Passe fine de [RELEVES-DOM.md](RELEVES-DOM.md), mêmes sections et mêmes numéros.

- Date : 18/11/2026. App « Relevés » (gd-dev), player publié.
- Outil : chrome-devtools MCP (navigateur à part, déjà authentifié). Le contenu de l'iframe `runtime-app.powerplatform.com` est atteint par `evaluate_script` en passant en argument un élément de l'iframe (uid du snapshot) : la fonction s'exécute dans le contexte de cette frame. Script de relevé : arbre DOM du contrôle (`[data-control-name]`), styles calculés qui diffèrent du parent, attributs ARIA, boîtes **en px d'app** (relatives à la racine du contrôle, divisées par l'échelle de l'écran, ici 1,098).
- Survol et appui : événements de confiance (`hover`/`click` de chrome-devtools).
- ⚠ Langue : ce navigateur est en anglais, et le player suit (`PowerAppsLanguage=en` malgré `?lang=fr-FR`). Les textes générés par le player (« Open », dates « March 15, 2025 ») sont donc en anglais, alors que les textes et défauts de l'app restent en français. Les géométries et couleurs ne dépendent pas de la langue.

## 2. Clavier et listes des classiques (`scrR2`)

### 2.1 `ListBox`

Cadre 2px `rgb(12, 59, 94)` (`margin: -1px`, boîte 252×302), fond blanc, texte noir 17,33px, `overflow: hidden auto`. La liste `div.appmagic-listboxList` (`role="listbox"`, `aria-multiselectable="true"`, `tabindex="0"`) fait 235 de large (place de la barre de défilement). Les options `div.appmagic-listboxListItem` (`role="option"`, `id` stable `appmagic-listboxList<nom>_<index>`) mesurent **235×40,8**, avec `padding: 10px` et `transition: background-color 0.2s`.

### 2.2 `Classic/DropDown`

- Fermé (250×40, cadre 2px `rgb(12, 59, 94)`) :
  - libellé `div.appmagic-dropdownLabelText` de 216 de large, `padding: 10px`, `nowrap`, `role="button"`, `aria-label=". Un"` (point, espace, valeur), `aria-expanded`, `tabindex="0"` ;
  - **chevron** `div.appmagic-dropdownLabelArrow` de **34×40**, fond `rgb(15, 108, 189)`, `svg viewBox="0 0 36 36"`, `polygon` « 18,24.5 7,13.6 9.1,11.5 18,20.3 26.9,11.5 29,13.6 ».
- Ouvert :
  - volet `role="listbox"` de **250×400** à y=40,3, fond blanc, **bordure `2px solid rgb(48, 88, 118)`**, sans ombre, `aria-label=" items"` ;
  - **`aria-activedescendant`** porté par le volet, il vaut l'`id` de l'option active (`appmagic-dropdownFlyout<nom>_<index>`). Le focus DOM passe sur l'option (`tabindex="-1"`) ;
  - options de **231×43,1**, `padding: 10px` ; l'option choisie (`.selected`, `aria-selected="true"`) a un fond `rgb(15, 108, 189)` et un texte blanc.

### 2.3 `Classic/DatePicker`

- Champ `input.datepicker-textbox` de 266×40, police 18,67px, `padding: 0 5px 5px 12px`. **Icône** `div.appmagic-datepicker-icon` de **34×40**, fond `rgb(15, 108, 189)`, SVG 34×34 (`viewBox="-13 -12 52 48"`), `role="button"`.
- **Nom accessible complet** de l'icône : `"<date courte M/J/AAAA>. Open calendar to select a date"` (ex. « 3/15/2025. Open calendar to select a date »), ou « Open calendar to select a date » sans date (textes du player en anglais ici). Le champ est un `textbox` (`readonly` si `IsEditable` faux).
- Calendrier (`role="dialog"`) : en-tête (jour, mois, jour du mois, année) ; deux `combobox` « Month » (12 mois) et « **Year » : de 1970 à 2050** ; boutons « Previous Month » et « Next Month » ; grille `table` nommée « March 2025 » avec en-têtes Sun…Sat ; un bouton par jour nommé « Sat Mar 15 2025 » (« . Selected. » pour le jour choisi, qui reçoit le focus à l'ouverture) ; boutons « Ok » et « Cancel ». Région `aria-live="polite"` dans le dialogue.

### 2.4 `Classic/ComboBox`

Fermé (250×40) : `div.react-combobox-view` puis un `div` `role="button"` (`aria-expanded`, `tabindex="0"`). Indication « Rechercher des éléments » en `rgb(117, 117, 117)` 17,33px, `padding: 0 5px`. Chevron de 34×40 sur fond `rgb(15, 108, 189)` (même SVG que le DropDown). Deux régions a11y de 1×1 : `aria-live="assertive"` et `role="status"`. Nom accessible « Rechercher des éléments », description « Open popup to select items. ». Survol et appui des lignes : ⛔ non relevés.

## 3. Rendu des classiques (`scrR3`)

### 3.1 `Toggle`

`r3_1_tg*` 92×28 : piste `div.appmagic-toggleSwitch` de 52×28 (`border-radius: 14px`, `role="switch"`, `aria-checked`), libellé à droite 40×28 (17,33px, `padding: 0 5px`, `aria-hidden`), poignée de 20×20 à 4px du bord (x=28 si vrai, 4 si faux).

| État | Piste | Poignée | Libellé |
|---|---|---|---|
| actif, faux (`tg3`) | `rgb(128, 130, 133)` | blanche | `rgb(0, 0, 0)` « Désactivée » |
| actif, faux, **survol** | `rgb(147, 148, 151)` (partie vraie `rgb(51, 130, 198)`) | blanche | idem |
| `Disabled`, vrai (`tg1`) | `rgb(186, 186, 186)` | `rgb(70, 68, 64)`, `opacity: 0.2`, x=28 | `rgb(186, 186, 186)` |
| `Disabled`, faux (`tg2`) | idem | idem, x=4 | idem |

`Disabled` : `aria-disabled="true"`, pas de `tabindex` ; actif : `tabindex="0"`. Couleur d'appui (`PressedFill`) : ⛔ l'appui maintenu n'est pas faisable avec chrome-devtools (`click` relâche aussitôt).

### 3.2 `Rating` (`ShowValue` vrai)

`div.appmagic-rating` (`role="radiogroup"`, couleur `rgb(14, 71, 117)`), puis 5 cases de 50×40. Chaque case contient une étoile (`span.filled`/`span.empty`, glyphe de police 34px) et un `input` radio transparent (`opacity: 0`, `aria-label`/`title` « N out of 5 », `tabindex="0"`). **Aucun nœud texte de valeur** dans le DOM : `ShowValue` n'affiche rien au player (confirmé).

### 3.3 `Timer` : région live

`div.elapsed-time-message` 1×1 sous le bouton, `aria-label="Last status of timer:"` (texte du player en anglais ici), `aria-live="polite"`, vide au repos. Au clic, après 169 ms, son texte devient « **Timer Started** » ; il ne change plus pendant le décompte. Le libellé `div.timer-label` avance chaque seconde (`00:00:01`…). Le `aria-label` du bouton reste `00:00:00` (pas mis à jour). Bouton : fond `rgb(15, 108, 189)`, bordure 2px de même couleur, `border-radius: 10px`, texte blanc 17,33px.

### 3.6 Survol (`Classic/Slider`)

`r3_6_sl` (250×40, valeur 50) :

| État | Rail gauche | Rail droit | Poignée |
|---|---|---|---|
| repos | `rgb(15, 108, 189)`, 3px de haut à y=18 | `rgb(128, 130, 133)` | 24×24 à (113, 8), fond blanc, bordure 3px `rgb(15, 108, 189)`, `border-radius: 12px` |
| survol | `rgb(51, 130, 198)` | `rgb(147, 148, 151)` | **32×32** à (109, 4), bordure `rgb(51, 130, 198)` |

Transition `background-color 0.166s`. Appui : ⛔ (impossible avec ces outils).

`Lookup` (`r7_6_lk`, écran `scrR7`, `DataSource: Users`), 300×40 : même gabarit que le DropDown classique. Cadre 2px `rgb(12, 59, 94)`, fond blanc. Champ `input.appmagic-dropdownLabelText` (17,33px, `padding: 10px`, `nowrap`), saisissable : le snapshot donne un `combobox` `autocomplete="list"`. Chevron de 34×40 sur `rgb(15, 108, 189)`.

### 3.4 `Attachments`

Formulaire `r3_4_frm`, ligne « PJ », envoi de `doc.pdf`, `note.docx` et `image.png` (`upload_file` sur l'`input type=file` « Joindre un fichier ») :
- liste `ul` `aria-label="Fichiers joints"`, une ligne de 40px de haut par fichier ;
- **icône selon le type** : `div.fileIconContainer` 24×24, `aria-hidden`, avec **trois SVG différents** (pdf : chemin de 697 caractères ; docx : lignes de texte, 336 caractères ; image : 461 caractères), en noir ;
- nom `span.fileTextFilename` 17,33px, `title` = nom du fichier. **Écart icône → nom : 12px** (icône x=47, l=24 ; nom x=83) ;
- mention « Unsaved » (13px, `title="Unsaved"`) tant que le formulaire n'est pas soumis ;
- bouton de retrait de 40×40, `aria-label`/`title` « Supprimer doc.pdf », icône 16×16 ;
- région `aria-live="assertive"` qui annonce « image.png attached » ;
- ligne d'erreur : `div` en `rgb(168, 0, 0)`, 18,67px, sous la liste, avec sa propre région `aria-live="assertive"` (vide ici).

`Items` (pièces existantes relues) : ⛔ non relevé (il faudrait soumettre puis rouvrir). Le formulaire de 270px de large tasse la mise en page.

### 3.5 `AddMedia`

Envoi de `texte.txt` (fichier non image) dans `r3_5_am`, et de `image.png` dans `r3_5_am2` (`UseMobileCamera` vrai, sur le web un simple sélecteur de fichier) : `FileName` = `texte.txt` / `image.png`, **`Error` vide dans les deux cas** (aucune erreur pour un fichier non image). Ajustement de l'image : ⛔ non relevé.

### 3.7 `DataTable`

- Lignes de 36px, en-tête de 41,6px sur fond `rgb(15, 108, 189)`, texte 17,33px avec `padding: 0 4px`.
- Ligne sélectionnée (`tr.dyn-activeRow`) : fond `rgb(207, 228, 250)`, texte **`rgb(255, 0, 0)`** (`SelectedColor`). Les autres lignes : `rgb(0, 0, 255)` (`Color`).
- `AutoWidth` : la colonne Code (`AutoWidth` faux, `Width` 100) fait 104 ; la colonne Nom (`AutoWidth` vrai) prend le reste, **396** sur 500.

### 3.8 `DataGrid` (classique)

`r7_8_dg` (`scrR7`, 600×200), `Items` = 5 lignes `{n, t}` :
- **sans colonne** (collé avec `Items` seul) : `div.appmagic-dataGrid-playerMessage` « No items to display » (24px, noir). Le contrôle ne génère pas ses colonnes ;
- **colonne `n` ajoutée depuis Studio** (volet Champs ; le volet est resté bloqué en chargement avant la seconde colonne) :
  - en-tête `table.dyn-gridHeader` de 41,6px sur `rgb(15, 108, 189)`, cellule `th` `tabindex="0"`, libellé blanc avec `title` = nom du champ ;
  - **poignée de redimensionnement** `div.dyn-gridResizeHandle` de 10×23,6 au bord droit de la colonne (x=594), `cursor: col-resize`, sans couleur propre ;
  - la colonne unique prend toute la largeur (594 + poignée) ;
  - lignes `tr.dyn-row` de 36px. La première est active (`dyn-activeRow`, fond `rgb(207, 228, 250)`). Cellules `span` (`cursor: text`, `title` = valeur, `aria-label` = nom de la colonne).

Largeurs après redimensionnement du contrôle à l'exécution : ⛔ (il faudrait une `Width` pilotée par une variable).

### 3.9 Supposés

- `Classic/Icon` `Color.Red` : `svg` `viewBox="0 0 32 32"`, attribut `fill="rgba(255, 0, 0, 1)"` sur le `svg` ; `aria-hidden`.
- `HtmlViewer` `Disabled` : le conteneur a `padding: 5px` et un fond `rgba(119, 119, 119, 0.4)`, recouvert d'un `div.appmagic-htmlviewer-disabled-overlay` de même couleur. Le texte reste `rgb(0, 0, 0)`, en 17,33px.
- `Arrow` `BackArrow` (80×60) : `svg viewBox="0 0 80 60"`, ellipse de contour `stroke-width 2.75` en `rgba(15, 108, 189, 1)`, ellipse de bordure `stroke-width 0`, flèche en `polygon` plein `rgba(15, 108, 189, 1)` (`points` de 17.5,30 à 58.75,…).
- `Circle` `BorderStyle.Dashed`, épaisseur 4 : ellipse de fond `rx 38` (rentrée de la moitié du trait), puis ellipse de bordure `stroke-dasharray="5,2"`, `stroke-width 4`. `Dotted` : `stroke-dasharray="2,2"`.
- `Classic/Slider` `Layout.Vertical` (60×200) : `div.appmagic-slider` avec `margin: 0 10px` (40 de large), rails verticaux de 3px à x=28 (rail rempli en bas, de y=100 à 200), poignée de 24×24 à (18, 88).

## 4. Modernes et conteneurs (`scrR4`)

### 4.2 `ModernCombobox` : bouton ✕

Volet ouvert avec une valeur (« Trois ») :
- `span.fui-Combobox__clearIcon` de 20×20 à x=269 (champ de 300), couleur `rgb(97, 97, 97)`, `aria-hidden="true"` (pas de nom accessible) ;
- il **remplace** le chevron, dont le `span.fui-Combobox__expandIcon` est réduit à 1×1.

L'`input` vaut alors `""`, avec `aria-activedescendant` sur l'option choisie.

Volet : `div.fui-Listbox` 300 de large à y=34, fond blanc, `padding: 4px`, `border-radius: 4px`, ombre `rgba(0,0,0,0.12) 0 0 2px 0, rgba(0,0,0,0.14) 0 8px 16px 0`. Options `div.fui-Option` de 292×31,6, `padding: 6px 8px`, `border-radius: 4px`, `role="option"`, `aria-selected`.

### 4.5 `ModernButton` : `Icon` et `Layout`

Structure : `button.fui-Button` (fond `rgb(15, 108, 189)`, texte blanc 14px 600, `padding: 5px 12px`, bordure 1px transparente, rayon 4px, `inline-flex` centré), puis un `span` flex `gap: 6px` qui contient un `span` icône de 20×20 (SVG Fluent) et un `span` texte (`overflow: hidden`, `line-height: 20px`).

| Contrôle | `Layout` | Contenu (x, largeur en px d'app) |
|---|---|---|
| `r4_5_b1` 180×40 | `IconBefore` | icône x=58,7 l=20 ; texte « Avant » x=84,7 l=36,5 (écart 6) ; bloc centré |
| `r4_5_b2` 180×40 | `IconAfter` | texte x=58,8 l=36,4 ; icône x=101,2 l=20 |
| `r4_5_b3` 60×40 | `IconOnly` | icône seule x=20 l=20 ; pas de nœud texte |
| `r4_5_b4` 120×40 | `TextOnly` | texte seul x=43,4 ; pas de nœud icône |

Icône `"Add"` : SVG Fluent (`IconStyle` défaut `Outline`), en `currentColor` blanc. Nom accessible : le `Text` (« Avant »…). Pour `IconOnly`, le snapshot montre un `button` **sans nom** (le texte « Seule » n'est pas exposé).

### 4.6 `ModernCard`

`div.fui-Card` 380×360 : fond blanc, `border-radius: 12px`, `box-shadow: rgba(0,0,0,0.14) 0 4px 8px 0, rgba(0,0,0,0.12) 0 0 2px 0` (`DropShadow.Regular`), `overflow: hidden`, `role="group"`, `aria-label="Card. Title: Title. Subtitle: Subtitle"`, `tabindex="0"`.

- `Image` (défaut `SampleCardImage`) : `div.fui-CardPreview`, `div role="img"` 380×294 en `background-image`, `background-size: cover` (`ImagePosition.Fill`), marge basse −12px.
- En-tête `div.fui-CardHeader` à y=282, h=78, `padding: 0 12px`, `align-items: center`.
  - `HeaderImage` : `img.fui-Image` 32×32 à x=12, y=309 (`margin-top: 12px`, marge droite 12px), `alt=""`.
  - `Title` : 16px, gras 700, `line-height: 22px`, x=56, y=306.
  - `Subtitle` : 14px, `rgb(97, 97, 97)`, `line-height: 20px`, y=328, marge basse 12px.

### 4.7 `ModernInformationButton`

Composant Fluent `span.fui-InfoLabel`, puis `button.fui-InfoButton` 32×32 (la racine fait aussi 32×32) : couleur `rgb(66, 66, 66)`, sans bordure, `border-radius: 4px`, `padding: 4px`, `margin: -2px 0`, `cursor: pointer`, `aria-label="information"`, icône SVG. Nom accessible « information », `expandable` (le contenu s'ouvre en popover au clic).

### 4.8 `Header`

Défaut (`Style` Primary), 683×75 :
- barre `rgb(15, 108, 189)`, flex `space-between`, `align-items: center` ;
- bloc gauche à x=20 (`margin-left: 20px`, `padding: 2px`) ;
  - `Logo` : `img.fui-Image` 40×40 à x=22, y=17,5, marge droite 12px, `role="button"`, `aria-label`/`alt` « L’image du logo », `tabindex="0"`, logo par défaut en SVG `data:` ;
  - titre (`App.ActiveScreen.Name` = « scrR4 ») : 20px, 600, blanc, `white-space: nowrap`, x=74 ;
- bloc droit : `padding: 0 20px 0 8px`, `button.fui-Button` 48×48 rond (`border-radius: 100px`, `padding: 5px`) qui contient `span.fui-Avatar` 40×40 ;
  - initiales « D » sur `rgb(230, 230, 230)`, texte `rgb(97, 97, 97)` ;
  - `img.fui-Avatar__image` (`UserImage`) en `object-fit: cover`, `alt` « dev profile picture » ;
  - `aria-label` « dev ».

`IsLogoVisible` n'existe pas dans le catalogue (propriétés : `Logo`, `LogoMaxHeight`, `Style`, `UserImage`…) : non relevé.

### 4.11 `GroupContainer` : ombres

`div.appmagic-borderfill-container`, `border-radius: 4px`, `overflow: hidden` :

| `DropShadow` | `box-shadow` |
|---|---|
| `Semibold` | `rgba(0,0,0,0.14) 0 8px 16px 0, rgba(0,0,0,0.12) 0 0 2px 0` |
| `Bold` | `rgba(0,0,0,0.24) 0 14px 28.8px 0, rgba(0,0,0,0.2) 0 0 8px 0` |
| `ExtraBold` | `rgba(0,0,0,0.24) 0 32px 64px 0, rgba(0,0,0,0.2) 0 0 8px 0` |

(`Regular`, relevé sur la carte : `rgba(0,0,0,0.14) 0 4px 8px 0, rgba(0,0,0,0.12) 0 0 2px 0`.)

### 4.12 `AutoHeight`

- `ModernLink` (`r4_12_lk`, `AutoHeight` vrai, largeur 200, texte de 3 lignes) : hauteur **73** (posée à 50). Le lien `a.fui-Link` a une police de 15px, `line-height: 21px`, `padding: 5px` et `white-space: pre-wrap`, soit 3 × 21 + 2 × 5 = 73 : marges de 5px autour du texte. Couleur `rgb(17, 94, 163)`. `aria-label` = texte.
- `InteractiveText` (`r4_12_it`, `AutoHeight` vrai, largeur 200, texte de 3 lignes) : hauteur **40**, inchangée. Le texte est dans un `pre.fui-Text` (`line-height: 20px`, `pre-wrap`, sans padding) placé dans un conteneur `overflow: hidden auto`, donc il défile. `AutoHeight` n'agrandit pas ce contrôle ici. `role="button"`, `tabindex="0"`.
- Conteneur auto vertical (`r7_12_ac`, 300 de large) : le `Label` `AutoHeight` (texte de 2 lignes) fait **52** (17,33px, `line-height: 20.8px`, `padding: 5px`, soit 2 × 20,8 + 10). Le `ModernLink` `AutoHeight` fait **52** (2 × 21 + 10). Les deux sont enveloppés dans un `div.itemMeasurer` à la hauteur du contenu.
- Conteneur grille (`r7_12_gc`, 360×230) : `display: grid`, `padding: 8px`, `gap: 8px`, ombre `rgba(0,0,0,0.14) 0 1px 2px 0, rgba(0,0,0,0.12) 0 0 2px 0`, `border-radius: 4px`. La cellule fait **80×103** (4 colonnes, 2 lignes par défaut). Le `Label` `AutoHeight` **garde la taille de la cellule** (80×103) ; son texte (187 de haut) est coupé (`overflow: hidden`). `AutoHeight` est sans effet dans la grille.

### 4.10 `FluidGrid`

`r7_10_fg` (sans cartes) : bordure 2px `rgb(0, 0, 0)` (`margin: -1px`), puis `div.appmagic-fluidGrid` et un conteneur de défilement `overflow: hidden auto` au contenu de hauteur 0. **Aucun `tabindex`** ni rôle sur le contrôle (`AcceptsFocus` faux par défaut) : ce n'est pas un arrêt de tabulation. `FocusedBorderThickness` : ⛔ (rien de focalisable sans `AcceptsFocus` ni cartes).

### 4.14 `ModernDataGrid` : colonnes hors `Text`/`Value`

`r7_14_mdg` (`scrR7`), `div.fui-DataGrid` (`role="grid"`, `aria-label="Search table"`, `aria-rowcount`, `aria-colcount=11`) :
- colonne de sélection de 44 de large (cases à cocher) ;
- colonnes de 150 (`Width` par défaut), en-têtes de 32 de haut (14px, 600, `padding: 0 8px`, `role="columnheader"`, boutons de tri) ;
- lignes de 44.

Colonnes ajoutées **depuis Studio** (volet Champs, type choisi dans « Type du contrôle »). Studio passe alors la grille en `ModernDataGrid@1.8.0` et les colonnes en `ModernDataGridColumn@1.2.0`, avec `FieldVariantName` = `booleanColumn`, `textualColumn`, `emailColumn`, `numberColumn`, `buttonColumn`, `urlColumn`. La seconde grille, collée en `@1.8.0`/`@1.2.0`, ajoute `imageColumn`, `currencyColumn` et `dateTimeColumn`, qui fonctionnent aussi.

| Variante (`FieldVariantName`) | Rendu de la cellule |
|---|---|
| Boolean, `DisplayType` Text (défaut) | texte « true » / « false » |
| Boolean, `Checkbox` | `input.fui-Checkbox__input` 32×32, `aria-readonly="true"`, coché selon la valeur, `aria-label="b case: yes"` (`<colonne>: yes/no`) |
| Boolean, `Toggle` | `input.fui-Switch__input` `role="switch"` 56×36, `aria-readonly="true"`, `aria-label="b bascule: on"` (`on/off`) |
| Image (`imageColumn`) | `img` de **28×28** à 8px du bord de la cellule, `src` = `Image` |
| Email (`emailColumn`) | lien `a.fui-Link` `href="mailto:…"`, couleur `rgb(17, 94, 163)`, `aria-label` = adresse |
| Url (`urlColumn`) | lien `a.fui-Link` `href` = URL, `aria-label="<url> (opens in new tab)"` |
| Button (`buttonColumn`) | `button.fui-Button` de 64×24, fond `rgb(15, 108, 189)`, texte blanc = `Text`, `aria-label` = texte, avec infobulle (`aria-describedby`) |
| Number (`numberColumn`) | « 12.5 », brut, sans format |
| Currency (`currencyColumn`, `Text` formaté) | « 12.50 € » : le `Text` posé |
| DateTime (`dateTimeColumn`, `Text: Text(ThisItem.d)`) | « January 1, 2026 8:30 AM » : le format du player (anglais ici), le `Text` posé n'apparaît pas |
| Textual sur une date (`textualColumn`) | même texte que DateTime |

➕ Coller des colonnes `ModernDataGridColumn@1.0.0` sans `FieldVariantName` dans une grille `@1.0.0` donne des cellules vides (Boolean, Image) ou en texte brut (Button, Url), et un **ordre de colonnes inversé**. Coller une colonne dans une grille existante est refusé : « Impossible d'imbriquer le contrôle collé à ce niveau. »

### 4.13 Noms accessibles (snapshot a11y du player)

| Contrôle | Rôle et nom |
|---|---|
| `ModernCombobox` | `combobox` « Rechercher des éléments » (le placeholder ; `aria-label=""` sur l'`input`), plus un `button` « Open » (le chevron, `aria-expanded`) |
| `ModernNumberInput` | `spinbutton` sans nom, valeur « 5 », plus des boutons « Increment value » et « Decrement value » |
| `ModernDatePicker` | `combobox` « Sélectionnez une date » (le placeholder, même avec une date), `value` = la date affichée ; bouton calendrier nommé par la date (« March 15, 2025 ») ou par le placeholder |
| `Toolbar` | un `button` par élément (« New » avec description « Add new item », « Edit », « Delete » `disabled`, « Info ») |
| `ModernCard` | `group` « Card. Title: Title. Subtitle: Subtitle » |
| `ModernInformationButton` | `button` « information » |
| `Header` | `button` « L’image du logo », texte « scrR4 », `button` « dev » |
| `ModernLink` | `link` = texte, description = URL |
| `InteractiveText` | `button` = texte |
| `ModernButton` `IconOnly` | `button` **sans nom** |

## 6. Transitions (`scrR6` → `scrR6b`)

Échantillonnage à chaque frame (`requestAnimationFrame`) du conteneur de chaque écran (parent du `[data-control-name=scr…]`) : position, `opacity`, `transform`, `z-index`.

### 6.1 `ScreenTransition`

Commun à toutes les transitions :
- l'animation démarre **environ 125 ms** après le clic ;
- elle dure **environ 250 ms** ;
- courbe d'**ease-out**, mesurée sur Cover : 15 % du trajet à 10 % du temps, 58 % à 31 %, 83 % à 52 %, 95 % à 73 %, 99,7 % à 93 %. Fade suit la même courbe sur l'opacité (0,05, 0,15, 0,58, 0,83, 0,95, 0,99) ;
- les translations sont en px d'app (1366 = largeur de l'écran), en `transform: matrix(1, 0, 0, 1, tx, 0)` ;
- l'écran qui s'en va passe en `display: none` à la fin.

| Transition | Écran entrant (R6b) | Écran sortant (R6) | `z-index` pendant |
|---|---|---|---|
| `Fade` | `opacity` 0 → 1 | immobile, opaque | entrant 1, sortant 0 |
| `Cover` | `translateX` +1366 → 0 (entre par la droite, recouvre) | immobile | entrant 1 |
| `UnCover` | immobile, dessous | `translateX` 0 → −1366 (part à gauche, découvre) | sortant 1 |
| `CoverRight` | `translateX` −1366 → 0 (entre par la gauche) | immobile | entrant 1 |
| `UnCoverRight` | immobile, dessous | `translateX` 0 → +1366 (part à droite) | sortant 1 |

`Back()` après `Fade` : l'écran de retour refait un **fondu entrant** (`opacity` 0 → 1, même durée), et non un fondu sortant de l'écran quitté. `Back()` après les autres transitions : non relevé.

### 6.2 `Transition` d'une galerie

Élément `div.virtualized-gallery-item`, `transition: transform 0.08s` :
- `Transition.Push` : au **survol**, l'élément passe à `transform: scale(0.97)` (`matrix(0.97, 0, 0, 0.97, 0, 0)`) en 80 ms, et y reste tant que la souris est dessus. Il revient à `none` en sortant.
- `Transition.Pop` : au **survol**, `scale(1.02)`.

Pas d'ombre ni de `z-index` ajoutés. Effet de l'appui seul : ⛔ (appui maintenu impossible).

### 6.3 Image externe en cours de téléchargement

⛔ Non capté : le bridage réseau de chrome-devtools (« Slow 3G », sans cache) ne s'applique pas aux requêtes de l'iframe, et l'image (`Fronalpstock_big.jpg`, 10109×4542) était chargée dès la première mesure.

Chargée, dans `r6_3_img` de 400×300 : `img.appmagic-image-inner` de 400×300, `object-fit: contain` (`ImagePosition.Fit`), `visibility: visible`.

Image **en échec** (URL `picsum.photos/6000/4000`, refusée par le serveur) : `img` gardé à 400×300, `complete` vrai, taille naturelle 0×0, **`visibility: hidden`**, sans icône de remplacement ; `div.appmagic-image-stub-container` à 0×0.

## Non relevés

- Appui (`Pressed*`) de tous les contrôles : `click` relâche aussitôt, il n'y a pas de bouton maintenu.
- 1.1 `Notify` : détails du bandeau (padding, bouton « Fermer »). L'essentiel est au rapport de la passe rapide.
- 3.4 `Items` d'`Attachments` relu après soumission ; 3.5 ajustement de l'image d'`AddMedia`.
- 3.8 `DataGrid` : largeurs après redimensionnement du contrôle à l'exécution.
- 6.3 Image en cours de téléchargement (bridage sans effet sur l'iframe).
