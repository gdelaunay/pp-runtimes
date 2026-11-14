# RELEVES — à relever par l'interface (Studio / player)

Captures, clics, boutons. Nouvelle app vierge (voir « Construire l'app »), tablette 1366×768, fr-FR.

## À relever
- **`DatePicker`** (classique) : liste des années pilotée au clavier (look et comportement).
- **`Attachments`** : ajout et suppression d'une pièce, « Non enregistré », effet du ×. Modèle de données (propriétés exposées, lues via des labels).
- **`AddMedia`** : « Modifier l'image » avec image chargée. État `Media` / `FileName`.
- **`DataGrid` classique (déprécié)** : « Aucun élément à afficher » (`Items` vide, avec `Items: =Table()` ou collection vide) vs « Cette table n'est connectée à aucunes données » (`Items` non défini).
- **`ModernDataGrid`, `SelectionFill`** (relevé `rgb(255,217,41)`) : quel slot du thème ? Changer la couleur du thème et relire le fond d'une ligne cochée.

## Construire l'app
**Environnement** : gd-dev (`https://dev-gd.crm12.dynamics.com`), jamais l'environnement de l'entreprise. Studio → nouvelle app canevas vierge, format tablette 1366×768, langue fr-FR. Paramètres → Mises à jour → Nouveau → activer « Contrôles et thèmes modernes » (sinon le bouton Thème propose les thèmes classiques). Enregistrer et publier : les relevés se font dans le player publié.

**Structure** : l'app contient dès le départ **tous** les contrôles, ceux de l'interface comme ceux du DOM (l'agent des relevés DOM ne peut pas en ajouter). Un écran par contrôle (`scrDatePicker`, `scrAttachments`, `scrAddMedia`, `scrDataGrid`, `scrModernDataGrid`, `scrRadio`, `scrSlider`, `scrCircle`, `scrArrow`), contrôles nommés par préfixe (`dp`, `att`, `am`, `dg`, `mdg`, `rad`, `sld`, `cir`, `arr`). `scrRadio` a plusieurs options et `Layout` horizontal ; `scrSlider` deux sliders (`HandleSize` par défaut et une valeur explicite) ; `scrCircle` et `scrArrow` en tailles non carrées. **Mise en page** : chaque contrôle entièrement dans l'écran (1366×768), sans chevauchement, avec une marge d'au moins 20 px entre contrôles, et assez grand pour que rien ne déborde (texte, options, poignée, lignes de grille, barres de défilement). `Label` témoin juste au-dessus ou à côté, sans toucher le contrôle. Positions (`X`, `Y`, `Width`, `Height`) explicites dans le YAML. Pas de contrôles superflus, thème par défaut, aucune variable ou collection hors de ce qui sert un relevé.

**Collage YAML** (pas d'insertion un par un) :
1. Sur la page Studio, `navigator.clipboard.writeText(yaml)` via l'outil JS.
2. Clic droit sur le canevas, Échap, clic, attendre 1 s, `Ctrl+V`.
3. Formule contenant `: ` : bloc `|-` puis `=…` à la ligne, sinon PA1001.
4. `Control:` = nom du catalogue (`Classic/DatePicker`, `Attachments`, `AddMedia`, `DataGrid`, `ModernDataGrid`). Enfants de colonne sous `Children:`.
5. Collage refusé (PA2108 : propriété inconnue ; « Type incompatible » : variable déjà typée autrement) : corriger la propriété et recoller.
6. Gros collage : Studio met 20 à 60 s à digérer. Attendre avant de capturer.

**Données** : `scrDataGrid` et `scrModernDataGrid` lisent une collection créée dans `OnVisible` de l'écran (`ClearCollect`, 5 à 10 lignes, une colonne texte, une nombre, une booléenne). Variante vide : `Items: =Table()`.

**Lire une valeur** : un `Label` par propriété (`"nom=" & …`) puis capture zoomée, ou un bouton `Copy(JSON(expr))` puis lecture du presse-papiers (`navigator.clipboard.readText()`, ou `Get-Clipboard -Raw` en PowerShell pour les textes longs). Ne lire que les sorties déclarées dans `canvas/reference/controls.json`.

**Pièges** :
- Les menus Insérer / Nouvel écran s'ouvrent un clic sur deux : vérifier par capture avant de cliquer, sinon la frappe part dans la barre de formule et écrase `Fill`.
- Studio est dans une iframe cross-origin : JS et `read_page` n'y accèdent pas (le player non plus pour le DOM : voir `RELEVES DOM.md`).
- « Modifications non enregistrées » à tort : naviguer avec `force` ; le verrou d'édition se reprend via « Remplacer ».
- Les événements souris synthétiques ne font pas de vrai glissé ni d'appui `:active` : ces gestes se font à la main.

Les relevés DOM (`RELEVES DOM.md`) se font après ceux-ci, dans la même app.
