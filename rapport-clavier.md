# Rapport clavier et accessibilité — relevés Player

## En-tête

- Date : 2026-11-09
- Environnement : `make.powerapps.com`, environnement « Développement » (`a6b6cf02-45d6-ebec-b3c6-24e59ed010fa`)
- App de relevé : « Releve clavier » (`0bff9c7a-2742-4376-9bbe-37f2cd75a42b`), solution `PpTestPush`, format tablette, contrôles modernes activés. Écrans `Screen1` à `Screen9`.
- **Terrain mesuré : Player publié** (`apps.powerapps.com/play/...`).
  - Comportement : touches, clics, captures.
  - DOM : écouteur `focusin` et requêtes dans la console de l'iframe de l'app, lancés par l'utilisateur. Les extraits de HTML sont tronqués à 250 caractères.
- **Studio** : seulement le panneau des propriétés (C1, E5). Aucun comportement mesuré en aperçu Studio.
- Écarts à la fiche, dans l'app de relevé :
  - Boutons `navPrev<N>` / `navNext<N>` sur chaque écran, `TabIndex=-1`, pour naviguer.
  - Contrôles ajoutés : `btnBord` (F5), `lblSel` et `lblGalSel` (B2), `galTab` (B4), `txtCible2` et `btnDouble` (G6), `txtInvisible` et `btnVersInvisible` (G4), `btnVersAutre`, `btnVersLigne` (G3), `btnRetour`, `mbtnDis`, `mtxtView`, `mbtn2`, `lblTraceM` (C4, C5), `radA`, `sldA`, `togA` (A6).
  - Écran 2 enrichi (A7 à A9) : `btnDis`, `btnView`, `btnBig`, `btnNeg`, `btnDec`, `btnDyn`, `btnIdx`.
  - `Screen9` (B5) : composant `Component1` et galerie imbriquée.
  - `lblCible` remplace `lblA` sur l'écran 7. `btnFocus` est un bouton, avec un `txtFocus` à côté.
  - `vTxt`, `vIdx`, `vTrace` et `col` sont initialisés dans `App.OnStart`. L'`AccessibleLabel` de `txtLib` est une formule sur `vTxt`.

## A. `TabIndex` (classiques)

