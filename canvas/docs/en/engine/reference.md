# Control catalog

Property types and default values of each canvas control: what `Loading` ([loading](loading.md#catalog)) uses to type an app. The `reference/` folder also carries the anchor table of the theme computation ([typing](typing.md#types)). [Back](../engine.md)

## Files

| File | Content | Origin |
|---|---|---|
| `reference/controls.json` | 118 controls (60 Classic, 28 React = modern, 10 FluentV9, 5 MixedReality, 5 Mobile, 5 AIBuilder, 3 Copilot, 2 Geospatial) | maintained here, from observations in Studio |
| `reference/app-screen.json` | `App` and `Screen` | written by hand (pp-toolkit) |
| `reference/studio/insert-pane.json` | Studio's Insert pane: categories, labels and type inserted by each entry, children inserted with their parent, catalog controls that Studio no longer inserts. Studio-specific: not read by the runtime, not embedded | observed in Studio 3.26112.12, on 20/11/2026 |
| `reference/hue-snapping.json` | luminance anchor table of the theme computation (360 triplets), read by `Typing/BrandPalette` ([typing](typing.md#types)) | extracted from `microsoft/fluentui` |

The three files at the root of `reference/` are embedded in the assembly (`EmbeddedResource` on `reference/*.json`, logical name `reference/<file>`); the first two are read by `Catalog`. `controls.json` and `app-screen.json` are maintained here; `hue-snapping.json` is a copy of `theme-designer/src/colors/hueMap.ts` (`hueToSnappingPointsMap`). The runtime does not generate them.

## Origin

- **`controls.json`**: seeded by `describe_control` from Studio's `canvas-authoring` MCP server (through pp-toolkit's `scripts/controls-dump.mjs` and `controls-parse.mjs`), then fixed from observations: the observation is authoritative, `describe_control` is often wrong ([differences](#differences-from-describe_control)). List of controls, families and versions observed in the Insert pane of Studio 3.26112.12, on 20/11/2026. Descriptions in Studio's language (French).
- **`app-screen.json`**: the MCP describes neither `App` nor `Screen`. Property names checked with `compile_canvas` (any other property: "Unknown property"); types, enums and descriptions from the official docs (`object-app.md`, `control-screen.md`); property without type: undocumented. The file's `_source` key recalls it.
- **`hue-snapping.json`**: the 360 `hueToSnappingPointsMap` triplets from `microsoft/fluentui`, `packages/react-components/theme-designer/src/colors/hueMap.ts` ([Fluent theme computation](../fluent-theme-calcul.md)).
- In the [gdelaunay/pp-toolkit](https://forgejo.gdelaunay.fr/gdelaunay/pp-toolkit.git) repository, commit `8534f58`: `reference/controls/README.md` and `scripts/controls-*.mjs` are authoritative for the generation.
- Vocabulary extended locally in `app-screen.json`, understood by `Typing/Types.Property`: `Table(Value: Number)` (one-column table, where the MCP does not type `App.SizeBreakpoints`) and `Theme` (record of the modern theme, `App.Theme`). The `default` values of `App` and `Screen` are observations of the published controls of Studio exports (`msapp/Controls/<id>.json`), not from the docs: the file's `_source` key recalls it.

## Format

`controls.json`: object `control name → definition`.

| Key | Meaning | Read by the runtime |
|---|---|---|
| `name` | control name (`Button`, `Classic/TextInput`, `ModernTextInput`…) | yes |
| `nesting.replicates` | the control replicates its children (gallery, form): opens a `ThisItem` scope | yes |
| `inputs`, `outputs` | input, output properties — both are readable, only inputs can be set | yes |
| `inputs.<p>.default`, `outputs.<p>.default` | default formula of the property, taken as its value when the app sets none | yes (`Element.Defaults`) |
| `variantInputs.<variant>` | inputs specific to a variant | yes |
| `autoLayoutInputs`, `gridLayoutInputs` | inputs of a `GroupContainer` child (auto layout, grid) | yes |
| `version` | version inserted by Studio at the observation (`Control: <name>@<version>`); absent: not observed | no |
| `family` | `Classic`, `React` (modern), `FluentV9`, `MixedReality`, `Mobile` (native mobile controls), `AIBuilder`, `Copilot`, `Geospatial`; tells which front-end file the view belongs in (`catalog.test.ts`) | no |
| `variant`, `layout`, `nesting.supports` / `yamlChildren` / `componentDescendants` | | no |

A property: `type` (`Text`, `Number`, `Boolean`, `Color`, `DateTime`, `Date`, `Image`, `Enum`, `Behavior`, `Formulas`, `Record`, `Table`…), `default` (formula), `enum` (name) and `values`. Other keys (`required`, `description`): ignored.

`app-screen.json`: same definitions under the `App` and `Screen` keys (`inputs`, `outputs`), plus `_source`.

## Use by the engine

- `Catalog.Controls`: by name, case-insensitive. `AppLoader` looks up a control's type there (`Control` without `@version`).
- Types of the readable properties (`Props`), default formulas (`Defaults`), enums (`Catalog.Enums()` → `AppTypes`).
- A control absent from the catalog: `Control = null`, opaque element.
- Control-specific behaviors (input, choice lists): `Inputs` and `Selections` tables of `Runtime.Controls` ([controls](controls.md)), not the catalog.

## Catalog limits

- `variant.filtered` (pp-toolkit): list of variants reduced by Microsoft to those "expected for agents"; others exist. Exception: the gallery, completed with the 14 `BrowseLayout_…_ver5.0` variants observed in Studio, and with a `Layout` per variant (`Layout.Horizontal` for the horizontal ones, `Layout.Vertical` otherwise), which the `TemplateSize` default reads.
- Components (`Component`, `CodeComponent`): not described.

## Differences from describe_control

Fixes of `controls.json` and `app-screen.json` relative to what `describe_control` returns, to reapply when an entry is seeded again:

- Families: `describe_control` puts AI, geolocation, Copilot and the barcode reader in `MixedReality`, and the native mobile controls (`Geolocation`, `DataWedgeScanner`, `NativePdfViewer`, `NativePenInput`) in `React`.

- Controls' `On…` properties: `Behavior` (the extraction types them `Boolean`).
- Enum defaults reduced to `""` (36 `BorderStyle`, `Font`, `Align`, `FontWeight` entries: modern controls, `Header`, `InteractiveText`, `Toolbar`): removed — they do not type.
- `Header`: `Logo` and `UserImage` typed `Image` (the extraction gives them as `Record`; the player renders them as `img`).
- `ModernButton`: `Size` default at 14 (the extraction gives 24; surveyed: 14px text in the player, `Size` not set on insertion); `ModernLink`: `Size` default at 15 (the extraction gives 26; DOM observation: 15 px). `ModernTextInput`, `ModernNumberInput`, `ModernDropdown`, `ModernCombobox`, `ModernDatePicker`, `ModernRadio`, `ModernTabList`: `Size` default at 14 (the extraction gives 24 or 26); `ModernText`: 15 (the extraction gives 26); `ModernCheckbox`, `ModernToggle`: 0, Fluent's size (the extraction gives 24; observed: `Size` 0 in Studio, 14px label in the player). `ModernBadge`, `ModernSpinner`: 0, Fluent's size; `ModernInformationButton`: 15 (the extraction gives 24; observed in Studio: 12px badge, 16px spinner label, 24px info icon).
- `Video`: `Width` × `Height` defaults at 484 × 272 (the extraction gives 575 × 323; observed: size on insertion, `Width` and `Height` not set).
- Enum outputs without a name: `Mode` → `FormMode` (`Form`, `EntityForm`), `ErrorKind` → `ErrorKind` (`Form`), `DisplayMode` → `DisplayMode` (all).
- `App`: outputs `Width`, `Height`, `DesignWidth`, `DesignHeight`; `Theme` typed `Theme`.

## Updating

Every observation in Studio goes straight into `controls.json`; the file is not regenerated. Check with `dotnet test engine`, whose loading and typing tests depend on the catalog.

`hue-snapping.json` does not follow Studio but `microsoft/fluentui` (`master` branch): to copy again from `hueMap.ts` if the Theme Designer changes its anchor points — `ThemeTests` would see it.

## Extending

- Property missing or wrongly typed on a control: fix it in `controls.json` from an observation, and note the difference if it comes from `describe_control` ([differences](#differences-from-describe_control)). No workaround in the code.
- Property of `App` or `Screen`: `app-screen.json`.
- Absent control: seed its entry with `describe_control` (pp-toolkit's `controls-dump.mjs`: .NET 10 SDK via `dnx`, an app open in Studio with co-authoring enabled), then check it by observation. Without an entry, it stays opaque.
