# RELEVES — à relever par l'interface (Studio / player)

Captures, clics, boutons. Nouvelle app vierge (voir « Construire l'app »), tablette 1366×768, fr-FR.

Résultats dans `RAPPORT-RELEVES.md` (`DatePicker`, `DataGrid` classique, début de `SelectionFill`).

## Reste à relever
- **`Attachments`** : ajout et suppression d'une pièce, « Non enregistré », effet du ×. Sélecteur de fichier natif : à la main. Modèle de données lu par les labels de `scrAttachments` (`nb`, `noms`, `tailles`).
- **`AddMedia`** : « Modifier l'image » avec image chargée, à la main. État `Media` / `FileName` lu par les labels de `scrAddMedia`.
- **`ModernDataGrid`, `SelectionFill`** : le fond d'une ligne cochée suit la couleur principale du thème (teinte très claire). Reste à mesurer la valeur sous deux thèmes (Power Apps, Rouge) pour désigner le slot ; le `rgb(255,217,41)` relevé avant n'est pas reproduit.

## Construire l'app
**État** : l'app « Releves interface » existe dans gd-dev, avec tous les écrans et contrôles ci-dessous (ceux du DOM compris). Player : `https://apps.powerapps.com/play/e/a6b6cf02-45d6-ebec-b3c6-24e59ed010fa/a/1c1c477f-997a-48ea-a87c-f1bddcc71bc9?tenantId=&hidenavbar=true&ecran=<écran>` ; `App.StartScreen` lit le paramètre `ecran` (`Switch(Param("ecran"), …)`), sinon `scrAddMedia`. Après une publication, le player sert l'ancienne version au premier chargement : recharger une seconde fois.

**Environnement** : gd-dev (`https://dev-gd.crm12.dynamics.com`), jamais l'environnement de l'entreprise. Studio → nouvelle app canevas vierge, format tablette 1366×768, langue fr-FR. Paramètres → Mises à jour → Nouveau → activer « Contrôles et thèmes modernes » (sinon le bouton Thème propose les thèmes classiques). Enregistrer et publier : les relevés se font dans le player publié.

**Structure** : l'app contient dès le départ **tous** les contrôles, ceux de l'interface comme ceux du DOM (l'agent des relevés DOM ne peut pas en ajouter). Un écran par contrôle (`scrDatePicker`, `scrAttachments`, `scrAddMedia`, `scrDataGrid`, `scrModernDataGrid`, `scrRadio`, `scrSlider`, `scrCircle`, `scrArrow`), contrôles nommés par préfixe (`dp`, `att`, `am`, `dg`, `mdg`, `rad`, `sld`, `cir`, `arr`). `scrRadio` a plusieurs options et `Layout` horizontal ; `scrSlider` deux sliders (`HandleSize` par défaut et une valeur explicite) ; `scrCircle` et `scrArrow` en tailles non carrées. **Mise en page** : chaque contrôle entièrement dans l'écran (1366×768), sans chevauchement, avec une marge d'au moins 20 px entre contrôles, et assez grand pour que rien ne déborde (texte, options, poignée, lignes de grille, barres de défilement). `Label` témoin juste au-dessus ou à côté, sans toucher le contrôle. Positions (`X`, `Y`, `Width`, `Height`) explicites dans le YAML. Pas de contrôles superflus, thème par défaut, aucune variable ou collection hors de ce qui sert un relevé.

**Collage YAML** (pas d'insertion un par un) :
1. Sur la page Studio, `navigator.clipboard.writeText(yaml)` via l'outil JS.
2. Clic droit sur le canevas, Échap, clic, attendre 1 s, `Ctrl+V`. Les écrans se collent d'un coup depuis l'arborescence (clic sur un écran, `Ctrl+V`) au format module : `Screens:` puis `<nom>:` avec `Properties:` et `Children:` ; les contrôles se collent sur un écran au format `- nom:` / `Control:` / `Properties:` (`As` refusé pour les écrans, PA1001).
3. Formule contenant `: ` : bloc `|-` puis `=…` à la ligne, sinon PA1001.
4. `Control:` = nom du catalogue (`Classic/DatePicker`, `Attachments`, `AddMedia`, `DataGrid`, `ModernDataGrid`, `Classic/Radio`, `Classic/Slider`, `Circle`, `Arrow`). Enfants de colonne sous `Children:` ; `ModernDataGridColumn` exige `Variant:` (`Textual`, `Number`, `Boolean`…) et son `Text` reste sur un espace réservé : le poser à `ThisItem.<champ>` (`Value` pour `Number` et `Boolean`). Les colonnes du `DataGrid` classique ne se collent pas : panneau « Champs », qui se bloque au deuxième champ.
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
