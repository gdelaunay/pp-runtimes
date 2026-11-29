# UI ↔ runtime protocol

Contract between a UI and the dev runtime ([hosting](hosting.md)), the same for any front end. The engine holds the app's state; the UI displays what it publishes and sends back the user's events. [Back](README.md)

## Connection

```
dotnet run --project engine/src -- dev [<app folder>] [--port 5180]
```

WebSocket on `ws://localhost:5180/ws/<id>`, JSON text messages. The id is the open app's: the page chooses it over HTTP (`POST /app`) before plugging in ([hosting](hosting.md#host-http)); `/ws` without an id only answers if there is a single open app. Each connection has its own app state (two tabs: two states, possibly two different apps). On connection, the runtime starts the app (`App.OnStart`, start screen) and sends the whole screen.

## One origin

`pp-canvas-runtime dev` serves the front end, the host HTTP **and** the WebSocket on the same origin: `GET /` (and its resources, see [hosting](hosting.md#served-front-end)), `/app`, `/fs`, `/media/<id>/<name>`, `/image/<id>/…`, `/blob/<id>` and `/ws/<id>`. The front end plugs into its own origin. In front end development, Vite (`npm run dev`, `http://localhost:5173`) holds the page and proxies these same paths to the engine: an equivalent way, a single origin for the front end.

## Runtime messages

One message per processed event, with what changed during the action; one message when a timer is due if something changed.

| Field | Present | Meaning |
|---|---|---|
| `ack` | always | `seq` of the processed event; 0: startup; `null`: timer due |
| `busy` | always | `false`; a `{"busy": true}` message alone is sent when an action lasts more than 150 ms |
| `app` | startup | the app's display settings: mode (`Fixed`: the design canvas is scaled; `Responsive`: it follows the viewport), design dimensions, locked ratio, status bar, display name (`name`: `AppName` of `Resources/PublishInfo.json`, otherwise `Name` of `Properties.json`, which the archive encodes in base64), the app's screens in order (`screens`, for the host's screens panel) |
| `theme` | startup, then theme changed | the app's modern theme: the `App.Theme` record as is — `Name`, `Font` (CSS list) and `Colors` (the 16 shades `Darker70`…`Lighter80` and `PrimaryForeground`) |
| `focus` | action that ran `SetFocus` | focus target: control key (`txtNom`, `btnOk#@3`, `cmpA/txtSaisie`) — the front end finds it and puts the focus on it |
| `effects` | action that ran `Launch`, `Copy`, `Download`, `Print`, `SaveData`, `ClearData` or `Notify` | effects on the browser, in order: `{kind, value?, replace?, data?, type?, timeout?, once?}` — `launch` (URL, parameters included; `replace`: in place of the page), `copy` (text), `download` (URL), `print`, `save` (name, rows in `data`), `clear` (name; absent: all the app's data), `notify` (text; `type`: `Information`, `Error`, `Warning`, `Success`; `timeout` in ms, 0: until closed; `once`: built-in player banner, once per session — closed, it does not come back) |
| `error` | on error | the event's error: unknown target, vanished row, failing formula |
| `screen` | new screen | screen tree; the message then carries the whole screen, the previous screen's values no longer count |
| `transition` | new screen reached through a transition | `ScreenTransition` of the arrival (`Fade`, `Cover`, `UnCover`, `CoverRight`, `UnCoverRight`): the UI animates the screen left and the new one ([support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md)) |
| `rows` | rows changed | gallery or list key → identities of **all** its loaded rows, in `Items` order ([batches of 100](#what-the-ui-must-do) for a gallery on a table) |
| `selected` | selection changed | gallery or list key → identities of the selected rows: one for a gallery (none: empty gallery), several for a multiple-choice list (`ComboBox`) |
| `props` | values changed | cell key → value |

Outside a batch, during an action: `{"confirm": {"id": 1, "message": "…", "title": "…", "subtitle": "…", "confirmButton": "…", "cancelButton": "…"}}`, the question of `Confirm` (missing options: `null`, the front end uses its default texts, Confirm and Cancel). The action is suspended until the `confirmed` answer; its batch arrives afterwards, with its `ack`.

Startup (`Runtime` test app, excerpt):

```json
{ "ack": 0, "busy": false,
  "app": { "mode": "Fixed", "width": 640, "height": 1136, "maintainAspectRatio": true, "showStatusBar": false, "name": "PP Runtime - Canvas" },
  "focus": "txtNom",
  "theme": { "Name": "PowerAppsTheme",
    "Font": "'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif",
    "Colors": { "Darker70": "#061724ff", …, "Primary": "#0f6cbdff", …, "Lighter80": "#ebf3fcff", "PrimaryForeground": "#ffffffff" } },
  "screen": { "name": "Accueil",
    "elements": [
      { "name": "Accueil", "control": "Screen", "parent": null, "component": null },
      { "name": "txtNom", "control": "Classic/TextInput", "parent": "Accueil", "component": null },
      { "name": "btnAjouter", "control": "Classic/Button", "parent": "Accueil", "component": null },
      { "name": "lblTitre", "control": "Label", "parent": "Accueil", "component": null },
      { "name": "cmpA", "control": "CanvasComponent", "parent": "Accueil", "component": "cmpCompteur" } ],
    "components": { "cmpCompteur": [ { "name": "lblValeur", "control": "Label", "parent": "cmpCompteur", "component": null } ] } },
  "props": { "txtNom.Text": "Nouvelle", "txtNom.Width": 560, "txtNom.Height": 70, "txtNom.Fill": "#ffffffff",
    "txtNom.DisplayMode": "Edit", "btnAjouter.Text": "Ajouter", "btnAjouter.Size": 24,
    "lblTitre.Text": "Tâches (2) — Ana — 1", "lblTitre.Fill": "#00000000", "lblTitre.Visible": true,
    "cmpA/lblValeur.Align": …, "Accueil.Fill": null, "App.Width": 640, "Accueil.Width": 640 } }
```

Then, after `{"seq": 2, "select": "btnAjouter"}`:

```json
{ "ack": 2, "busy": false, "props": { "txtNom.Text": "Nouvelle", "lblTitre.Text": "Tâches (3) — Ana — 1" } }
```

### Screen tree

- `elements`: the screen, then its controls in source order. `control`: catalog type ([`reference/controls.json`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/reference.md), without version); `CanvasComponent` for a component instance, whose `component` names the definition; `null`: unknown type. `variant`: the YAML variant when the control has one (gallery: `VariableHeight`, `BrowseLayout_Flexible_*`…), absent otherwise.
- `components`: controls of each definition used on the screen (their `parent` goes up to the definition). An instance's values are prefixed by its name: `cmpA/lblValeur.Text`.
- The children of a gallery (`parent` = the gallery, and their descendants) form its template, repeated for each row. A data table (`DataTable`) and a modern grid (`ModernDataGrid`) follow the same rules: their columns are their template (rows, selection, `viewport`, per-row keys like a gallery).

### Keys

| Key | Form | Examples |
|---|---|---|
| cell (`props`) | `[instance/]element.Property[#row…]` | `lblTitre.Text`, `App.Width`, `Accueil.Fill`, `cmpA/lblValeur.Text`, `lblNom.Text#@3`, `txtSous.Text#@1#@7`, `cmpLigne/lblValeur.Text#@2` |
| gallery (`rows`, `selected`) | `gallery[#row…]`: row identities of the enclosing galleries | `galItems`, `galSous#@1` |
| list (`rows`, `selected`) | `[instance/]list[#row…]` | `ddStatut`, `cmpA/ddChoix#@3` |
| row | record identity: `key=value` (primary key of a table), otherwise `@n` | `@3`, `pptst_ppprojetid=6f1c…` |

- Rows from outer to inner: `txtSous.Text#@1#@7` is in row `@7` of `galSous`, itself in row `@1` of the enclosing gallery. Control of a component: the rows of the galleries enclosing the instance, then those of the component's galleries (`cmpLigne/lblValeur.Text#@2`: instance `cmpLigne` in row `@2`).
- An identity is opaque and follows the record: a sort, an addition or a deletion does not rename the other rows, nor resend their values; only `rows` changes.
- Property of a gallery: outside its rows (`galItems.Height`), or per row when its formula reads `ThisItem` (`galItems.TemplateFill#@3`).
- Control of a gallery template: a property whose value does not depend on the row (constant default, theme, formula without `ThisItem`) has a single key, without row (`lblNom.Color`), valid for all rows; the others have one key per row (`lblNom.Text#@3`). A property is always of one kind or the other.

### Values

| Power Fx | JSON |
|---|---|
| blank | `null` |
| error | `{"error": "message"}` |
| text, number, boolean | as is |
| color | `"#rrggbbaa"` |
| date / date and time / time | `"yyyy-MM-dd"` / ISO 8601 / `"hh:mm:ss"` |
| enum, choice | its value (`"Left"`, `"Edit"`) |
| control, screen | its name |
| image of an app media | the URL the host gives it (`/media/<id>/<name>` in dev), `null` for a media without a file; player sample resource (`SampleImage`, `/ctrllib/…`): the host's replacement image, `null` without one; without a host, its name |
| image of a dropped file | the URL the host gives it (`/blob/<id>/<n>` in dev); the other values keep the `appres://blobmanager/<id>/<n>` URI, which the UI resolves the same way for an `AddMedia` image |
| record / table | object / array (depth 3) |

Published properties: those that render, of the App, of the current screen and of its controls. Not the behaviors (`OnSelect`…), nor the records and tables (`Items`, `Selected`, `AllItems` of a gallery) — the app theme, also a record, has its own `theme` field — except `Items` of a list (`DropDown`, `ComboBox`, `Radio`, `ListBox`…): array of its rows, in `rows` order; its selection arrives in `selected`, and `Item` of a form: record without its navigation columns (lazy tables of a source row), or `null` — the front end then shows the loading state. A property without value arrives as `null`. Tables do not go over the wire, `App.SizeBreakpoints` included ([Current limits](#current-limits)).

The front end uses the published values for focus and accessible names: `TabIndex` (classic controls only — modern ones do not have it), `AccessibleLabel`, `ContentLanguage`, `Live` and `Role` (`Label` only), `FocusedBorderColor` and `FocusedBorderThickness` ([rendering](frontend/rendering.md#focus-and-accessible-names)).

## UI messages

`seq`: increasing number, returned in `ack`.

```json
{ "seq": 42, "input": "txtNom.Text#@3", "value": "Alph" }
{ "seq": 43, "change": "txtNom#@3" }
{ "seq": 44, "select": "btnOk#@3" }
{ "seq": 45, "pick": "cmbTaches", "ids": ["@1", "@2"] }
{ "seq": 46, "viewport": "galItems", "from": 0, "count": 60 }
{ "seq": 47, "resize": { "width": 800, "height": 600 } }
{ "seq": 48, "heights": { "lblTexte": 51.6, "lblNom#@3": 93.2 } }
{ "seq": 49, "playback": "audLecteur", "time": 2.1, "duration": 12.02, "paused": false, "event": "Start" }
```

| Message | Effect | Target |
|---|---|---|
| `input` + `value` | input alone, without `OnChange` | cell key of an input control's output (`Text`, `Value`, `Checked`, `SelectedDate`…), the only property that can be typed into |
| `change` | `OnChange`, then `OnCheck` / `OnUncheck` if the output is boolean | control and rows, without property |
| `select` | click: the control's `OnSelect`, which selects its row; gallery (`galItems#@3`): selects the row, then its `OnSelect` | control and rows |
| `pick` + `ids` | choice in a list: `Selected` (the first), `SelectedItems` for a multiple choice; then `OnChange` if the selection changed. Modern grid and card gallery: checked rows (the last one added is `Selected`) | list or grid key; `ids`: identities of its `rows` |
| `navigate` | screen picked in the host's screens panel: `Navigate`, no transition | screen name |
| `record` [+ `audio`] | recording of a `Microphone`: without `audio`, it starts (`OnStart`); with it, it stops (`Audio`, then `OnStop`) | mic key; `audio`: the recording as a data URI |
| `locate` + `values` | position and tracking state of a `Geolocation` control: its outputs (`latitude`, `isTracking`, `trackingStatus`…), converted to their type; an unknown key is ignored | control key; `values`: `{ output: value }` |
| `scan` + `codes` | codes read by a barcode reader: `BarcodeReader`, `Barcodes` then `OnScan` and `OnChange`, empty `codes`: scan cancelled, `OnCancel`; `Barcode` (legacy), `Text`: the last code | reader key; `codes`: `[{value, type}]` |
| `sort` + `column` + `descending` | sort of a modern grid on a column; `column` `null`: `Items` order; `rows` arrives reordered | grid key; `column`: name of the column control |
| `search` + `text` | search of a `Searchable` modern grid: `rows` only arrives with the rows containing the text (substring, case ignored, all columns); empty `text`: all | grid key |
| `files` + `items` | files of a drop, each `{ name, value }` (`value`: the `appres://blobmanager/…` URI returned by `POST /blob`): `AddMedia` takes the last one (`Media`, `FileName`, then `OnChange`); so does `Camera`, its photo as a PNG data URI (`Photo`, then `OnSelect`; no file: empty photo); `PenInput`, its drawing as a PNG data URI after each stroke (`Image`, no event); `NativePenInput`, its confirmed capture (`Result`, `Status` "ok"; no file: capture cancelled, empty `Result`, `Status` "cancelled"; no event); `Attachments` takes the whole list (`Attachments`, then `OnAddFile` if a file appeared, `OnUndoRemoveFile` if a saved attachment came back, `OnRemoveFile` if one disappeared); `ModernAttachments` likewise, the whole list too, and beyond `MaxAttachments` the extra files are refused (`LastError`, then `OnError`) | control and rows |
| `stream` + `value` (+ `devices`) | a `Camera`'s stream image as a PNG data URI (`Stream`), `devices` (`{ name, id }`) for `AvailableDevices` with the first image; then `OnStream` on each image | control |
| `playback` + `time` + `duration` + `paused` (+ `event`) | state of an `Audio`/`Video` player reported by the browser: `Time`, `Duration`, `Paused`; `event` (`Start`, `Pause`, `End`) runs `OnStart`, `OnPause`, `OnEnd`. On each playback advance (`timeupdate`), on metadata and on each event | control |
| `pdf` + `pages` (+ `error`, `page`, `zoom`, `state`) | what a viewer read. `PDFViewer`: `PageCount` on each opened document, then `page` and `zoom` (`CurrentPage`, `ActualZoom`) when the UI reports them; `state`: `OnStateChange` (twice at loading); a failure sends nothing. `NativePdfViewer`, when its layer closes: `PageCount`, `Status` « ok », `LastAction` « dismissed »; with `error` (« LoadFailed », « NoUrl »): `Status` « error », `ErrorCode` | control |
| `chart` + `item` + `series` | a chart click: item (`Items` row) and series; `item` -1, click outside the data. Sets `Selected` and `SelectedItems`, then `OnSelect` if the selection changes ([support](support.md#rendered-controls)) | control |
| `model` | a `ViewIn3D` model has loaded: plays `OnModelLoad` (once per load, nothing if `Source` fails) ([support](support.md#rendered-controls)) | control |
| `pin` + `item` | a `ViewIn3D` pin click: `item` is its `Items` row. Sets `Selected`, then plays `OnSelect` ([support](support.md#rendered-controls)) | control |
| `viewport` | visible rows of a gallery: `from` (0 = the first), `count` | gallery key |
| `resize` | size of the app's viewport: feeds `App.Width/Height`, from which `Screen.Width/Height` derive; no effect in `Fixed` | — |
| `heights` | rendered heights of the controls with `AutoHeight` true, in app px: `Height` is set to them, rounded to the integer | control targets (`AutoHeight` set by the app) |

`value`: text, number, boolean or `null`; a date as ISO text, converted to the property's type.

First message of the connection, without `seq`: `{"storage": {"cache": [{"Nom": "a"}]}}`, the `SaveData` data that the browser keeps for the app (name → rows, in the form of the protocol's values; `{}` without data). The session waits for this message to start, so that `LoadData` in `App.OnStart` reads them; `LoadData` rereads them at the collection's type.

Answer to `Confirm`, without `seq` (it is not an event, the action awaiting it is in progress): `{"confirmed": 1, "value": true}` — `true`: Confirm; `false`: Cancel, Escape or a click outside the box. A session closed during the question answers it `false`.

## What the UI must do

- **Apply a message at once** (one frame): tree, rows, then values.
- **Rows**: `rows` is authoritative. A row absent from the list disappears, with its values; a moved row keeps its own (same keys).
- **Window**: only the rows of the window and 10 on each side have values (50 at first: 40 and the margin, or around the `Default` row). When scrolling, send `viewport` with the rows at least partly visible (`from`: the first, which makes `VisibleIndex`): the values of the rows entering arrive in the response, and the `rows` list grows if the gallery loads one more batch.
- **Position**: published `VisibleIndex`, once the last `viewport` sent has been processed (`ack` at least equal to its `seq`), positions the gallery: its row at the top. It comes from the engine at loading (`Default` row) and at reloading (back to 1).
- **Flexible height** (`VariableHeight` or `BrowseLayout_Flexible_*` variant, vertical): each row at the height of its content — the bottom of the content (max `Y + Height` of its controls) measured on the DOM, `TemplatePadding` as step; cumulative offsets, total = sum of the steps (observation galF: 81 + 122 + 164 + 185 = 552). A label's `AutoHeight` height is already in it (reported by `heights`, republished per row). A row not measured is `TemplateHeight`, which stays nominal in formulas. `VisibleIndex` positions at the cumulative offset of its row.
- **Batches of 100**: a gallery on an app table (Dataverse, SharePoint list, SQL table, Excel table) first loads only 100 rows, then 100 more when the window nears the end of the last batch — hence sending `viewport` while scrolling, without waiting for the end. `rows` then grows, and `AllItemsCount` changes (100, then the rest). No loading indicator in Studio: scrolling must stay smooth. A gallery on a local collection has all its rows at once (`AllItemsCount`: 500 for 500 rows, observed in Studio).
- **Reloading**: a write in the table, a `Refresh` or a changed query bring the loading back to 100 and the scroll to the top — `rows` shrinks and the values of the rows beyond disappear — for an **unsorted** gallery. A **sorted** gallery (`Sort`) does not reload: `rows` keeps its length and the UI its scroll (the selection is lost on the engine side). Going back to the top arrives through `VisibleIndex`, back to 1; an `Items` changed without reloading (collection, formula) keeps the scroll (observed). Observed behavior, Studio / player differences: [support](support.md#galleries).
- **Input** (observed in Studio): `TriggerOutput` (modern) and `DelayOutput` (classic) arrive like the other properties.

  | Control | `input` | `change` |
  |---|---|---|
  | classic, `DelayOutput` false | at each keystroke | on Enter and when leaving the field |
  | classic, `DelayOutput` true | after a 0.5 s typing pause (observed; the delay restarts at each keystroke) | on Enter and when leaving the field |
  | modern, `TriggerOutput.Keypress` | at each keystroke | when leaving the field (Enter does not count) |
  | modern, `TriggerOutput.Delayed` | after a typing pause (~1 s) | when leaving the field (Enter does not count) |
  | modern, `TriggerOutput.FocusOut` | when leaving the field (Enter does not count) | when leaving the field (Enter does not count) |

  The runtime only runs `OnChange` if the output changed since the last `OnChange` (or since the input): `change` can be sent on each Enter and each exit. An input (`Default`) changed by the app replaces the typed value, without `OnChange`; the new value arrives in `props`.
- **App viewport**: the app's viewport is a sub-window of the page, not the browser window. In `Fixed`, the canvas of the design dimensions is scaled inside it. In `Responsive`, no scale: the canvas takes the viewport's size and sends it as `resize` at each change, at most one send per frame. Player behavior (letterbox and bands, scale not recomputed on resize, physical pixels): [support](support.md#screen-and-viewport).
- **Auto height**: a control with `AutoHeight` true renders at the height of its content, which the engine cannot measure (text, font, line breaks). The UI sends it its rendered height (layout size, without scaling) when it differs, rounded, from the published `Height`; the heights of one frame go in one message. A gallery row not rendered has no reported height: `Height` there is the declared one.
- **Focused field**: it keeps its local value while its events are in flight, and ignores the values of a message whose `ack` is older than its last `seq` (otherwise the text jumps while typing).
- **Requested focus**: a batch carrying `focus` puts the focus on the named target (both identifiers are the same: `[instance/]name[#row…]`). The engine only designates what can receive it — the player puts no focus on a gallery, a control out of the tab order (negative `TabIndex`), an invisible control or one of another screen, nor on any modern control ([support](support.md#interaction)). `Navigate` does not move it; at app startup, no control has it unless there is a `SetFocus`.
- **Effects**: a batch's `effects` are played in order, after it is applied: `launch` opens a new tab (or replaces the page), `copy` writes the clipboard, `download` goes through a `download` link, `print` opens printing, `notify` adds a banner below the others, removed after `timeout` or when closed (`once`: once per session, the closed banner does not come back); `save` and `clear` keep the app's `SaveData` data up to date, kept by the browser and sent back as `storage` at the next connection.
- **No anticipated display**: a click only has an effect at the response; the engine is the only source of the state.
- `busy`: loading indicator; `error`: to log (console).

## Runtime side

- One action at a time (the engine is not thread-safe); an input following a pending input on the same target replaces it, a resize following a pending resize replaces it (only the last size counts), heights following pending heights are added to them (the last per target).
- A value is only resent if it changes; only the values with a changed dependency are reread ([reactivity](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/runtime.md)).
- The tests' `Select` and `SetProperty` take the same path in the engine as `select`, `input` + `change`: the protocol asks for nothing more than the tests.
- Engine messages (`error`) are in the browser language (`Accept-Language` of the WebSocket opening, [hosting](hosting.md#session)).

## Current limits

- Images: the app's media are served by the dev host (`GET /media/<id>/<name>`); an `Image` value naming a media arrives as its URL, a URL or a data URI as is. Image of a Dataverse column: its URL on the host (`/image/<id>/…`), thumbnail (`Value`) or full size (`Full`) ([support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md)).
- Theme: the `theme` field carries the full `App.Theme` record (ramp computed by the engine), which the UI mounts as a Fluent theme for the app ([frontend/layout](frontend/layout.md)). Theme parity limits: [support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md).
- Screen sizes: `Screen.Size`, `Screen.Orientation`, `Screen.Width/Height` and `App.MinScreenWidth/Height` arrive computed. `App.Size` does not exist in Power Apps, the protocol does not carry it; the `App.SizeBreakpoints` table does not arrive over the wire, the protocol sends no table. Default formulas and observations: [support](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md).
- Sources read when the app is opened: the page's "Reload" button rereads them (`POST /app/<id>/reload`), without restarting the runtime ([hosting](hosting.md#host-http)).
