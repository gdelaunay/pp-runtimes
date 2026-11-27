# Controls

Behavior of the controls: input, choice lists, galleries, forms, local components, timers. Parts of `Runtime` (`partial`), called by `ComputePropertyAsync` ([runtime](runtime.md)). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Runtime.Controls.cs` | property dispatch (`PropertyAsync`, `ComputePropertyAsync`, `Media`), cell keys (`KeyAsync`), focus (`RequestFocusAsync`); input, choice lists, `SetProperty`, `Reset`; gallery rows and paging (`LinesAsync`, `Paged`, `Sorted`, `LoadMore`) |
| `Runtime.Galleries.cs` | current row, row identities (`RowId`), `ThisItem`, `Selected`, `Select` |
| `Runtime.Forms.cs` | mode, cards, validation, `SubmitForm` |
| `Runtime.Components.cs` | local components |
| `Runtime.Timers.cs` | virtual clock, timers |
| `Runtime.Playback.cs` | `Audio`/`Video` players: state reported by the browser (`Time`, `Duration`, `Paused`), `OnStart`/`OnPause`/`OnEnd` |
| `Runtime.Charts.cs` | charts: click reported by the browser (`ChartAsync`) → `Selected`, `SelectedItems`, `OnSelect`; `Items.*` columns projected at load (`AppLoader.ChartItems`: `__Labels`, `__SeriesN`, `SeriesLabels`) |

## Input

`Inputs` table: control (catalog type) → (output, input that initializes it). E.g. `ModernTextInput`: `Text` ← `Default`; `ModernDatePicker`: `SelectedDate` ← `DefaultDate`. The output is the typed value (`_overrides`), otherwise the input's formula.

`SetPropertyAsync("Ctrl.Prop", v)`: stores the typed value (`SetInputAsync`), then runs `OnChange` (`OnCheck` / `OnUncheck` for a boolean). A typed value keeps the input of the moment (`_entries`): if the input changed, the output is the input and the typed value is cleared (`InputOrNewEntryAsync`, on read, and at the end of the action for all typed values: `SettleInputsAsync`). `OnChange` coming from the UI (`ChangeAsync`): only if the output differs from that of the last `OnChange` (`_committed`), otherwise from the input. `ResetControl`: clears the control's typed values; gallery: default selection; timer: stop, `Value` at 0.

**Key of a typed value** (`KeyAsync`, also the key of a cell: [runtime](runtime.md#reactivity)): `Control.Property`, suffixed with the row identity of the enclosing galleries (`RowId`: `#@3`, `#pptst_ppprojetid=<guid>`, `#@3#@1` in nested galleries; a typed value follows its record; property of a gallery outside its rows: those of the outer galleries only), prefixed with the instance for an inner control of a component, whose rows are also those of the galleries enclosing the instance (`Enclosing`: `cmpLigne/lblValeur.Text#@2`).

## File drop

`FilesAsync(target, files)` (`files` message): `AddMedia` stores the last file as typed values of `Media` (its URI) and `FileName`, then runs `OnChange`; `Attachments` stores the whole list as the typed value of `Attachments` (table `Name`, `Value`), then runs `OnAddFile` if a URI appeared, `OnUndoRemoveFile` if a saved attachment (from `Items`) came back, `OnRemoveFile` if one disappeared. These outputs (`FileOutputs`) only come from there: without a drop, `Media` and `FileName` blank, `Attachments` empty table; `Reset` clears them like the other typed values.

## Choice lists

`Selections` table: control → (default input, `Pick`, first row if no default). `Pick`: `Text` (value of the `Value` column or of the first), `Record`, `Table`. `SelectionPropertyAsync` computes `Selected`, `SelectedItems`, `SelectedText` from `Items`, the typed values (`SetProperty` on `Selected`) then the default input. The rows are compared field by field (`Same`), table columns ignored. A choice (`PickAsync`) plays `OnChange` if the selection changed; the `Toolbar`, a list of buttons, plays `OnSelect` on every click.

## Galleries