| # | verdict | preuve |
|---|---|---|
| A1 | `Button`, `TextInput`, `CheckBox`, `Radio`, `Slider`, `DropDown` et `Toggle` classiques portent `tabindex="0"` (défaut). `TabIndex=-1` donne `tabindex="-1"` tel quel (atteignable à la souris seulement). **Les `TabIndex` positifs sont ramenés à `tabindex="0"`** | `focusin` écrans 1 et 2 : `btn1`=3, `btn2`=1, `btn3`=1, `btn5`=100 loggés tous à `0` |
| A2 | `TabBasique` : `btnA`, `btnB`, `txtA`, `chkA`, `ddA`, `radA`, `sldA`, `togA`, puis sortie de l'app. `lblA`, `rectA`, `icoA` sautés | `focusin` : `BUTTON`, `BUTTON`, `INPUT txtA`, `INPUT checkbox`, `DIV role=button` (liste), `INPUT radio`, `INPUT range`, `DIV role=switch` ; Tab 6 visuel : hors app |
| A3 | `TabOrdre` : `btn1`, `btn2`, `txt1`, `btn3`, `lbl2`, `btn5`, puis `btnBig`, `btnDec`, `btnDyn`. **Les `TabIndex` positifs ne réordonnent pas** (`btn1`=3 passe avant `btn2`=1). Doublon `btn2`=`btn3`=1 : ordre de création. `-1` (`btn4`) sauté. `100` (`btn5`) : à sa place de création | `lblTrace` après Tab+Entrée : `btn1`, `btn2`, (`txt1`), `btn3`, (`lbl2`), `btn5`, `btnBig`, `btnDec`, `btnDyn` |
| A4 | L'ordre vient du **DOM** (ordre de création) ; le DOM n'est pas réordonné et les `tabindex` sont tous `0` | A1 |
| A5 | Un `Label` avec `TabIndex` positif devient `<div class="appmagic-label no-focus-outline" tabindex="0" role="button">` : focusable, Entrée sans effet | `focusin` écran 2 (`lbl2`) ; `lblTrace` inchangée |
| A6 | `Button` : Entrée et Espace déclenchent `OnSelect`. `CheckBox` : Espace coche. `DropDown` : flèche bas ouvre la liste, flèche bas navigue, Entrée valide. `TextInput` : saisie, Entrée sans effet visible. `Radio` : flèche bas sélectionne l'option suivante. `Slider` : flèche droite ×5 donne 55 (de 50). `Toggle` : Espace l'active | `lblTrace` (`btn1`…`btn3`), captures |
| A7 | `TabIndex` changé à l'exécution : l'ordre suit **immédiatement**, sans rechargement | `btnDyn` (`TabIndex = If(IsBlank(vIdx), 0, vIdx)`) tabbable ; après clic sur `btnIdx` (`vIdx=-1`), Shift+Tab depuis `btnIdx` tombe sur `btnDec`, pas sur `btnDyn` |
| A8 | Rendu : `32767` accepté, à sa place de création ; `-5` sauté (comme `-1`) ; `1.5` accepté, à sa place de création. **Panneau de propriétés de Studio** (champ « Index de tabulation ») : affiche `1,5` pour `btnDec`, accepte `99999` (pas de plafonnement à 32767) et `-7`, sans message d'erreur, valeurs conservées telles que saisies. Rendu player : `btnBig` (`99999`) porte `tabindex="0"` à sa place de création, `btnNeg` (`-7`) est sauté | traceur : `btnBig` ti=0 entre `btn5` et `btnDec` ; `btnNeg` absent ; saisies dans le panneau |
| A9 | `Disabled` : grisé. **Ni `btnDis` ni `btnView` ne reçoit de `focusin`** : aucun arrêt dans le DOM de l'app entre `btn5` et `btnBig` (l'« arrêt inerte » vu à l'écran n'est pas un élément de l'app ; nombre de Tab pressés non noté). Au clic, ni l'un ni l'autre ne déclenche `OnSelect` | traceur : `btn5`, `btnBig`, `btnDec`, `btnDyn` (ti=0, `disabled=false`) ; `lblTrace` inchangée |
| A10 | L'écran est un `<div class="a11y" aria-label="Screen1">` sans `role`. Aucun `role="application"` ni `role="main"` dans l'app. Au démarrage `document.activeElement` est `<body>`. Dans la page parente du player, l'app est une `<iframe id="fullscreen-app-host" title="application">` (origine `runtime-app.powerplatform.com`) dans un `<main>`. Le focus **sort de l'app** après le dernier contrôle : deux Tab de plus ne montrent aucun anneau (focus hors de la page ou arrêts invisibles), puis deux Shift+Tab ramènent le focus sur le **bouton de compte « D » de l'en-tête du player**, pas dans l'app | requête `[role=application],[role=main],[aria-label]` ; `read_page` de la page parente ; captures |

## B. Galeries et composants

