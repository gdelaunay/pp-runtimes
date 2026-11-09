# Rendu des contrôles

Construit l'arbre de l'écran courant et rend chaque contrôle d'après ses propriétés publiées. Ce qui est rendu, contrôle par contrôle : [support](../support.md#rendu). [Retour](../frontend.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `src/render.tsx` | `REGISTRY`, `CurrentScreen`, `ControlNode`, emprise des contrôles non rendus |
| `src/controls.tsx` | vues classiques : `ScreenView`, `LabelView`, `ButtonView`, `TextView`, `RectangleView`, `IconView` |
| `src/modern.tsx` | vues modernes (Fluent v9) : `ModernButtonView`, `ModernTextInputView`, `ModernCheckboxView`, `ModernToggleView`, `ModernDropdownView`, `ModernComboboxView`, `ModernRadioView`, `ModernSliderView`, `ModernTextView`, `ModernSpinnerView`, `ModernProgressBarView`, `ModernBadgeView`, `ModernRatingView`, `ModernTabListView`, `ModernIconView`, `ModernNumberInputView`, `ModernDatePickerView`, `ModernCardView`, `ModernLinkView`, `ModernInformationButtonView`, `ModernAvatarView` (et `HeaderView`, `InteractiveTextView`, `BreadcrumbView`, `ToolbarView`, `SpinButtonView` pour la famille FluentV9) |
| `src/style.ts` | propriétés publiées → CSS : conversions, `textStyle`, `boxStyle`, `chromeStyle`, `paddingStyle`, `valignStyle`, curseurs modernes |
| `src/icons.ts` | `CLASSIC_ICONS` : valeur de `Classic/Icon` → icône Fluent |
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

Une vue reçoit `ViewProps` : `id` (cible), `name`, `instance`, `rows`, `read` (valeur d'une propriété du contrôle), `box` (position), `children` (enfants rendus).

- Les classiques n'ont besoin ni de Fluent ni du catalogue : propriétés résolues par le moteur, appliquées en style inline.
- Événements : `client.select(id)` au clic ; saisie par `keystrokes` : `input` à chaque frappe, ou après 0,5 s sans frappe quand `DelayOutput` est vrai, la valeur en attente partant avant le `client.change(id)` de la sortie du champ et d'Entrée.
- Valeur locale d'un champ (`TextView`) : posée à la frappe, tombée quand l'`ack` reçu atteint le dernier `seq` envoyé par le champ et qu'aucune valeur n'attend la fin de la pause ; d'ici là, la valeur publiée est ignorée. Abandonnée, avec la valeur en attente, quand l'écran publié change (reconnexion : le moteur n'attend plus de réponse).
- `textOf` : texte affiché d'une valeur ; erreur → `⚠ message`.
- `DisplayMode` : bouton `disabled` en `View` comme en `Disabled` ; champ `disabled` seulement en `Disabled`, `readOnly` en `View` (comme dans le player, relevé).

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

- **Contrôle classique** : une vue dans `controls.tsx` (styles par `style.ts`), une entrée `'Type/Du/Catalogue': Vue` dans `REGISTRY`, une ligne dans [support](../support.md#rendu).
- **Contrôle moderne** : une vue dans `modern.tsx`, un composant Fluent v9 câblé sur les propriétés publiées, une entrée dans `REGISTRY`, une ligne dans [support](../support.md#rendu).
- **Contrôle conteneur** : la vue rend `children` dans sa boîte.
- **Icône** : une entrée dans `CLASSIC_ICONS`.
- **Focus et tabulation** : `TabIndex` publié sans usage, `AccessibleLabel` et les attributs `role`/`aria-live` non posés — à câbler avec l'interaction ([ROADMAP](../../ROADMAP.md#frontend-à-rendre)).
