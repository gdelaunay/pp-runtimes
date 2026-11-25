# State and transport

Holds the mirror of the state published by the runtime, and sends the UI's events. Message format: [protocol](../protocol.md). [Back](../frontend.md)

## Files

| File | Role |
|---|---|
| `src/api.ts` | host HTTP (open an app, list the open ones, browse folders) and its error types |
| `src/host.tsx` | `Host`: choose and plug in the app, reload, drop an archive — details in [Host](#host-choosing-an-app) |
| `src/explorer.tsx` | panel browsing the engine's folders — details in [Host](#host-choosing-an-app) |
| `src/protocol.ts` | message types: `Batch` (incoming), `EventFields` / `Event` (outgoing), `Layout`, `ScreenTree`, `Value` |
| `src/keys.ts` | cell keys and event targets: formatting, parsing, and building a key from its target (`cellOfTarget`) |
| `src/store.ts` | `Store`: mirror of the state, `Status` |
| `src/runtime.tsx` | `RuntimeProvider`, `useRuntime`, `useStatus`, `useTarget`, `useRowTexts` |
| `src/client.ts` | `Client`: WebSocket, `seq`, reconnection; sends the kept `SaveData` data on connection, plays a batch's `effects` after applying it; options (`ClientOptions`): reconnection delay, socket factory, effect player, kept data |
| `src/savedata.ts` | `SavedData`: an app's `SaveData` data, in `localStorage` (`browserSavedData`, one entry per app path) or in memory |
| `src/effects.ts` | `playEffect`: `Launch`, `Copy`, `Download`, `Print` on the browser ([protocol](../protocol.md#what-the-ui-must-do)) |

## Host, choosing an app

What the page does before and around the protocol ([hosting](../engine/hosting.md#host-http) for the routes):

- `api.ts`: `apps()`, `open(path)`, `upload(file)` (drop of a `.msapp`/`.zip`, raw bytes with the name in `X-File-Name`), `reload(id)`, `close(id)` (route exposed by the host, without caller in the page), `browse(path)`. A refusal arrives as `HostError` with the engine's message, displayed as is; `HostUnreachable` says it is the engine that did not answer at all (the browser then goes back up to the roots). `fetch` is injectable (tests).
- `host.tsx`: at startup, the app of `?app=<id>`, otherwise the only open one (`dev <app>`), otherwise the empty app view — "Change app" puts and closes the browsing panel on the stage, the frame staying visible and alive below. Plugging in an app makes a new `Store`/`Client` pair on `/ws/<id>` and writes the id in the URL; the socket lives for the session. Reloading rereads the sources under the same id, so it makes a new pair; a failure unplugs and shows the message. Dragging a `.msapp` or a `.zip` onto the page veils the stage and puts a centered card, in the panels' style ([host](../engine/hosting.md#host-http)).
- `explorer.tsx`: floating panel on the left, in the same style as the settings on the right; the levels arrive on demand (`GET /fs`, `openItems` + `onOpenChange`), one list per level, the breadcrumbs go back, the browser keeps the last folder visited (`localStorage`) and the panel reopens there — a vanished folder says so, with restart from the roots. Unpacked folders (spotted by `Src/*.pa.yaml`), export folders, `.msapp` and export `.zip` are openable: "Open" button on an app folder, a click on a file opens directly (one does not go down into a file), the `.zip` carrying an archive icon. The browser giving no file system path, it is the engine that lists its own — names only. A path refused on opening shows as a `MessageBar` below the bar.

## Keys

- Cell: `[instance/]control.Property[#row…]` (`cellKey`, `parseCellKey`).
- Target (control, gallery): the same without property (`targetKey`, `targetOfCellKey`); it is also the control's DOM `id`.
- Opaque row identity (`@n`, `key=value`), never `#`.

## Store

| Member | Role |
|---|---|
| `apply(batch)` | applies a runtime message at once, then notifies |
| `getStatus()` | `Status`: `connected`, `busy`, `ack`, `error`, `screen`, `layout`, `theme`, `focus`; new object at each batch |
| `get(key)` | value of a cell |
| `rowsOf(key)`, `selectedOf(key)` | rows and selection of a gallery or a list |
| `version(target)` | number of the last batch that touched the target (0: never) |
| `subscribe(f)` | subscription to each batch (`useSyncExternalStore`) |

`apply`:

- `screen` present: values, rows, selections and numbers cleared (the previous screen's values no longer count).
- Each value, list of rows or selection received is stored, and its target takes the batch number.
- Numeric `ack`: kept; `null` (timer): the previous one stays. `error`: the batch's, otherwise `null`. `screen` and `app`: kept until the next one.
- `focus`: `{ batch, target }` when the batch carries `focus`, `null` otherwise — a following batch that does not carry one sets none, and the same target in two batches gives two objects (two focus set). The front end reads it through `useStatus` and puts the focus on the control's `id` ([App.tsx](../../../frontend/react/src/App.tsx)).

## Hooks and reading rules

- `useStatus(selector)`: re-renders when the selected value changes (comparison by reference: select a field, do not build an object).
- `useTarget(target)`: re-renders when a batch touches the target, and returns the values **bounded to this target** — `read(property)`, `cell(property)` for the cell key (target of an `input`), `rowsOf()`, `selectedOf()`. These four accessors are all a view can reach of the store: no key built by hand, so no way to read another target by accident (`keys.cellOfTarget` does the reverse of `targetOfCellKey`: the property slips into the target, before its rows).
- **Why this bound**: the values are read during rendering, outside the `useSyncExternalStore` snapshot; freshness only comes from the subscription. Reading the neighbouring target would display a stale state, without error or visible sign — typing and structure forbid it rather than a rule to reread.
- **Need for another target** (a `Form` watching its gallery's `Item`, a card reading a parent's `Selected`): subscribe to it too, with a second `useTarget` at the top of the component. A variable number of targets — one per gallery row — cannot be looped (rules of hooks): it is then one child component per target, like `ControlNode`. Exception: a property the control needs on all its rows to lay them out (`GroupBy` of `ModernCardGallery`) is read with `useRowTexts(target, rows, property)`, as text, in a single subscription.
- Store and client come from the `RuntimeProvider`: a test mounts a fresh pair, nothing is global.

## Client

- `start()`: opens the socket; `onopen` / `onclose`: `connected`. After a disconnection: new attempt after `retryMs` (1 s), except after `close()`.
- `height(target, px)`: rendered height of a control with `AutoHeight` true (`useAutoHeight`, `measure.ts`); those of one task go in one `heights` message.
- `select`, `input`, `change`, `pick`, `playback`, `viewport`, `resize`: a numbered message (increasing `seq`, never reset), returns its `seq`. Socket closed: event lost, warning in the console.
- Unreadable runtime message: error in the console, ignored.
- Injectable socket factory (4th parameter) for the tests.

## Extending

- **Incoming message**: field in `Batch`, handled by `apply`; global status → `Status`.
- **Outgoing message**: variant of `EventFields`, `Client` method.
- In both cases: [protocol.md](../protocol.md) and `DevSession` on the runtime side ([hosting](../engine/hosting.md)).