| # | verdict | preuve |
|---|---|---|
| B1 | La tabulation traverse **chaque ligne** de la galerie. Une galerie dont le contenu défile est elle-même un arrêt : `<div class="virtualized-gallery" role="list" aria-label="Galerie" tabindex="0">`, avant les boutons de ses lignes | `focusin` écran 3 : 6 `BUTTON` `0`, `DIV role=list`, 3 `BUTTON` `0` ; `lblSel` = « un », « deux », « trois » |
| B2 | `galItems.Selected` vaut la première ligne par défaut. **Les flèches haut/bas et Origine ne changent pas la sélection**, depuis un bouton de ligne comme après un clic sur une ligne. Un clic sélectionne la ligne ; Tab reprend ensuite à l'endroit cliqué. Entrée sur `btnLigne` joue son `OnSelect` | `lblGalSel` (`=galItems.Selected.Nom`) : « un » après Bas, Bas Bas, Origine ; « deux » après clic |
| B3 | Contrôle du modèle (`btnLigne`) : un arrêt par ligne, tous `tabindex="0"`, dans l'ordre des lignes, puis `btnHors` | `focusin` écran 3 |
| B4 | `galTab` (`TabIndex`=1) **ne passe pas avant** `galItems` : le premier Tab va sur la première ligne de `galItems`. Pas de focus « galerie comme un tout » au sens `TabIndex` ; seul l'arrêt de défilement de B1 existe | Tab 1 + Entrée : `lblSel` = « un » |
| B5 | **Composant** : ses trois champs (`txtC1`=3, `txtC2`=1, `txtC3`=2) sont tous `tabindex="0"`, traversés dans l'ordre de création ; les `TabIndex` internes ne réordonnent rien. Ils passent **avant** `txtBefore` (créé avant l'instance) : le composant est rendu en tête du DOM, hors ordre de création ; l'instance n'a pas d'`appmagic-control`, seuls ses champs en ont. **Galerie imbriquée** : arrêts ligne par ligne, tous `tabindex="0"` | chiffres saisis à chaque Tab (1 à 9) ; `focusin` écran 9 ; ordre DOM : `txtC1 > txtC2 > txtC3 > txtBefore > txtAfter > txtIn ×6` |

## C. Contrôles modernes

