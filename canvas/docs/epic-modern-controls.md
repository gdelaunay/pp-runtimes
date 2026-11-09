# Epic : Contrôles modernes — registre Fluent v9

Objectif : rendre les contrôles modernes (`family: React` nommés `Modern*`, `family: FluentV9`) avec des composants Fluent v9 câblés sur les propriétés publiées par le moteur.

Prérequis acquis : le moteur résout déjà les valeurs (thème, couleurs, DisplayMode, TriggerOutput publié), le transport pousse les lots, `keystrokes` existe. Le front a un `FluentProvider` pour le chrome et six vues classiques.

---

## 1. TriggerOutput et curseurs modernes (socle d'interaction)

À faire avant les vues, pour que chaque vue arrive avec ses règles de saisie et ses curseurs déjà en place.

- [x] `input.ts` : étendre `keystrokes` pour gérer les trois règles modernes (`Keypress` = delay 0, `Delayed` = ~1 s, `FocusOut` = pas d'input pendant la frappe, tout au blur).
- [x] Règle commit : moderne → `change` seulement à la sortie du champ, Entrée **ne** fait **pas** `change` (contrairement au classique).
- [x] `style.ts` : ajouter les curseurs modernes — `modernButtonCursor` (`not-allowed` en Disabled, `pointer` sinon), `modernFieldCursor` (`not-allowed` en Disabled, `text` en Edit/View), `modernCheckCursor` (`default` en Disabled, `pointer` sinon, pour checkbox et toggle).
- [x] Composants Fluent forcent `not-allowed` nativement en `disabled` ; nos helpers ajoutent le curseur sur le wrapper.

---

## 2. Premières vues (registre + controls.tsx)

Mapping direct vers les composants `@fluentui/react-components` déjà importés.

- [x] `ModernButton` → `Button` (appearance, disabled, aria-disabled en View, onClick → `client.select`)
- [x] `ModernTextInput` → `Input` / `Textarea` (value, placeholder, maxLength, disabled/readOnly, TriggerOutput, curseur)
- [x] `ModernCheckbox` → `Checkbox` (checked, label, disabled, onChange → `client.input` + `client.change`)
- [x] `ModernToggle` → `Switch` (checked, label, disabled, onChange → `client.input` + `client.change`)
- [x] Entrées correspondantes dans `REGISTRY` (`render.tsx`)
- [x] Test de rendu (projette `testdata.ts`, DOM HTML vérifié)

---

## 3. Listes et sélection

- [x] `ModernDropdown` → `Dropdown` + `Option` (Items lues du moteur, pick, curseur `not-allowed` en Disabled)
- [x] `ModernCombobox` → `Combobox` (Items, SelectMultiple, pick, curseur)
- [x] `ModernRadio` → `RadioGroup` + `Radio` (Items, Layout vertical/horizontal, pick, curseur `default` en Disabled)
- [x] `ModernTabList` → `TabList` + `Tab` (Items, onTabSelect, sélection)

---

## 4. Affichage et feedback

- [x] `ModernText` → div stylé (Text, Color, Size, Align, Wrap)
- [x] `ModernIcon` → rendu d'une icône Fluent par son nom (réutilise `CLASSIC_ICONS`, même mapping que le contrôle classique)
- [x] `ModernCard` → `Card` (children via le conteneur, `CardHeader` avec `Title` et `Subtitle`, `Description` dans le corps, `Fill`, `BorderRadius`, `DropShadow`, `LayoutDirection`, disabled en Disabled)
- [x] `ModernSpinner` → `Spinner` (label)
- [x] `ModernProgressBar` → `ProgressBar` (value, min, max → ratio 0..1)
- [x] `ModernBadge` → `Badge` (text)

---

## 5. Saisie avancée

- [x] `ModernDatePicker` → `<input type="date">` (natif navigateur, simple et fonctionnel ; le moteur publie SelectedDate en texte ISO)
- [x] `ModernSlider` → `Slider` (min, max, value, onChange → `client.input` + `client.change`)
- [x] `ModernNumberInput` → `Input` avec `inputMode="decimal"` (min, max, value, TriggerOutput, onChange)
- [x] `ModernRating` → `Rating` (max, value, onChange)

---

## 6. Divers et conteneurs

- [x] `Switch` (FluentV9 family) → alias de `ModernToggleView` dans le REGISTRY
- [x] `Header` → div flex avec titre, nom utilisateur
- [x] `Breadcrumb` → `Breadcrumb` + `BreadcrumbButton` (Items, pick)
- [x] `Toolbar` → conteneur `role="toolbar"` avec `children`
- [x] `InteractiveText` → texte cliquable souligné, `client.select`
- [x] `SpinButton` → `SpinButton` (value, min, max, step, onChange → `input` + `change`)
- [x] `ModernLink` → `Link` Fluent avec URL
- [x] `ModernInformationButton` → bouton `subtle` `circular` avec `title` (tooltip)
- [x] `ModernAvatar` → `Avatar` Fluent (Name, Image, Appearance, Shape)

---

## 7. Thème de l’app dans son propre `FluentProvider`

- [x] Champ `theme` du lot : le record `App.Theme` complet (`Name`, `Font`, `Colors` — les 16 teintes et `PrimaryForeground`), publié au premier lot puis seulement quand le thème change (`Runtime.Publish`, `Hosting/DevSession`). Les records n'entrent pas dans `props`, d'où le champ dédié.
- [x] `Status.theme` lu par `useAppTheme` (`theme.ts`), mémoïsé sur la valeur publiée.
- [x] Rampe → `BrandVariants` : `Darker70`…`Darker10` = 10…70, `Primary` = 80, `Lighter10`…`Lighter80` = 90…160 ; `#rrggbbaa` du fil → hex sans alpha de Fluent.
- [x] `createLightTheme` toujours : un thème moderne Power Apps garde son canvas clair, quelle que soit la luminance de `Primary` (le joueur ne bascule jamais) — c'est `PrimaryForeground`, déjà calculé par le moteur, qui s'adapte. Faute de thème publié ou de rampe complète, le défaut de Fluent.
- [x] `PrimaryForeground` sur `colorNeutralForegroundOnBrand` et `colorNeutralStrokeOnBrand`, `Font` sur `fontFamilyBase`.
- [x] `<FluentProvider theme={thème de l’app}>` monté autour de `<CurrentScreen />` dans `App.tsx` (l'écran est l'enfant direct de ce provider, lui dans le canvas du chrome) — les tokens internes (hover, anneau de focus, fonds) suivent la couleur de l'app, visible sur un `ModernButton appearance="primary"` en thème custom.
- [x] Coût bundle/runtime nul : mêmes paquets, un second `<style>` de tokens, un re-render quand le thème change.

---

## Critères de fin

- Chaque vue rendue : la fixture l'exerce, le clic/saisie part sur le fil, le curseur et `DisplayMode` sont conformes aux relevés du protocole.
- Le registre couvre au moins les contrôles réellement utilisés dans les apps de test existantes.
- TriggerOutput câblé sur tous les champs modernes (TextInput, Combobox, NumberInput).
- Pas de régression sur les vues classiques.
