# Fiche clavier et accessibilité — relevés Studio et player

**Relevés faits** (09/11/2026, player publié) : [rapport-clavier.md](rapport-clavier.md), et les verdicts tenus à jour dans [canvas/docs/support.md](canvas/docs/support.md#focus-et-noms-accessibles) — cablés côté front et moteur ([ROADMAP](canvas/ROADMAP.md)). Cette fiche reste la méthode pour un prochain relevé (terrain, outils, format du rapport) ; ses questions sont closes, sauf ce qui dépend d'une galerie rendue (groupe B) et les « Non établi » du rapport.

Fiche de travail pour un relevé **sans contexte du dépôt** : tout ce qu'il faut savoir est ici. Objet : établir le comportement réel de Power Apps sur la navigation clavier et le nom accessible des contrôles, pour que le front d'un runtime local puisse le reproduire. Avancement : [canvas/ROADMAP.md](canvas/ROADMAP.md) (« Frontend à rendre » → Clavier et accessible), état actuel : [canvas/docs/support.md](canvas/docs/support.md#rendu).

Le produit **n'est pas documenté** sur ces points (la doc Microsoft donne des descriptions de propriétés, pas le comportement du rendu). Rien ne doit être déduit de la doc ni supposé : chaque réponse vient d'une mesure, sinon elle est marquée « non établi ».

## Ce que le dépôt sait déjà

Extrait du catalogue des contrôles (`canvas/reference/controls.json`, généré depuis la doc Microsoft) — c'est la base, pas une vérité de comportement :

| Propriété | Où elle existe | Défauts |
|---|---|---|
| `TabIndex` | **contrôles classiques seulement** (40), plus 14 MixedReality et 2 FluentV9 (`IoTDeviceManager`, `PowerVirtualAgentsChat`). **Aucun contrôle moderne de la famille `React`** (`ModernButton`, `ModernTextInput`, `ModernDropdown`, `Switch`, `Toolbar`, `SpinButton`, `Breadcrumb`…) ne l'a | `0` pour `Classic/Button`, `Classic/TextInput`, `Classic/DropDown`, `Classic/CheckBox`, `Classic/Radio`, `Classic/Toggle`, `Classic/Slider`, `Classic/DatePicker`, `Classic/ComboBox`, `ListBox`, `Rating`, `Timer` ; `-1` pour `Label`, `Gallery`, `Classic/Icon`, `Rectangle`, `Image`. Absent de `DataTable`, `Form`, `GroupContainer`, `HtmlViewer`, `Screen` |
| `AccessibleLabel` | 64 contrôles, **classiques et modernes** (`Classic/TextInput`, `Classic/DropDown`, `Gallery`, `ModernButton`, `ModernTextInput`, `Switch`, `Toolbar`, `SpinButton`, `Breadcrumb`…). **Absent** de `Label`, `Classic/Button`, `Classic/CheckBox`, `Timer`, `Form`, `DataTable`, `GroupContainer`, `Header`, `InteractiveText` | `""` quand présent ; défaut non documenté pour `Gallery` |
| `Live` | **`Label` uniquement** (enum `Off`, `Polite`, `Assertive`) | `Live.Off` |
| `Role` | **`Label` uniquement** (enum `Default`, `Heading1`…`Heading4`) | `TextRole.Default` |
| `FocusedBorderColor`, `FocusedBorderThickness` | classiques (dont `Gallery`) ; **absents des modernes** | couleur = `Self.BorderColor` ; épaisseur `4` sur `Classic/Button` et `Classic/TextInput`, `0` sur `Label` |
| `ContentLanguage` | les 113 contrôles et `Screen` | `""` |

Côté runtime (inutile de le lire, juste pour situer) : le moteur publie déjà toutes ces valeurs au front, qui n'en exploite aucune ; `SetFocus` y est sans effet.

## Où mesurer, et comment

Deux terrains, **à distinguer dans le rapport** (ils divergent parfois) :

1. **Studio** — <https://make.powerapps.com>, application canvas vide ou existante, aperçu (`F5` / bouton Lecture). Pour les contrôles modernes : **Paramètres → Mises à jour → « Contrôles et thèmes modernes » activé**, puis rechargement de Studio.
2. **Player publié** — l'app enregistrée puis partagée avec un lien de lecture (`Fichier → Partager → lien`, ou `Power Apps` → « Ouvrir dans un navigateur »). C'est la référence : c'est ce que le runtime doit imiter. Si la publication est impossible (droits, environnement), le marquer et ne donner que Studio.

Méthodes :

- **DOM** : DevTools (F12) → Éléments. L'app tourne dans une **iframe** (`runtime-app.powerplatform.com` en moderne) : la cible se choisit en haut du panneau, ou via un clic droit sur le contrôle → « Inspecter ». Relever `tabindex`, `role`, `aria-*`, `lang`, la balise (`div`, `button`, `input`, `h1`…) et les styles **calculés** au focus (`border`, `outline`, `box-shadow`).
- **Nom accessible** : DevTools → panneau **Accessibilité** (sélectionner le contrôle, lire « Nom » / computed name) ; à défaut, l'extension axe ou `getComputedAccessibleNode` n'est pas disponible : se rabattre sur les attributs relevés (`aria-label`, `aria-labelledby`, texte du nœud, `title`) et **donner les trois**.
- **Ordre de tabulation** : cliquer dans l'app, puis `Tab` en notant la suite des contrôles focusés ; croiser avec l'ordre du DOM et les `tabindex`. Utile : dans la console de l'iframe, écouter le focus pour tracer la suite automatiquement :
  `document.addEventListener('focusin', e => console.log(e.target.id || e.target.tagName, e.target.getAttribute('tabindex')), true)`
- **Preuve** : pour chaque réponse, donner l'extrait DOM pertinent (copié, pas une description), la suite de tabulation observée, et une capture d'écran si le visuel compte (anneau de focus). Dater et nommer le terrain.

## L'app de relevé

Une app **vierge**, thème par défaut, un écran par groupe de questions (noms de contrôles imposés, pour que le rapport soit relisible). Taille d'écran laissée au défaut ; tous les contrôles visibles, non superposés, assez grands pour être distingués.

- **`Screen1` — `TabBasique`** (classiques) : `btnA` (`Classic/Button`, `Text="A"`), `btnB` (`Text="B"`), `txtA` (`Classic/TextInput`, `HintText="saisie A"`), `lblA` (`Label`, `Text="libellé"`), `rectA` (`Rectangle`), `icoA` (`Classic/Icon`), `chkA` (`Classic/CheckBox`, `Text="case"`), `ddA` (`Classic/DropDown`). Laisser **tous les `TabIndex` au défaut**.
- **`Screen2` — `TabOrdre`** : mêmes types, mais dans cet ordre de création et avec ces `TabIndex` : `btn1` = 3, `btn2` = 1, `txt1` = 0, `btn3` = 1 (doublon), `lbl2` = 2 (libellé avec un `TabIndex` positif), `btn4` = -1 (explicitement), `btn5` = 100. Ajouter un libellé `lblTrace` dont `Text` = une variable `Set` par le `OnSelect` de chaque bouton (pour voir ce qui déclenche).
- **`Screen3` — `Galerie`** : une collection `col` (3 lignes, `Nom` = "un"/"deux"/"trois"), `galItems` (`Gallery` vertical) contenant `lblNom` (`Label`, `Text=ThisItem.Nom`) et `btnLigne` (`Classic/Button`, `OnSelect=Set(vSel, ThisItem.Nom)`), plus `btnHors` hors de la galerie.
- **`Screen4` — `Accessible`** : `txtLib` (`AccessibleLabel="étiquette de saisie"`, `HintText="indice"`, `Tooltip="infobulle"`), `txtVide` (`AccessibleLabel=""`), `ddLib` (`AccessibleLabel="étiquette liste"`), `galAcc` (`Gallery`, `AccessibleLabel="étiquette galerie"`), `lblVivant1` (`Live=Polite`), `lblVivant2` (`Live=Assertive`), `lblVivant3` (`Live=Off`), `lblH1` (`Role=Heading1`), `lblH4` (`Role=Heading4`), `lblDef` (`Role=Default`) ; un bouton `btnChanger` qui change par formule le `Text` de `lblVivant2` et l'`AccessibleLabel` de `txtLib` (pour le dynamisme).
- **`Screen5` — `Focus`** : `btnFocus` (`Classic/TextInput` + `Classic/Button`) avec `FocusedBorderThickness` au défaut (4), `btnFin` avec `FocusedBorderThickness=8` et `FocusedBorderColor=Red`, `btnZero` avec `FocusedBorderThickness=0` ; `lblFocus` (`Label`, épaisseur 0 au défaut).
- **`Screen6` — `Moderne`** : `mbtn` (`ModernButton`), `mtxt` (`ModernTextInput`), `mchk` (`ModernCheckbox`), `mtog` (`ModernToggle`), `mdd` (`ModernDropdown`), `mcmb` (`ModernCombobox`), `mrad` (`ModernRadio`), `msli` (`ModernSlider`), `mtab` (`ModernTabList`), `mrat` (`ModernRating`), `mdat` (`ModernDatePicker`), `mnum` (`ModernNumberInput`), `mlink` (`ModernLink`), plus `msw` (`Switch`), `mtb` (`Toolbar`) et `msp` (`SpinButton`) si disponibles. Mettre `AccessibleLabel="étiquette <nom>"` sur ceux qui l'ont, et un `Text`/`Label` visible différent (ex. `mbtn` : `Text="Bouton visible"`, `AccessibleLabel="Nom accessible"`).
- **`Screen7` — `SetFocus`** : `txtCible` (`Classic/TextInput`), `btnVersCible` (`OnSelect=SetFocus(txtCible)`), `btnVersLbl` (`OnSelect=SetFocus(lblA)` avec un libellé sur l'écran), `btnVersGalerie` sur `Screen3` (`SetFocus(galItems)`), un écran `Screen8` atteint par `Navigate` depuis `btnNav`, avec `txtArrivee` premier contrôle et un libellé `lblPiste` montrant `ActiveScreen.Name`.

## Questions

Répondre à chacune par un verdict net (« oui/non/valeur ») + la preuve. `Studio` et `Player` séparés quand les deux ont été mesurés.

### A. `TabIndex` (classiques)

| # | Question |
|---|---|
| A1 | Valeurs par défaut réellement en jeu : quel `tabindex` DOM portent `btnA` (défaut 0), `txtA` (0), `lblA` (-1), `rectA` (-1), `icoA` (-1), `chkA` (0), `ddA` (0) ? Le `tabindex` est-il posé tel quel, ou traduit (absent / `-1` / `0`) ? |
| A2 | Suite de tabulation sur `TabBasique` : quels contrôles sont atteints, dans quel ordre, et que vaut cet ordre par rapport à l'ordre du DOM (les contrôles non interactifs, `lblA`/`rectA`/`icoA`, sont-ils sautés) ? |
| A3 | `TabOrdre` : la suite complète. Les `TabIndex` **positifs** passent-ils avant les `0` ? Tri ascendant ? Que fait le **doublon** (`btn2` = `btn3` = 1) : ordre du DOM, ordre de création ? Que fait `-1` explicite (`btn4`) : sauté, ou dernier ? Et `100` (`btn5`) ? |
| A4 | L'ordre est-il obtenu par attribut `tabindex` (le DOM reste dans l'ordre des sources) ou par **réordonnancement du DOM** ? Donner l'ordre des nœuds dans le DOM et leurs `tabindex` côte à côte. |
| A5 | Un contrôle non interactif avec `TabIndex` positif (`lbl2` = 2) prend-il vraiment le focus ? Si oui : quel attribut le rend focusable (`tabindex`, `role`, autre) et que déclenchent **Entrée** et **Espace** dessus (`OnSelect` ? rien ?) |
| A6 | Entrée et Espace sur un `Classic/Button` focusé déclenchent-ils `OnSelect` (vérifié par `lblTrace`) ? Idem Espace sur `Classic/CheckBox` (coche-t-il ?), flèches sur `Classic/DropDown`, `Classic/Radio`, `Classic/Slider`, Entrée dans `Classic/TextInput` ? |
| A7 | `TabIndex` changé **à l'exécution** (par une variable, `Set`) : l'ordre de tabulation suit-il immédiatement, sans rechargement ? |
| A8 | Bornes : `TabIndex` très grand (ex. 32767), négatif autre que -1 (ex. -5), décimal (`1.5`) — accepté ? effet ? (ce que le panneau de propriétés accepte et ce que le rendu fait) |
| A9 | `DisplayMode` : un contrôle en `Disabled` puis en `View` reste-t-il dans la suite de tabulation ? Quel `tabindex`/attribut porte-t-il alors (`disabled`, `aria-disabled`) ? |
| A10 | L'écran lui-même et l'app portent-ils un `tabindex`/`role` (ex. `role="application"`, `aria-label` avec le nom de l'écran) ? Le focus peut-il sortir de l'app vers le chrome du navigateur, et y revenir ? |

### B. Galeries et composants (classiques)

| # | Question |
|---|---|
| B1 | `Screen3` : la suite de tabulation traverse-t-elle **chaque ligne** de la galerie, ou une seule (puis les flèches déplacent la ligne sélectionnée) ? Donner les `tabindex` des nœuds de la galerie et de ses lignes. |
| B2 | Les **flèches** (haut/bas, gauche/droite) dans une galerie focusée changent-elles la ligne sélectionnée (`galItems.Selected`) ? `Entrée` sur une ligne joue-t-il `OnSelect` de la ligne ? `Home`/`End` ? |
| B3 | `TabIndex` d'un contrôle **dans le modèle** d'une galerie (`lblNom`, `btnLigne`) : un par ligne, tous identiques ? Quel ordre entre lignes ? |
| B4 | `TabIndex` de la galerie elle-même (défaut -1) : la mettre à 1 change-t-il quelque chose (la galerie devient-elle focusable comme un tout) ? |
| B5 | Ordre de tabulation à travers une **instance de composant** et une **galerie imbriquée** (si le temps le permet) : le DOM est-il aplati, l'ordre suit-il `TabIndex` de l'intérieur ? |

### C. Contrôles modernes (pas de `TabIndex`)

| # | Question |
|---|---|
| C1 | **Confirmer** : la propriété `TabIndex` est-elle absente du panneau des propriétés de `ModernButton`, `ModernTextInput`, `ModernDropdown`, `Switch`, `Toolbar`, `SpinButton`, `ModernCombobox`, `ModernTabList` ? (capture du panneau vide / liste des propriétés). Si elle existe malgré tout sur l'un d'eux, le dire explicitement. |
| C2 | `Screen6` : la suite de tabulation des modernes. Quel ordre la suit (ordre du DOM, ordre d'insertion dans l'arbre) et **que portent les nœuds** comme `tabindex` (0, -1, roving tabindex à l'intérieur d'un composite comme `ModernTabList`, `ModernRadio`, `ModernCombobox`) ? |
| C3 | Y a-t-il un moyen quelconque d'imposer l'ordre de focus d'un moderne (propriété, `SetFocus`, conteneur) ? |
| C4 | Comportement clavier par contrôle moderne, un par ligne : `ModernButton` (Entrée/Espace → `OnSelect` ?), `ModernCheckbox`, `ModernToggle` (Espace), `ModernDropdown` et `ModernCombobox` (ouverture, flèches, Entrée, Échap, saisie au clavier), `ModernRadio` (flèches), `ModernSlider` (flèches, pas), `ModernTabList` (flèches, Home/End), `ModernRating`, `ModernDatePicker` (saisie de date, calendrier au clavier), `ModernNumberInput`/`SpinButton` (flèches, pas), `ModernLink` (Entrée). Noter pour chacun : attributs `role`/`aria-*` relevés. |
| C5 | Un moderne en `DisplayMode.Disabled` / `.View` reste-t-il dans la suite de tabulation (`tabindex`, `disabled`, `aria-disabled`) ? |

### D. `AccessibleLabel`

| # | Question |
|---|---|
| D1 | `txtLib` : où tombe l'`AccessibleLabel` dans le DOM — `aria-label` sur le `<input>`, sur un conteneur, ou `aria-labelledby` vers un nœud caché ? Copier le fragment DOM complet du contrôle. |
| D2 | **Nom accessible** calculé de `txtLib` (panneau Accessibilité) : `AccessibleLabel` (« étiquette de saisie ») l'emporte-t-il sur `HintText` (« indice ») et sur `Tooltip` (« infobulle ») ? Le `Tooltip` pose-t-il un `title`, et ce `title` entre-t-il dans le nom ? |
| D3 | `txtVide` (`AccessibleLabel=""`) : quel nom accessible (vide, `HintText`, `name` d'attribut, autre) ? |
| D4 | Contrôles **sans** `AccessibleLabel` au catalogue (`btnA`, `chkA`, `lblA`) : confirmer l'absence dans le panneau, et donner leur nom accessible (texte visible ?). |
| D5 | `galAcc` : l'`AccessibleLabel` d'une galerie — sur quel nœud, avec quel `role` (`role="list"`/`grid`/`group`, `aria-label`) ? Les lignes ont-elles un rôle (`listitem`, `row`) ? |
| D6 | Modernes (`mbtn`, `mtxt`, `msw`, `msp`, `mtb`) : où tombe l'`AccessibleLabel`, et l'emporte-t-il sur `Text`/`Label` (le bouton affichant « Bouton visible » doit être nommé « Nom accessible » si l'étiquette gagne) ? |
| D7 | `AccessibleLabel` **dynamique** (formule changée par `btnChanger`) : le nom accessible suit-il sans rechargement ? |

### E. `Live` et `Role` (`Label` seulement)

| # | Question |
|---|---|
| E1 | `lblVivant1` (`Polite`), `lblVivant2` (`Assertive`), `lblVivant3` (`Off`) : attributs DOM relevés (`aria-live="polite"/"assertive"`, absent, `aria-atomic`, `role="status"`/`"alert"` ?). Sur le nœud du texte ou sur un conteneur ? |
| E2 | `Off` rend-il `aria-live="off"`, rien du tout, ou autre chose ? |
| E3 | `lblH1` (`Heading1`) et `lblH4` (`Heading4`) : balise réelle (`<h1>`, `<h4>`) ou `role="heading"` + `aria-level` ? Copier le DOM. `lblDef` (`Default`) : rien ? |
| E4 | Le niveau de titre influence-t-il le rendu visuel (taille de police imposée) ou seulement l'accessibilité ? |
| E5 | Ces deux propriétés existent-elles sur d'autres contrôles que `Label` dans le panneau (tester `Classic/TextInput`, `ModernText`) ? |

### F. Anneau de focus (classiques)

| # | Question |
|---|---|
| F1 | `btnFocus` au focus : styles **calculés** de l'anneau — `border`, `outline` (couleur, épaisseur, style), `box-shadow` ? Copier les règles CSS appliquées et les valeurs calculées. |
| F2 | `FocusedBorderThickness=4` (défaut) : l'anneau mesure-t-il 4 px ? Est-il dessiné **à l'intérieur** de la boîte du contrôle (le contrôle grandit-il, ou son contenu se décale-t-il) ? |
| F3 | `btnFin` (8 px, `Red`) : confirme-t-il l'épaisseur et la couleur ? |
| F4 | `btnZero` (0 px) et `lblFocus` (0 au défaut) : aucun anneau, ou un anneau par défaut du navigateur/player quand même ? |
| F5 | `FocusedBorderColor` suit par défaut `Self.BorderColor` : changer `BorderColor` change-t-il l'anneau ? |
| F6 | Les **modernes** ont-ils un anneau de focus (lequel, token Fluent) et est-il modifiable par une propriété ? |

### G. `SetFocus` et navigation d'écran

| # | Question |
|---|---|
| G1 | `btnVersCible` (`SetFocus(txtCible)`) : le focus passe-t-il au champ (visible, et `document.activeElement` dans la console) ? |
| G2 | `SetFocus` sur un **libellé** (`btnVersLbl`) : erreur (laquelle, message exact), silence, ou focus ? |
| G3 | `SetFocus` sur une **galerie** (`btnVersGalerie`) et sur un contrôle **dans une ligne** de galerie (`SetFocus(galItems.lblNom)`) : effet ? |
| G4 | `SetFocus` sur un contrôle **invisible** (`Visible=false`) ou sur un autre écran : effet, erreur ? |
| G5 | Après `Navigate(Screen8)` (`btnNav`) : où est le focus à l'arrivée (`document.activeElement`, premier contrôle, `<body>`, rien) ? Et au **démarrage** de l'app ? |
| G6 | `SetFocus` joue-t-il avant ou après la fin de la formule (deux `SetFocus` de suite dans un `OnSelect` : qui gagne) ? |

### H. Divers

| # | Question |
|---|---|
| H1 | `ContentLanguage` (sur un contrôle et sur l'écran) pose-t-il un attribut `lang` dans le DOM ? Lequel, à quel niveau ? |
| H2 | Raccourcis clavier réservés du player en exécution (Échap, F5, Ctrl+soustraction/plus pour le zoom, autre) : lesquels détournent une touche de l'app ? |

## Rapport attendu

Un fichier `rapport-clavier.md`, avec :

1. **En-tête** : date, environnement (URL de Studio, version si visible), app de relevé (nom, liens), terrains effectivement mesurés (`Studio` / `Player` / les deux), et ce qui n'a pas pu être mesuré.
2. **Une table par groupe** (A, B, C, D, E, F, G, H), une ligne par question : `#` · `terrain` · **verdict** (court et net) · **preuve** (extrait DOM / styles calculés / suite de tabulation / message d'erreur) · `référence de capture` le cas échéant.
3. **Suites de tabulation brutes** pour `TabBasique`, `TabOrdre`, `Galerie`, `Moderne` : la liste ordonnée des cibles focusées, avec pour chacune le nœud DOM et son `tabindex`.
4. **Écarts Studio ↔ player** : une section dédiée, même vide.
5. **Non établi** : la liste des questions sans réponse, avec la raison (droits, contrôle absent, comportement non reproductible). Ne pas combler par une supposition.

Règles : une réponse = une mesure. Pas d'extrapolation d'un contrôle à l'autre (« les autres modernes font pareil » ne vaut pas). Ne pas citer la documentation Microsoft comme preuve. Si un comportement dépend d'un réglage de l'app (thèmes modernes, taille d'écran, mode téléphone), l'écrire dans le verdict.

## Suite du relevé (nouvelle session)

État : [rapport-clavier.md](rapport-clavier.md) contient tous les verdicts (Player). Il reste les points de sa section « Non établi ». App de relevé : « Releve clavier » (`0bff9c7a-2742-4376-9bbe-37f2cd75a42b`), solution `PpTestPush`, environnement « Développement », écrans 1 à 9 déjà construits, boutons de navigation `< Sn` / `Sn >` en bas de chaque écran. Méthode de construction par collage YAML et ses pièges : mémoire `studio-yaml-paste`.

**Contrainte d'outillage** : l'app tourne dans une iframe d'une autre origine (`runtime-app.powerplatform.com`) ; l'outil JS de Chrome ne l'atteint pas. Les relevés DOM se font par l'utilisateur dans la console du player : F12, onglet Console, sélecteur de contexte en haut à gauche (« top ») sur l'iframe de l'app. Les scripts doivent utiliser `console.log` (pas `copy`, qui affiche `undefined`). Les écouteurs disparaissent au rechargement.

**1. Traceur de focus** (A9, G, vérifications) : à coller une fois, puis tabuler ; une ligne par élément focusé (`control` donne le nom du contrôle).
```js
document.addEventListener('focusin', e => { const t=e.target, cs=getComputedStyle(t); console.log(JSON.stringify({tag:t.tagName,control:t.getAttribute('appmagic-control'),tabindex:t.getAttribute('tabindex'),role:t.getAttribute('role'),disabled:t.disabled,aria:[...t.attributes].filter(a=>a.name.startsWith('aria-')).map(a=>a.name+'='+a.value),outline:cs.outline,boxShadow:cs.boxShadow,html:t.outerHTML.slice(0,250)})) }, true)
```
- **A9** (`btnDis` / `btnView`) : sur `Screen2`, tabuler de `btn5` à `btnBig` ; la ligne qui s'intercale entre les deux indique le bouton focusable. En parallèle : `console.log([...document.querySelectorAll('button')].map(b=>b.textContent.trim()+':'+b.disabled+':'+b.getAttribute('aria-disabled')+':'+b.getAttribute('tabindex')).join(' | '))`.

**2. Nœud de l'anneau de focus** (F2 pour `Classic/TextInput` et bouton au défaut) : coller, puis dans les 8 s cliquer dans l'app et tabuler sur le contrôle voulu (`txtFocus`, `btnFocus`, `btnFin`, `btnZero`, `btnBord` sur `Screen5`) ; répéter pour chaque contrôle.
```js
setTimeout(()=>console.log('RING',JSON.stringify([...document.querySelectorAll('.appmagic-borderfill-container')].map(x=>{const c=getComputedStyle(x),r=x.getBoundingClientRect();return {border:c.border,outline:c.outline,shadow:c.boxShadow,x:Math.round(r.x),y:Math.round(r.y),w:Math.round(r.width),h:Math.round(r.height)}}))),8000)
```
Comparer avec la même requête sans focus (existence de la surcouche hors focus).

**3. `lang` avec `ContentLanguage`** (H1) : dans Studio, mettre `ContentLanguage="en-US"` sur un contrôle et sur l'écran, publier, actualiser le player, puis :
```js
console.log(JSON.stringify({htmlLang:document.documentElement.lang,lang:[...document.querySelectorAll('[lang]')].map(e=>({tag:e.tagName,cls:(e.className||'').toString().slice(0,40),lang:e.getAttribute('lang')}))}))
```

**4. Nom accessible calculé** (D2) : dans DevTools, onglet Éléments, sélectionner l'`<input>` de `txtLib` (`Screen4`), panneau Accessibilité, relever « Name » et sa source ; idem `txtVide` (`AccessibleLabel=""`, `HintText="vide"`), `mbtn` (`Screen6`, « Nom accessible » contre « Bouton visible »), `btnChanger`. Noter aussi si le `title` entre dans le nom.

**5. Position de l'instance de composant dans le DOM** (B5) : sur `Screen9` :
```js
console.log([...document.querySelectorAll('[appmagic-control]')].map(e=>e.getAttribute('appmagic-control')).join(' > '))
```

**6. Rendu de valeurs limites** (A8) : dans Studio, mettre `TabIndex` à `99999` sur `btnBig` et à `-7` sur `btnNeg` (Écran 2), publier, actualiser, tabuler avec Entrée à chaque arrêt et lire `lblTrace` (ou utiliser le traceur 1 : `tabindex` relevé).

**7. Non faisables par touches ou à reprendre ailleurs** : H2 (raccourcis réservés du player : Échap, F5, `Ctrl +/-`) à tester à la main ; E5 `ModernText` (ajouter le contrôle dans l'app puis lister ses propriétés dans Studio) ; C3 (moyen d'imposer l'ordre de focus d'un moderne : essayer un conteneur, `SetFocus`) ; écarts Studio ↔ player (rejouer les suites de tabulation en aperçu Studio, `F5`).