| # | verdict | preuve |
|---|---|---|
| C1 | **Confirmé : pas de `TabIndex`** dans la liste des propriétés de `ModernButton`, `ModernTextInput`, `ModernDropdown`, `Switch`, `Toolbar`, `SpinButton`, `ModernCombobox`, `ModernTabList`. Le classique `TextInput` l'a | liste des propriétés dans Studio, lettre T |
| C2 | Ordre de création, composants Fluent (`fui-*`). `tabindex="0"` seulement sur `ModernToggle`, `ModernSlider`, `ModernDatePicker`, `ModernLink`, et le groupe de `ModernRadio` ; absent sur les autres (géré par Fluent / tabster). **`ModernRadio` : deux arrêts** (`<div role="radiogroup" tabindex="0">`, puis `<input type="radio">`). `ModernTabList`, `ModernRating`, `Toolbar` : un arrêt chacun. **`Toolbar` : un `<i tabindex="0" role="none" aria-hidden="true" data-tabster-dummy>` est un arrêt inerte** avant l'entrée, et un autre en fin d'écran. `ModernDatePicker` : le popup piège Tab, Échap en sort | `focusin` écran 6 |
| C3 | Pas de propriété (C1). **`SetFocus(mtxt)` (`ModernTextInput`, même écran) est refusé par Studio** : erreur de formule sur `mtxt`, « Le contrôle spécifié ne peut pas recevoir le focus… » (message tronqué à la lecture). Conteneur non testé | infobulle d'erreur de la barre de formule (Studio) |
| C4 | `ModernButton` : Entrée déclenche `OnSelect`. `ModernCheckbox`, `ModernToggle`, `Switch` : Espace bascule. `ModernDropdown`, `ModernCombobox` : flèche bas ouvre la liste (cases à cocher pour `ModernCombobox`), Échap ferme. `ModernRadio` : flèche bas déplace et sélectionne. `ModernSlider` : flèche droite avance par petits pas. `ModernTabList` : flèches et Fin déplacent **le focus seulement** (l'onglet actif reste « Article 1 »). `ModernRating` : flèche droite passe de 3 à 4. `ModernDatePicker` : Entrée ouvre le calendrier ; la saisie de `25/12/2026` n'est pas prise en compte, Entrée valide le jour actif du calendrier (le champ affiche alors « lundi 9 novembre 2026 »). `ModernNumberInput` : flèche haut ×2 donne 2. `SpinButton` : flèche haut ×2 donne 52. `Toolbar` : flèche droite passe de « New » à « Edit ». `ModernLink` : Entrée sans effet visible. Rôles et états : voir D6 | captures, `lblTraceM` = `mbtn2` |
| C5 | `Disabled` : **sauté** (`ModernButton`). `View` : **focusable** (`ModernTextInput`, caret visible, `<input readonly aria-label="">`) | Tab depuis `msp` : `mtxtView`, `mbtn2` |

## D. `AccessibleLabel` et noms

| # | verdict | preuve |
|---|---|---|
| D1 | `Classic/TextInput` : l'`AccessibleLabel` devient `aria-label` **sur l'`<input>` lui-même** | `txtLib` : `aria-label="étiquette de saisie"` |
| D2 | `<input title="infobulle" aria-label="étiquette de saisie">` : `Tooltip` devient `title`, `AccessibleLabel` devient `aria-label`. Pour le nom accessible, `aria-label` prime sur `title` et sur le texte indicatif (nom calculé lu dans le panneau Accessibilité : « étiquette de saisie », source `aria-label` ; le `title` « infobulle » est la Description, hors nom ; Role `textbox`). Chaque `TextInput` contient aussi `<button class="appmagic-text-clear-button" aria-label="Effacer la valeur">` | relevé DOM écran 4 |
| D3 | `AccessibleLabel=""` : **aucun attribut `aria-label`** ; nom accessible = « vide » (le `HintText`, source `placeholder`), pas de Description | `txtVide`, panneau Accessibilité |
| D4 | `Label` et `Classic/Button` : aucun `aria-label` (pas d'`AccessibleLabel`), le nom vient du texte visible ; les boutons portent `title=""`. `Classic/Radio` : `<div role="radiogroup" aria-label="">` | relevé DOM |
| D5 | `Gallery` : `<div class="virtualized-gallery" role="list" aria-label="<AccessibleLabel>">`. Lignes : `role="listitem"`, `aria-labelledby="pa-gallery-label-N"`, `aria-posinset`, `aria-setsize`. Le nom d'une ligne est « Élément i » suivi du contenu, avec « Sélectionné. » sur la ligne sélectionnée | `galAcc` |
| D6 | Modernes : `aria-label` sur l'élément interactif (bouton, champ, case, switch, curseur, lien, combobox, spinbutton, radiogroup). `ModernButton` : `aria-label="Nom accessible"` alors que le texte visible est « Bouton visible » : **l'étiquette gagne**. **Pas d'`aria-label` d'`AccessibleLabel`** sur l'onglet de `ModernTabList` (`role=tab`), l'étoile de `ModernRating` (`aria-label="3"`), l'option de `ModernRadio`, l'élément `New` de `Toolbar` (`aria-describedby` vers une info-bulle). Rôles : `Switch` et `ModernToggle` `role="switch"` ; `ModernDropdown` et `ModernCombobox` `role="combobox" readonly aria-expanded aria-controls` ; `ModernNumberInput` et `SpinButton` `role="spinbutton"` (`SpinButton` avec `aria-valuemin/max/now`) ; `ModernDatePicker` `role="combobox" aria-haspopup="dialog"`. Sans `AccessibleLabel`, `ModernButton` et `ModernTextInput` portent `aria-label=""` (attribut vide) | `focusin` écran 6 |
| D6b | `Classic/DropDown` : `<div role="button" tabindex="0" aria-haspopup="listbox" aria-expanded="false" aria-label="<AccessibleLabel>. <valeur>">` (« étiquette liste. un ») ; `Classic/Toggle` : `<div role="switch" aria-checked>` | `focusin` écrans 1 et 4 |
| D7 | Le texte de `lblVivant2` et l'`aria-label` de `txtLib` (formules sur `vTxt`) suivent **sans rechargement** : « étiquette de saisie » devient « étiquette changée » après « changer » | relevé DOM avant/après |

## E. `Live` et `Role` (`Label`)

| # | verdict | preuve |
|---|---|---|
| E1 | Tout `Label` est enveloppé dans `<div class="appmagic-label no-focus-outline middle" title="" role="presentation">`. Le texte est dans `<div class="appmagic-label-text">` ; **`aria-live` et `aria-atomic="true"` sont posés sur ce nœud intérieur**. `Polite` : `aria-live="polite"`. `Assertive` : `aria-live="assertive"`. Pas de `role="status"` ni `role="alert"` | `lblVivant1`, `lblVivant2` |
| E2 | `Live.Off` : **aucun attribut** (ni `aria-live="off"`) | `lblVivant3` |
| E3 | `Heading1` : balise réelle `<h1 class="appmagic-label-text">` ; `Heading4` : `<h4 class="appmagic-label-text">` ; sans `role` ni `aria-level`. `Default` : pas de balise de titre | `lblH1`, `lblH4`, `lblDef` |
| E4 | Le niveau de titre **n'impose aucune taille visuelle** : h1, h4 et défaut ont le même rendu | capture `Screen4` |
| E5 | Ni `Live` ni `Role` dans les propriétés de `Classic/TextInput` ni de `ModernTextInput`. `ModernText` (liste des propriétés dans Studio) : ni `Live`, ni `Role`, ni `TabIndex`, ni `Tooltip` ; `AccessibleLabel`, `ContentLanguage`, `Align`, `AutoHeight`, `Wrap`, `OnSelect` présents | Studio |

## F. Anneau de focus

| # | verdict | preuve |
|---|---|---|
| F1 | **Classiques** : l'anneau est la bordure d'un **élément distinct**, `<div class="appmagic-borderfill-container">`, toujours présent (bordure normale `2px solid` hors focus) dont l'épaisseur change au focus ; ce n'est pas un style du contrôle. Le `<button class="appmagic-button-container no-focus-outline">` et l'`<input>` ont `outline: none` et `box-shadow: none` ; ni eux, ni leurs enfants et parents, ni leurs pseudo-éléments `::before` / `::after` (tous `content: none`) ne portent la bordure | trois passages `getComputedStyle` ; recherche d'un nœud à bordure rouge, `btnFin` focusé |
| F2 | `btnFin` : `border: 8px solid rgb(255, 0, 0)`, `outline` et `box-shadow` nuls. **Pixels CSS non mis à l'échelle** (8 px alors que le bouton est rendu à environ 0,58 de sa taille de conception). Boîte mesurée 97 × 28 px pour un bouton de 92 × 23 px : surcouche qui déborde d'environ 2,5 px par côté et recouvre le bord, sans décaler le contenu. `TextInput` (`txtFocus`, défaut) : `border` de `2px` à `4px solid rgb(12, 59, 94)` au focus, boîte de 186 × 24 à 187 × 25 px. Bouton au défaut : voir F4 | idem |
| F3 | `btnFin` (8 px, `Color.Red`) : anneau rouge épais, 8 px confirmé | idem |
| F4 | `btnZero` (0 px) : aucun anneau. **`btnFocus` au défaut : aucun anneau**, la bordure reste `2px solid` et la boîte 93 × 24 px au focus, malgré le 4 px du catalogue | zooms ; `getComputedStyle` des `borderfill-container` au focus |
| F5 | `btnBord` (`BorderColor=Green`) : anneau vert épais, donc l'anneau suit `BorderColor` | zoom |
| F6 | **Modernes** : anneau Fluent. `<button class="fui-Button">` : `outline: rgba(0,0,0,0) solid 2px` et `box-shadow` incluant `rgb(0,0,0) 0 0 0 1px inset, rgb(255,255,255) 0 0 0 2px inset` (noir 1 px + blanc 2 px). Cases, radios, switches : `outline: auto 1px`. Onglet : `box-shadow … rgb(0,0,0) 0 0 0 2px`. Modifiable par propriété : non (aucune propriété d'anneau dans les listes de Studio, cf. C1) | `focusin` écran 6 |

## G. `SetFocus` et navigation

| # | verdict | preuve |
|---|---|---|
| G1 | `SetFocus(txtCible)` : le focus passe au champ (`<input appmagic-control="txtCibletextbox" tabindex="0">`). **À chaque clic sur un bouton**, le focus passe d'abord par `<div class="a11y appmagic-button-busy" tabindex="-1">`, puis revient au bouton ou va à la cible de `SetFocus` | `focusin` : `BUTTON`, `DIV busy`, `INPUT txtCible` |
| G2 | `SetFocus` sur un libellé : **aucun `focusin` sur le libellé**, pas d'erreur visible ; le focus revient sur un `BUTTON` | `focusin` |
| G3 | `SetFocus(galItems)` et `SetFocus(btnLigne)` (contrôle de modèle, depuis l'extérieur) : aucun effet visible, pas d'erreur visible | captures avant/après |
| G4 | Contrôle invisible ou contrôle d'un autre écran : **aucun `focusin` sur la cible**, pas d'erreur visible | `focusin` |
| G5 | Après `Navigate(Screen8)` : **aucun `focusin` sur `txtArrivee`** ; le premier Tab y va. Au démarrage : `document.activeElement` = `<body>` | `focusin`, `activeElement` |
| G6 | Deux `SetFocus` de suite : les deux champs reçoivent un `focusin` dans l'ordre, **le dernier gagne** | `focusin` : `txtCible`, `txtCible2` |

## H. Divers

| # | verdict | preuve |
|---|---|---|
| H1 | `ContentLanguage` vide : aucun `lang`. `ContentLanguage="en-US"` (écran et contrôle) : `lang="en-US"` sur le `<div class="canvasContentDiv">` de l'écran et sur le `<div class="appmagic-content-control-name">` du contrôle ; `<html>` reste `lang=""` | `htmlLang:""`, deux `DIV` `lang:"en-US"` |
| H2 | Dans un `TextInput` focusé : Échap et `Ctrl +/-` ne font pas perdre le focus ; F5 recharge la page. Effet visuel du zoom non relevé | test manuel |

## Suites de tabulation brutes

- `TabBasique` : `btnA`, `btnB`, `txtA`, `chkA`, `ddA`, `radA`, `sldA`, `togA`, hors app.
- `TabOrdre` : `btn1`, `btn2`, `txt1`, `btn3`, `lbl2`, `btn5`, `btnBig`, `btnDec`, `btnDyn`, hors app.
- `Galerie` : `btnLigne` (un), `btnLigne` (deux), `btnLigne` (trois), `btnHors`, `btnVersGalerie`, `btnVersLigne`, arrêt de la galerie défilante `galTab`, `btnTab` (×3), hors app.
- `Composant` (`Screen9`) : `txtC1`, `txtC2`, `txtC3`, `txtBefore`, `txtAfter`, `txtIn` ×6 (deux par ligne de la galerie externe).
- `Moderne` : `mbtn`, `mtxt`, `mchk`, `mtog`, `mdd`, `mcmb`, `mrad` (conteneur), `mrad` (option), `msli`, `mtab`, `mrat`, `mdat`, `mnum`, `mlink`, `msw`, nœud inerte tabster, `mtb`, `msp`, `mtxtView`, `mbtn2`, nœud inerte tabster, hors app (`mbtnDis` sauté).

## Écarts Studio ↔ player

Non mesurés. Seuls C1 et E5 viennent de Studio (panneau des propriétés).

## Non établi

- **C3** : ordre de focus d'un moderne par un conteneur (`SetFocus` est refusé par Studio).
- **D2** : nom calculé de `mbtn` et `btnChanger` (seul `txtLib` a été lu).
- **H2** : effet visuel du zoom `Ctrl +/-`.
- **`ModernDatePicker`** : un seul format de saisie essayé (`jj/mm/aaaa`).
- **Studio** : tout comportement en aperçu.
