# Rendu des contrôles

Construit l'arbre de l'écran courant et rend chaque contrôle d'après ses propriétés publiées. Ce qui est rendu, contrôle par contrôle : [support](../support.md#contrôles-rendus). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/render.tsx` | `REGISTRY`, `UNSUPPORTED` (encart des non supportés), `CurrentScreen`, `ControlNode`, emprise des contrôles non rendus |
| `src/views/view.ts` | le contrat des vues : `ViewProps` (cible, nom, boîte, enfants, et les accesseurs bornés à la cible), `textOf`, `optionText` (libellé publié d'une option de liste moderne), `itemText` (libellé dérivé d'une ligne, pour `Breadcrumb`) |
| `src/views/classic/` | famille `Classic` du catalogue, sans Fluent : `index.tsx` (`ScreenView`, `LabelView`, `ButtonView`, `TextView`, `RectangleView`, `IconView`, `ImageView`, `GroupContainerView`), `gallery.tsx` (`GalleryView` : lignes virtualisées, `viewport`, position sur `VisibleIndex`, hauteur flexible mesurée par ligne), `form.tsx` (`FormView`, `DataCardView`), `slider.tsx` (`SliderView`), `choices.tsx` (`RadioView`, `RatingView`, `ListBoxView`), `toggles.tsx` (`CheckBoxView`, `ToggleView` : `input` natif recouvrant la boîte visuelle), `shapes.tsx` (`CircleView`, `ArrowView` : SVG étirés ; `TriangleView`, `PartialCircleView`, `StarView`, `OctagonView`, `PentagonView`, `HexagonView` : polygones et arcs relevés au player, bordure suivant le contour), `datatable.tsx` (`DataTableView`, `DataTableColumnView` : colonnes rendues en en-têtes puis par ligne) |
| `src/views/modern-grid.tsx` | `ModernDataGridView`, `ModernDataGridColumnView` : grille Fluent, colonnes à l'envers du YAML, cases, tri (`sort`), `viewport` |
| `src/views/modern.tsx` | famille `React`, les contrôles `Modern*` mappés sur Fluent v9 : bouton, saisie, checkbox, toggle, dropdown, combobox, radio, slider, text, spinner, progressbar, badge, rating, tablist, icon, number, date, card, link, information-button, avatar, persona, metric-card, avatar-group, card-gallery |
| `src/views/modern-attachments.tsx` | `ModernAttachmentsView` : pièces jointes modernes à vide (zone de dépôt, état vide, pied) |
| `src/views/fluent-v9.tsx` | famille `FluentV9` : `HeaderView`, `InteractiveTextView`, `BreadcrumbView`, `ToolbarView`, `SpinButtonView`, `TableView` (`Switch` se rend par `ModernToggleView`) |
| `src/views/mobile.tsx` | famille `Mobile` : `DataWedgeScannerView` (emprise transparente, rien au clic — relevé au player web) |
| `src/views/mixed-reality.tsx` | famille `MixedReality` : `ViewInMRView`, `ViewShapeInMRView`, `MeasureInMRView`, `AnnotateInMRView` (bouton bleu, icône et texte selon `DisplayType` ; le bandeau jaune du clic est notifié par le moteur) |
| `src/views/view-3d.tsx` | `ViewIn3DView` (famille `MixedReality`) : modèle 3D par Babylon.js, chargé au premier modèle ; épingles d'`Items`, boutons clavier, Réinitialiser, bloc d'échec |
| `src/style.ts` | propriétés publiées → CSS : conversions, `textStyle`, `boxStyle`, `chromeStyle`, `paddingStyle`, `valignStyle`, `ALIGN`, `iconSize`, curseurs classiques et modernes |
| `src/a11y.ts` | focus, noms accessibles et `DisplayMode` d'après les propriétés publiées : `tabIndex`, `nameProps` (`aria-label`, `lang`), `interaction` (`disabled` / `aria-disabled` / `readOnly` / `inert` des modernes), `focusRing` (variables de l'anneau), `classicFocus` (classe) |
| `src/icons.ts` | nom d'icône → icône Fluent, en trait (`CLASSIC_ICONS`) ou pleine (`fluentIcon(nom, true)`), pour `ModernIcon`, `ModernButton`, la `Toolbar` et les colonnes de grille moderne ; `classic-icons.ts` + `classic-icons.json` : l'atlas des 180 icônes de `Classic/Icon` (SVG relevés) |
| `src/field.ts` | `useField` : la valeur locale d'une saisie (brouillon, règle de l'`ack`, abandon au nouvel écran) — le seul état du front qui n'appartient pas au moteur |
| `src/input.ts` | `keystrokes` : rythme d'envoi de la saisie (`DelayOutput` classique, `TriggerOutput` moderne) |
| `src/index.css` | repère sans marge, `box-sizing`, police héritée par les champs |

## Arbre

