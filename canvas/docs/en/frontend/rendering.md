# Control rendering

Builds the tree of the current screen and renders each control from its published properties. What is rendered, control by control: [support](../support.md#rendered-controls). [Back](../frontend.md)

## Files

| File | Role |
|---|---|
| `src/render.tsx` | `REGISTRY`, `UNSUPPORTED` (notice of unsupported controls), `CurrentScreen`, `ControlNode`, footprint of non-rendered controls |
| `src/views/view.ts` | the views' contract: `ViewProps` (target, name, box, children, and the accessors bounded to the target), `textOf`, `optionText` (published label of a modern list option), `itemText` (label derived from a row, for `Breadcrumb`) |
| `src/views/classic/` | `Classic` catalog family, without Fluent: `index.tsx` (`ScreenView`, `LabelView`, `ButtonView`, `TextView`, `RectangleView`, `IconView`, `ImageView`, `GroupContainerView`), `gallery.tsx` (`GalleryView`: virtualized rows, `viewport`, position on `VisibleIndex`, flexible height measured per row), `form.tsx` (`FormView`, `DataCardView`), `slider.tsx` (`SliderView`), `choices.tsx` (`RadioView`, `RatingView`, `ListBoxView`), `toggles.tsx` (`CheckBoxView`, `ToggleView`: native `input` covering the visual box), `shapes.tsx` (`CircleView`, `ArrowView`: stretched SVGs; `TriangleView`, `PartialCircleView`, `StarView`, `OctagonView`, `PentagonView`, `HexagonView`: polygons and arcs observed in the player, border following the outline), `datatable.tsx` (`DataTableView`, `DataTableColumnView`: columns rendered as headers then per row) |
| `src/views/modern-grid.tsx` | `ModernDataGridView`, `ModernDataGridColumnView`: Fluent grid, columns in reverse YAML order, checkboxes, sort (`sort`), `viewport` |
| `src/views/modern.tsx` | `React` family, the `Modern*` controls mapped onto Fluent v9: button, input, checkbox, toggle, dropdown, combobox, radio, slider, text, spinner, progressbar, badge, rating, tablist, icon, number, date, card, link, information-button, avatar, persona, metric-card, avatar-group, card-gallery |
| `src/views/modern-attachments.tsx` | `ModernAttachmentsView`: empty modern attachments (drop zone, empty state, footer) |
| `src/views/fluent-v9.tsx` | `FluentV9` family: `HeaderView`, `InteractiveTextView`, `BreadcrumbView`, `ToolbarView`, `SpinButtonView`, `TableView` (`Switch` renders through `ModernToggleView`) |
| `src/views/mobile.tsx` | `Mobile` family: `DataWedgeScannerView` (transparent footprint, nothing on click — observed in the web player) |
| `src/views/mixed-reality.tsx` | `MixedReality` family: `ViewInMRView`, `ViewShapeInMRView`, `MeasureInMRView`, `AnnotateInMRView` (blue button, icon and text per `DisplayType`; the yellow banner on click is notified by the engine) |
| `src/views/view-3d.tsx` | `ViewIn3DView` (`MixedReality` family): 3D model through Babylon.js, loaded with the first model; `Items` pins, keyboard buttons, Reset, failure block |
| `src/style.ts` | published properties → CSS: conversions, `textStyle`, `boxStyle`, `chromeStyle`, `paddingStyle`, `valignStyle`, `ALIGN`, `iconSize`, classic and modern cursors |
| `src/a11y.ts` | focus, accessible names and `DisplayMode` from the published properties: `tabIndex`, `nameProps` (`aria-label`, `lang`), `interaction` (`disabled` / `aria-disabled` / `readOnly` / `inert` of the modern controls), `focusRing` (ring variables), `classicFocus` (class) |
| `src/icons.ts` | icon name → Fluent icon, outlined (`CLASSIC_ICONS`) or filled (`fluentIcon(name, true)`), for `ModernIcon`, `ModernButton`, the `Toolbar` and the modern grid columns; `classic-icons.ts` + `classic-icons.json`: the atlas of the 180 `Classic/Icon` icons (observed SVGs) |
| `src/field.ts` | `useField`: an input's local value (draft, `ack` rule, dropped on a new screen) — the only front end state that does not belong to the engine |
| `src/input.ts` | `keystrokes`: pace of sending the input (classic `DelayOutput`, modern `TriggerOutput`) |
| `src/index.css` | origin without margin, `box-sizing`, font inherited by the fields |

## Tree

- `CurrentScreen`: root of `screen.elements` (parent `null`).
- `ControlNode` (`memo`): one node per control, with the tree where to look for its children (the screen, or the enclosing component's definition), the instance and the enclosing rows. Children indexed by parent once per tree.
- Subscribed to its target (`useTarget`): re-renders when a batch touches the control. A re-rendered parent does not re-render its children (stable props: same elements, `NO_ROWS`).
- `Visible` false: nothing. Box: `position: absolute`, `X`, `Y`, `Width`, `Height`.
- `CanvasComponent`: clipped container; children of the definition (`screen.components[component]`, parent = component name), instance prefixed (`cmpA`, nested: `cmpA/cmpB`).
- Type absent from `REGISTRY` or `null`: dashed footprint, `name · type`.

## Views

A view receives `ViewProps`: `id` (the target), `name`, `box` (position), `children` (rendered children), and the `Target` accessors — `read`, `cell`, `rowsOf`, `selectedOf` — that `ControlNode` holds from its `useTarget(id)`. A view therefore receives neither `instance` nor `rows`: it has nothing to build another control's key with ([state](state.md#hooks-and-reading-rules)).

- The classic controls need neither Fluent nor the catalog: properties resolved by the engine, applied as inline style.
- Events: `client.select(id)` on click; input through `useField` (`field.ts`), which sends at the pace of `keystrokes`: `input` at each keystroke, or after the pause when `DelayOutput`/`TriggerOutput.Delayed` set one, `null` for `FocusOut` (nothing before leaving the field); the pending value goes before the `client.change(id)` of leaving the field and of Enter.
- Local value of a field: `useField({ cell, target, remote, toValue })`, shared by the three inputs (`TextView`, `ModernTextInputView`, `ModernNumberInputView`) — draft set on typing, dropped when the received `ack` reaches the last `seq` sent by the field and no value is waiting for the end of the pause; until then, the published value is ignored. Dropped, with the pending value, when the published screen changes (reconnection: the engine no longer awaits a response).
- Date field (`ModernDatePickerView`): outside `useField`, because it publishes on validation (Enter, blur) and not on typing; Fluent's DatePicker holds the current text, `date.ts` parses it and formats it in the page's locale (`i18n.ts`).
- `textOf`: displayed text of a value; error → `⚠ message`.
- Lists (`ModernDropdown`, `ModernCombobox`, `ModernRadio`, `ModernTabList`, `Breadcrumb`): the rows come from `rowsOf()`, the choice from `selectedOf()`, the labels from `textsOf()` (the `ItemDisplayText` evaluated by the engine, empty if blank or in error, without fallback) — `Breadcrumb`, without `ItemDisplayText`, derives its own from the `Items` table the protocol publishes for these controls. **`Items` and `rows` are aligned by position**: the protocol guarantees that `rows` carries the identities in `Items` order, all of a list's rows being loaded; an identity is looked up through an identity → index map built once per render (`rowIndexOf`), not by repeated `indexOf` (which would be nested for a multiple-choice list).
- OneGrid Table (`Table`): `textsOf()` carries a single text, the source's total row count (`CountRows` of `Items`, delegated for a paged table), shown in the footer instead of the loaded rows.
- `DisplayMode`: two rules, both observed on the player.
  - Classic (`views/classic/`): the button leaves the tab order in `View` as in `Disabled` (its native `disabled`); the field is `disabled` only in `Disabled` and `readOnly` in `View`.
  - Modern: `interaction(read)` (`a11y.ts`) — `Disabled` → `disabled` (out of the tab order), `View` → `aria-disabled`, or `readOnly` for an input field; the control therefore stays reachable in `View` and its cursors do not change. The handlers test `inert` (mode other than `Edit`): nothing goes to the engine.

## Focus and accessible names

The front end knows neither the catalog nor the controls here: it reads published values. Observations and full rules: [support](../support.md#focus-and-accessible-names).

- **Tabbing** (`tabIndex`): published `TabIndex` ≥ 0 → `tabindex="0"`, negative → `"-1"`, absent → nothing set. The modern controls do not have the property: their Fluent components handle focus (tabster), the front end does not interfere. The tab order therefore follows the DOM order, that of the sources published by the engine — nothing is sorted.
- **Name and language** (`nameProps`): `aria-label` only if `AccessibleLabel` is filled, on the control's interactive element (the `<input>`, the `<button>`, the node Fluent designates); `lang` only if `ContentLanguage` is filled. The screen carries `aria-label` with its name, without role.
- **Element without its own semantics**: a `div` made reachable takes `role="button"` (the player sets it on a label whose `TabIndex` is ≥ 0); a heading has no role to set, its tag carries it. Only two views concerned: `Label` (role) and shapes and icons (bare `div`s).
- **Label**: `Role` chooses the tag (`h1`…`h4`, otherwise `div`), `Live` sets `aria-live` and `aria-atomic="true"` (`Off`: nothing). The player wraps the text in a `role="presentation"` node and puts the announcement on the inner node: here a single box, same attributes.
- **Ring** (`focusRing` + `classicFocus` class): `FocusedBorderThickness` in `FocusedBorderColor` passed as CSS variables, `index.css` sets them on `:focus` and removes the browser's ring. The modern control keeps the Fluent ring, without a property changing it.
- **Requested focus**: the batch carries `focus`, `Store` keeps it in `Status`, and `App`'s effect calls `getElementById(target)?.focus()` after rendering. Target outside the screen: nothing is set, no error — like the player.

## Style

- `cssColor`: `#rrggbbaa` → `rgb()` / `rgba()`.
- `textStyle`: `Color`, `Font`, `Size`, `FontWeight`, `Italic`, `Underline`, `Strikethrough`, `Align`, `LineHeight`.
- `tone`: color of a property, or of its `Disabled*` variant in `Disabled`.
- `boxStyle`: background, border, radii (label, rectangle…); in `View`, the border is not drawn (observed).
- `chromeStyle`: `boxStyle` + color; `View` keeps the normal colors, without dimming (observed); background and color fallbacks passed by the view.
- `buttonCursor`, `fieldCursor`: cursors observed on the player — the classic button keeps `pointer` in the three modes, the field has `text` in `Edit` and `default` otherwise.
- `modernButtonCursor`, `modernFieldCursor`, `modernCheckCursor`: cursors of the modern controls — `not-allowed` in `Disabled` for buttons and fields, `default` for checkbox and toggle.
- `displayMode`: `Edit` by default.

## Extending

One file per catalog family (`reference/controls.json`): `Classic`, `React`, `FluentV9`, `Mobile`, `MixedReality`. A family becomes a folder when it passes ~700 lines or when a group of its controls shares code beyond the simple common helper — the first case is `classic/`, with the galleries, forms and tables the [ROADMAP](../../../ROADMAP.md#frontend-à-rendre) carries (`classic/gallery.tsx`, `classic/form.tsx`, `classic/inputs.tsx`…). The `React` family is the only one already close to the limit.

- **Classic control**: a view in `views/classic/` (styles through `style.ts`), an entry `'Catalog/Type': View` in `REGISTRY`, a row in [support](../support.md#rendered-controls).
- **Modern control**: a view in `views/modern.tsx` (`React` family) or `views/fluent-v9.tsx` (`FluentV9` family), a Fluent v9 component wired to the published properties and its interaction modes through `interaction` (`a11y.ts`), an entry in `REGISTRY`, a row in [support](../support.md#rendered-controls).
- **Container control**: the view renders `children` in its box.
- **Input**: `useField` (`field.ts`); the pace is passed at each keystroke (`type(next, delay)`), the text → value conversion in `toValue` if it differs from the text.
- **Icon**: an entry in `classic-icons.json` for `Classic/Icon`, in the `icons.ts` table (outlined and filled) for the modern controls.
- **Focus and names**: `a11y.ts` (published values → attributes) and `index.css` (the `classicFocus` class); a view rendering an interactive element spreads `nameProps(read)`, a classic view takes `tabIndex`, `focusRing` and the class.
- **Focus and tabbing**: wired ([#focus-and-accessible-names](#focus-and-accessible-names)); what remains with the rendered galleries is carried by the [ROADMAP](../../../ROADMAP.md#frontend-à-rendre).