A data table (`DataTable`) and a modern grid (`ModernDataGrid`) are galleries for the engine (`Element.IsGallery`): their columns are their template. The grid has a multiple selection: rows checked by `pick` (`_checked`, in checking order; `Selected`: the last, `SelectedItems`: all, blank without check) and a sort by column (`SortAsync`, `_sort`) applied in `LinesAsync`. The card gallery (`ModernCardGallery`) shares this selection (`Checks`), without sort or search: the UI sends one card in single choice, the toggled set in multiple. So does the OneGrid Table (`Table`), one row at a time; its `TableDataField` children (internal template absent from the catalogue) are loaded as data table columns (`AppLoader.TableField`: `FieldDisplayName` header, `Text(ThisItem.<FieldName>)` cell); without `Items`, no row is published ("not connected" state), like the `DataGrid`.

State: `_rows` (row being evaluated, 1 = first), `_selected` (chosen row: identity, last position, counts `_writes` and `_ops` of its source at the last reading; key = gallery + rows of the enclosing galleries: `SelectionKeyAsync`).

- `Lines` (`LinesAsync`): rows of `Items`, identities and positions, computed once per value of `Items` (kept with its cell).
- **Paging**: a gallery on an app table (`Paged`: `Items` cites a table of the `.msapr`, local collections excluded) only loads `PageSize` (100) rows; `LoadMore` (called by `ViewportAsync`) adds batches of 100 when the window nears the end of the loaded rows (`PageMargin` = 20). Delegated `Items` (`QueryTable`, or the table itself: `SourceTable.All`): each batch is a page read from the source (`LoadAsync`), no cap; otherwise (`AddColumns` on a query…) the rows read, truncated in memory. Rows loaded per `Items` cell (a nested gallery pages per enclosing row), atom `p:<gallery>` ([runtime](runtime.md#reactivity)). Observed in Studio. A new value of `Items` — write, `Refresh`, changed query — reloads an **unsorted** gallery: loading back to `PageSize` and window at the start (`ResetWindow`, [publication](runtime.md#publication)) — observed on the published player; Studio's preview keeps the loading ([support](../support.md#galleries)). A **sorted** gallery (`Sorted`: `Items` cites a `Sort`/`SortByColumns`) does not reload: it keeps its rows and its window.
- `RowId`: identity of a record: `key=value` if it carries the primary key of a `.msapr` table, otherwise `@n`, assigned to the object (`ConditionalWeakTable`: a recreated record, even identical, gets another). `RowKeyAsync`: that of the current row, for the keys.
- `Selected` (`SelectedRecord`): columns of the row and template controls (`ControlRecord` bound to the row: `PropertyInRowAsync`); `__Row`: columns only; `__Copy`: `Selected` with the values of the controls copied (`Copy`); targets of the `Patch` and `Collect` rewrite. Form: `Item` reduced to the columns of its source.
- `RowAsync`: current row, otherwise selected.
- `SelectedRowAsync`: chosen (`Select`), where its record is (`RowId`) as long as it is present; once gone, its fate depends on the source's writes since the last reading (`OpsFor(g)` = sum of the `_ops` counter per atom of the atoms its `Items` cite) — observations N1 and N10 ([support](../support.md#galleries)): two or more operations (the `Remove` with another write) → first row; only one → app table or sorted gallery: selection lost (0), otherwise (unsorted collection) the row at the position; without write → the position, bounded. A sorted gallery (`Sorted`) loses its selection at any write or `Refresh`, even if its row stays loaded; an unsorted gallery reloaded with the selection beyond the loaded rows falls back to the first row. Otherwise `Default`, otherwise the first; 0 if empty. Position and counts recorded at each read.
- `InRowAsync(gallery, row, action)`: evaluates in a row.
- `ThisItemAsync(scope, isSelected)`: row of the gallery (with `IsSelected` if the formula uses it, to keep the table row in `Patch(T, ThisItem, …)`), or record of the form.
- `GalleryPropertyAsync`: `Selected`, `AllItems` (loaded rows of a paged gallery), `AllItemsCount`, `TemplateHeight`/`TemplateWidth`, `VisibleIndex` (UI window: `WindowAsync`, `Runtime.Publish`).
- `SelectAsync(e, row?, child?)`: `Select(control)` runs its `OnSelect`; `Select(gallery, row, control?)` selects the row then runs the `OnSelect` of the control (or of the gallery) in that row; a gallery control also selects its row.
- A control read outside its row (elsewhere on the screen, or in a row of another gallery) is the one of the selected row.
- Property of the gallery itself: outside its rows (`OutsideRows`: `Items`, `Default`, formula without `ThisItem`), otherwise specific to each row (`TemplateFill`…).
- Nested galleries: the inner one's `Items` see the outer one's `ThisItem`; selection and typed values specific to each outer row.

## Forms

`FormState` per form (`_forms`): `Mode`, `Record` (submitted), `LastSubmit`, `Error`, `ErrorKind`. `IsForm`: `Form`, `FormViewer`. Card (`IsCard`): direct child of a form with `DataField`.

- Displayed record (`FormRecordAsync`): empty in New mode, otherwise the last submitted, otherwise `Item`.
- Initial mode: `FormViewer`: View; otherwise `DefaultMode`, else Edit.
- `FormPropertyAsync`: `Mode`, `DisplayMode` (without formula: View in View mode, otherwise Edit), `Updates`, `Unsaved` (a typed value in the form), `LastSubmit`, `Error`, `ErrorKind`, `Valid`. `ThisItem` of the cards: `FormRecordAsync`.
- `CardValidAsync`: valid if `CardErrorAsync` is blank (`CardFilledAsync`: required filled in; then the column's constraint). `Valid` of the form: all the cards.
- `UpdatesAsync`: `DataField` of each card → value of its `Update`; `null` if a card has an error.
- `SubmitAsync`: View mode: no effect. Invalid form: nothing written, `Error`, `ErrorKind.Validation`, `OnFailure`. Otherwise `Patch` (Edit) or `Collect` (New) into `DataSource`, then `OnSuccess` (the form switches to Edit on the submitted record) or `OnFailure` (`ErrorKind.Sync`, error recorded for `Errors`).
- `FormActionAsync`: `NewForm`, `EditForm`, `ViewForm`, `ResetForm` (`ResetFormControls` clears the cards' typed values), `SubmitForm`.

## Components

Definition (`Element` of kind `Component`): a screen whose custom properties are those of the element. `_instances` stack: current instance.

- `InInstanceAsync(instance, action)`: evaluates for an instance; in a formula of the definition, `cmpX` designates the current instance.
- `ComponentPropertyAsync`: property of the definition read in an instance, or instance property without its own formula: that of the definition, evaluated for the instance. Input: formula of the instance, otherwise `Default` of the definition.
- `CallComponentAsync(component, function, args)`: body in the definition (`OutputFunction`, `Action`) or on the instance (`InputFunction`, `Event`, otherwise `Default`). Parameters in scope (locals). Instance body evaluated in the app's scope. Without body: `true` (behavior) or blank.
- `ResetComponentAsync`: clears the typed values prefixed with `instance/`, then the definition's `OnReset`.
- Library components: definitions loaded with the app's ([loading](loading.md)), run here like local components; library not found: opaque instance.

## Timers

Virtual clock in ms. Time only advances at the end of a test step (`AdvanceTimersAsync`, called by `TestRunner`): up to the next due time of the current screen's timers; those of the other screens are paused. Host clock (`Clock`, real time of the [dev runtime](hosting.md)): `AdvanceTimersAsync` only reaches the past due times, `NextTimerEnd` gives the next one.

- State: `_running` (start, due time), `_starts` (`Start` at the last observation), `_values` (displayed `Value`), `_paused` (elapsed time of a stopped timer).
- `ShowTimersAsync(screen)`: starts the timers with `AutoStart` or `Start` true.
- End of step: `Start` turned true: start (`OnTimerStart`); turned false: stop (the `Value` is frozen, the next start resumes).
- Due time (start + `Duration`): `OnTimerEnd`, restart if `Repeat`.
- `Value`: elapsed time, recorded at each advance only; `OnTimerStart` sees the previous value.
- `ResetTimer`: stop, `Value` at 0.

## Extending

- Input control: a row in `Inputs`.
- Choice list: a row in `Selections`.
- New control with its own state: `XxxPropertyAsync` method in a new `Runtime.Xxx.cs`, plugged into `ComputePropertyAsync`; state reset in `ResetControls`; read and written with an atom ([runtime](runtime.md#reactivity)).