- `CurrentScreen` : racine de `screen.elements` (parent `null`).
- `ControlNode` (`memo`) : un nœud par contrôle, avec l'arbre où chercher ses enfants (l'écran, ou la définition du composant englobant), l'instance et les lignes englobantes. Enfants indexés par parent une fois par arbre.
- Abonné à sa cible (`useTarget`) : se re-rend quand un lot touche le contrôle. Un parent re-rendu ne re-rend pas ses enfants (props stables : mêmes éléments, `NO_ROWS`).
- `Visible` faux : rien. Boîte : `position: absolute`, `X`, `Y`, `Width`, `Height`.
- `CanvasComponent` : conteneur rogné ; enfants de la définition (`screen.components[composant]`, parent = nom du composant), instance préfixée (`cmpA`, imbriquée : `cmpA/cmpB`).
- Type absent de `REGISTRY` ou `null` : emprise en pointillés, `nom · type`.

## Vues

Une vue reçoit `ViewProps` : `id` (la cible), `name`, `box` (position), `children` (enfants rendus), et les accesseurs de `Target` — `read`, `cell`, `rowsOf`, `selectedOf` — que `ControlNode` tient de son `useTarget(id)`. Une vue ne reçoit donc ni `instance` ni `rows` : elle n'a pas de quoi fabriquer une clé d'un autre contrôle ([state](state.md#hooks-et-règles-de-lecture)).

- Les classiques n'ont besoin ni de Fluent ni du catalogue : propriétés résolues par le moteur, appliquées en style inline.
- Événements : `client.select(id)` au clic ; saisie par `useField` (`field.ts`), qui envoie au rythme de `keystrokes` : `input` à chaque frappe, ou après la pause quand `DelayOutput`/`TriggerOutput.Delayed` la posent, `null` pour `FocusOut` (rien avant la sortie du champ) ; la valeur en attente part avant le `client.change(id)` de la sortie du champ et d'Entrée.
- Valeur locale d'un champ : `useField({ cell, target, remote, toValue })`, partagé par les trois saisies (`TextView`, `ModernTextInputView`, `ModernNumberInputView`) — brouillon posé à la frappe, tombé quand l'`ack` reçue atteint le dernier `seq` envoyé par le champ et qu'aucune valeur n'attend la fin de la pause ; d'ici là, la valeur publiée est ignorée. Abandonné, avec la valeur en attente, quand l'écran publié change (reconnexion : le moteur n'attend plus de réponse).
- Champ date (`ModernDatePickerView`) : hors `useField`, car il publie à la validation (Entrée, blur) et non à la frappe ; le DatePicker de Fluent tient le texte en cours, `date.ts` l'analyse et le met en forme à la locale de la page (`i18n.ts`).
- `textOf` : texte affiché d'une valeur ; erreur → `⚠ message`.
- Listes (`ModernDropdown`, `ModernCombobox`, `ModernRadio`, `ModernTabList`, `Breadcrumb`) : les lignes viennent de `rowsOf()`, le choix de `selectedOf()`, les libellés de `textsOf()` (l'`ItemDisplayText` évalué par le moteur, vide s'il est blank ou en erreur, sans repli) — `Breadcrumb`, sans `ItemDisplayText`, dérive le sien de la table `Items` que le protocole publie pour ces contrôles-là. **`Items` et `rows` sont alignés par position** : le protocole garantit que `rows` porte les identités dans l'ordre d'`Items`, toutes les lignes d'une liste étant chargées ; une identité se cherche par une map identité → index construite une fois par rendu (`rowIndexOf`), pas par `indexOf` répété (qui serait imbriqué pour une liste à choix multiple).
- Table OneGrid (`Table`) : `textsOf()` porte un seul texte, le total de lignes de la source (`CountRows` d'`Items`, délégué pour une table paginée), affiché au pied à la place des lignes chargées.
- `DisplayMode` : deux règles, toutes deux relevées au player.
  - Classiques (`views/classic/`) : le bouton sort de la tabulation en `View` comme en `Disabled` (son `disabled` natif) ; le champ est `disabled` seulement en `Disabled` et `readOnly` en `View`.
  - Modernes : `interaction(read)` (`a11y.ts`) — `Disabled` → `disabled` (hors tabulation), `View` → `aria-disabled`, ou `readOnly` pour un champ de saisie ; le contrôle reste donc atteignable en `View` et ses curseurs ne changent pas. Les gestionnaires testent `inert` (mode autre qu'`Edit`) : rien ne part au moteur.

## Focus et noms accessibles

Le front ne connaît ni le catalogue ni les contrôles ici : il lit des valeurs publiées. Relevés et règles complètes : [support](../support.md#focus-et-noms-accessibles).

- **Tabulation** (`tabIndex`) : `TabIndex` publié ≥ 0 → `tabindex="0"`, négatif → `"-1"`, absent → rien n'est posé. Les modernes n'ont pas la propriété : leurs composants Fluent règlent le focus (tabster), le front ne s'en mêle pas. L'ordre de tabulation suit donc l'ordre du DOM, celui des sources publiées par le moteur — rien n'est trié.
- **Nom et langue** (`nameProps`) : `aria-label` seulement si `AccessibleLabel` est rempli, sur l'élément interactif du contrôle (l'`<input>`, le `<button>`, le nœud que Fluent désigne) ; `lang` seulement si `ContentLanguage` est rempli. L'écran porte `aria-label` avec son nom, sans rôle.
- **Élément sans sémantique propre** : un `div` rendu atteignable prend `role="button"` (le player le pose sur un libellé dont `TabIndex` est ≥ 0) ; un titre n'a pas de rôle à poser, sa balise le porte. Seulement deux vues concernées : `Label` (rôle) et les formes et icônes (`div` nus).
- **Libellé** : `Role` choisit la balise (`h1`…`h4`, sinon `div`), `Live` pose `aria-live` et `aria-atomic="true"` (`Off` : rien). Le player emballe le texte dans un nœud `role="presentation"` et met l'annonce sur le nœud intérieur : ici une seule boîte, même attributs.
- **Anneau** (`focusRing` + classe `classicFocus`) : `FocusedBorderThickness` en `FocusedBorderColor` passés en variables CSS, `index.css` les pose sur `:focus` et coupe l'anneau du navigateur. Le moderne garde l'anneau Fluent, sans propriété qui le modifie.
- **Focus demandé** : le lot porte `focus`, `Store` le garde dans `Status`, et l'effet de `App` appelle `getElementById(cible)?.focus()` après le rendu. Cible hors de l'écran : rien ne se pose, aucune erreur — comme au player.

## Style

- `cssColor` : `#rrggbbaa` → `rgb()` / `rgba()`.
- `textStyle` : `Color`, `Font`, `Size`, `FontWeight`, `Italic`, `Underline`, `Strikethrough`, `Align`, `LineHeight`.
- `tone` : couleur d'une propriété, ou de sa variante `Disabled*` en `Disabled`.
- `boxStyle` : fond, bordure, rayons (label, rectangle…) ; en `View`, la bordure n'est pas dessinée (relevé).
- `chromeStyle` : `boxStyle` + couleur ; `View` garde les couleurs normales, sans atténuation (relevé) ; replis de fond et de couleur passés par la vue.
- `buttonCursor`, `fieldCursor` : curseurs relevés dans le player — le bouton classique garde `pointer` dans les trois modes, le champ a `text` en `Edit` et `default` sinon.
- `modernButtonCursor`, `modernFieldCursor`, `modernCheckCursor` : curseurs des contrôles modernes — `not-allowed` en `Disabled` pour boutons et champs, `default` pour checkbox et toggle.
- `displayMode` : `Edit` par défaut.

## Étendre

Un fichier par famille du catalogue (`reference/controls.json`) : `Classic`, `React`, `FluentV9`, `Mobile`, `MixedReality`. Une famille devient un dossier quand elle passe ~700 lignes ou quand un groupe de ses contrôles partage du code au-delà du simple helper commun — le premier cas est `classic/`, avec les galeries, formulaires et tables que le [ROADMAP](../../../ROADMAP.md#frontend-à-rendre) porte (`classic/gallery.tsx`, `classic/form.tsx`, `classic/inputs.tsx`…). La famille `React` est la seule déjà proche de la borne.

- **Contrôle classique** : une vue dans `views/classic/` (styles par `style.ts`), une entrée `'Type/Du/Catalogue': Vue` dans `REGISTRY`, une ligne dans [support](../support.md#contrôles-rendus).
- **Contrôle moderne** : une vue dans `views/modern.tsx` (famille `React`) ou `views/fluent-v9.tsx` (famille `FluentV9`), un composant Fluent v9 câblé sur les propriétés publiées et ses modes d'interaction par `interaction` (`a11y.ts`), une entrée dans `REGISTRY`, une ligne dans [support](../support.md#contrôles-rendus).
- **Contrôle conteneur** : la vue rend `children` dans sa boîte.
- **Saisie** : `useField` (`field.ts`) ; le rythme se passe à chaque frappe (`type(next, delay)`), la conversion texte → valeur dans `toValue` si elle diffère du texte.
- **Icône** : une entrée dans `classic-icons.json` pour `Classic/Icon`, dans la table de `icons.ts` (trait et plein) pour les modernes.
- **Focus et noms** : `a11y.ts` (valeurs publiées → attributs) et `index.css` (la classe `classicFocus`) ; une vue qui rend un élément interactif étale `nameProps(read)`, une vue classique prend `tabIndex`, `focusRing` et la classe.
- **Focus et tabulation** : cablés ([#focus-et-noms-accessibles](#focus-et-noms-accessibles)) ; ce qui reste avec les galeries rendues est porté par le [ROADMAP](../../../ROADMAP.md#frontend-à-rendre).
