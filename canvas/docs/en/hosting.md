# Dev runtime

Local server that serves apps to a UI: it renders the built front end (page and resources, on the same origin), opens the apps it is given — on the command line or from the page — and pushes the state of each over WebSocket. `pp-canvas-runtime dev [<app>] [--port 5180] [--env <url> | --dataverse <url>] [--libraries <folder>]`. Without `<app>`, the page opens on the empty app view; "Change app" puts the folder browsing panel (`GET /fs`) on the stage, without leaving the frame. With no argument at all (double-click on the executable), the command is `dev`: the browser opens on the page as soon as the server listens, except in front end development (`--front-port`, where Vite holds the page). Port already taken: the next free one is used (`port 5180 taken, switching to 5181` in the log). Protocol: [protocol](protocol.md). [Back](README.md)

The engine comes from the [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/): what follows describes the entry point (`Apps.LoadAsync`) and what the host plugs into the ports (`RunContext`, `ITableStore`, `IConnectorService` — [data](data.md)).

## Files

| File | Role |
|---|---|
| `Apps.cs` | a path → the app and its execution context: the same loading for `test`, for `dev <app>` and for an app opened from the page |
| `Hosting/DevServer.cs` | Kestrel; serves the front end (`GET /` and its resources, via `WebAssets`), the host HTTP (`/app`, `/fs`), one session per WebSocket on `/ws/<id>` (`DevSession`), an app's media on `GET /media/<id>/<name>`, the images of its tables on `GET /image/<id>/…` and its dropped files on `/blob/<id>`; origin guard; language of each request |
| `Hosting/Blobs.cs` | an app's dropped files (`AddMedia`, `Attachments`): `appres://blobmanager/…` URI, bytes in memory |
| `Hosting/ImageDownload.cs` | download of an external image for the engine's measurements (`RunContext.Download`) |
| `Hosting/AppRegistry.cs` | the open apps: one opaque id per path, an app loaded once, reloaded under the same id, closed on request |
| `Hosting/Upload.cs` | the drop from the page: HTTP path to the loader's hash cache; the export `.zip` opens the single `.msapp` it contains |
| `Hosting/Folders.cs` | the page's browser (`GET /fs`): the folders of a path, marked "app" when `Src/*.pa.yaml` is there, and the `.msapp` files (`package`, openable as is) |
| `Hosting/WebAssets.cs` | built front end (`dist`), embedded in the assembly under `web/…`: closed table path → bytes, content type by extension; nothing is read from disk or from the URL as is (no path traversal possible) |
| `Hosting/DevSession.cs` | one `Runtime` per UI, event queue, outgoing messages |
| `Hosting/JsonValues.cs` | Power Fx values ↔ JSON |
| `Hosting/Log.cs` | dev runtime log, synchronous, in the terminal language |

## Host HTTP

Choosing an app is a host concern, not the app's: it goes through HTTP, and the WebSocket protocol ([protocol](protocol.md)) remains that of an app's state.

| Route | Effect |
|---|---|
| `GET /app` | the open apps: `id`, `name`, `path`, `loaded` |
| `POST /app` `{"path": …}` | loads this path (or finds the app already open for this path) → its `id`: unpacked folder, `.msapp`, export folder (manifest.json + single `.msapp`), or `.zip` of that folder. Refused → 400 and the engine's message (`no Src folder`, invalid YAML with file and line, archive without `Src` or `.msapp`, several `.msapp`, unreadable folder) |
| `POST /app/upload` | `.msapp` or export `.zip` as raw bytes, name in `X-File-Name`: the archive is cached by hash (`<temp>/pp-canvas-msapp/<sha>/<name>`) then opened like a path — dropping the same file again finds the same app; this cache is emptied when `dev` starts. Guards: 64 MB otherwise 413, name without `.msapp` or `.zip` → 400 |
| `POST /app/<id>/reload` | rereads the disk under the same id; the open sessions keep their state until they reconnect |
| `DELETE /app/<id>` | unloads the app |
| `GET /fs?path=…` | the folders of this path (the roots without `path`), marked `app` if they are openable — `package` for a file (`.msapp`, or `.zip` **containing** a single `.msapp`: the other zips are not listed); names and paths only, never the content |
| `GET /media/<id>/<name>` | the bytes of a media of this app |
| `GET /image/<id>/<table>/<key>/<column>?size=thumbnail\|full&v=<version>` | the image of a row (Dataverse image column), downloaded on demand by the table's store; 404 without image |
| `POST /blob/<id>` | a file dropped in the app (`AddMedia`, `Attachments`), raw bytes, name in `X-File-Name`, type in `Content-Type` → `{"uri": "appres://blobmanager/<32 hex>/<n>"}`; 64 MB at most per file and 256 MB for all the app's files, otherwise 413 |
| `GET /blob/<id>/<n>` | the bytes of a dropped file; `/blob` and `/blob/<n>` without id: the only open app, like `/ws` |
| `/ws/<id>` | a UI's session on this app; `/ws` without id only answers if there is a single open app |

**Identifiers.** An id is random (8 bytes in hexadecimal) and acts as a capability: without it, neither session nor media. Two open apps therefore share nothing, and an app's path does not travel in the URLs.

**Loading.** `AppRegistry` goes through `Apps.LoadAsync`, that is exactly what the CLI does ([data](data.md#plugging-the-ports)): loading by the library, test data and mocked responses, then the live sources if `--env` / `--dataverse` are given — these options apply to any app opened by the process. One load at a time (semaphore): two openings of the same path do not read the disk twice. The path is resolved once and for all; an app already open for this path is returned as is.

**Guard.** The server only listens on the loopback, but a WebSocket is not subject to the same-origin policy: any page in the browser could connect to it and, through the browsing panel, make the process read the path of its choice. Any request whose `Host` is not the loopback (DNS rebinding), or whose `Origin` is neither this page nor the development front end declared by `--front-port` (Vite, 5173: passed by `dev.mjs`), is refused (403). A request without `Origin` is not a browser (curl, test script): it passes. An admitted origin is echoed in `Access-Control-Allow-Origin`: the Vite front end reads with `fetch` the files served on the engine port (PDF.js: `SamplePdf`, media, dropped files).

## Served front end

`frontend/react`'s `dist` is embedded in the assembly under `web/…` **if it exists at build time**: the host never builds the front end (no npm in its build, Node.js not required). `node publish.mjs` builds the front end then publishes the binary that embeds it, always up to date; `-p:IncludeFrontend=false` excludes the front end (release without UI). Without `dist`, `dev` still starts and `GET /` says how to build it; the startup message recalls it.

- `GET /` → `web/index.html` (`text/html; charset=utf-8`, `Cache-Control: no-store`: the page follows the binary).
- `GET <resource>` (e.g. `/assets/app.js`) → the bytes, type computed by extension, `Cache-Control: no-cache` (stable names — `build.rollupOptions.output` of `vite.config.ts` — the browser revalidates at each page). `/licenses.md`: licenses of the bundle's dependencies, generated by Vite (`build.license`).
- The table is closed: an unknown path, or a traversal (`/assets/../…`), answers 404 — the request is never read as a path. The host's literal routes keep control of their paths. No SPA fallback: the front end has no client routing, `/` is enough (the open app is in `?app=<id>`, which the page reads at startup).
- The front end plugs into its own origin: served by `dev`, the page, the host HTTP and the WebSocket are on its port; in front end development, Vite (`npm run dev`, 5173) holds the page and proxies `/app`, `/fs`, `/media`, `/blob` and `/ws` to the engine — two equal ways, one origin. `node dev.mjs` (root of `canvas/`) launches both, stopped together.

## Session

- Locale: each request, and the session opened by `/ws`, takes the first language of its `Accept-Language`, failing that the terminal's: fr-FR if it is French, en-US otherwise (`DevServer.Language`). It applies to the HTTP refusals, the engine's messages and the app locale. The front applies the same rule to `navigator.language`. The log stays in the terminal's language (`Log`).
- One `Runtime` per UI (each tab has its app's state); the app is typed once when opened (types kept by `AppRegistry`) and its sessions share these types, context data as for `test`: test data and mocked responses, or live. Two tabs can carry two different apps.
- Startup: the screen opens, then a message with the app's layout (`app`), its modern theme (`theme`) and the whole screen (`ack` 0).
- Queue: events processed one by one (the engine is not thread-safe). An input following a pending input on the same target replaces it; a resize following a pending resize replaces it — a size is a state, only the last counts; heights following pending heights are added to them, the last per target.
- One message per processed event: batches published during the action (`OnUpdate`) merged; new screen: only what follows. `error`: error returned by the event.
- App media: served on `GET /media/<id>/<name>` (bytes and content type from the `.msapr`, exact name; 404 for a media without a file, like `SampleImage`). The host gives the engine a URL function (`RunContext.MediaUrl`), set when the app is opened with its id: an `Image` value naming a media arrives over the wire as this URL (blank for a media without a file), a URL or a data URI as is. Player sample resources (`/ctrllib/…`, `RunContext.SampleUrl`): the front's file at the same path (`frontend/react/public/ctrllib/`), served at the root like the rest of the front; without a file, blank. The engine builds no URL and reads no file: another host (WebAssembly in production) serves the media as it wishes, or does without and publishes the names.
- Table images: a Dataverse image column arrives as `SourceImage` (its version); the engine makes two image links of it (thumbnail, full size) which the host turns into URLs (`RunContext.ImageUrl`) and serves on `GET /image/<id>/…` by asking the store for the bytes. The version is in the URL: a changed image changes URL. Without a host, the engine names the link itself (`image:<table>/<key>/<column>?size=…`).
- Dropped files: kept in memory with the app (`Hosting/Blobs.cs`, kept on reload), each under the player URI `appres://blobmanager/<id>/<n>` (fixed identifier for the app, increasing `n`). The host gives the engine the URL, name, type and bytes of a URI (`RunContext.Blob`): an `Image` value that is one arrives over the wire as its URL `/blob/<id>/<n>`, and its measurements are read from its bytes; attached to a row (`{Attachments}` column), it is written to the source under its name and type; elsewhere (`AddMedia.Media`, `Attachments`), the value stays the URI.
- External images: the host downloads for the engine the image of an http(s) URL whose dimensions it measures (`RunContext.Download`, `Hosting/ImageDownload.cs`: anonymous GET, 15 s, 30 MB at most; failure: `null`, measurements at 0). The engine keeps each image of a session.
- `resize`: the viewport size reported by the host feeds `App.Width/Height`, from which `Screen.Width/Height` derive by the screen's default formula. In Fixed layout, the design dimensions are received and the message has no effect.
- `heights`: rendered heights of the controls with `AutoHeight` true, reported by the host; `Height` is set to them, rounded.
- Theme: `App.Theme` is a record, so it does not go into `props`; its full value goes in `theme` in the first batch that publishes it, then only when it changes (an `App.Theme` rule of the app, for example).
- `{"busy": true}` when an action lasts more than 150 ms.
- Timers: session clock (time elapsed since it started), advanced after each event (starts, stops, past due times); wake-up at the next due time, message with `ack` `null` if something changed.

## JSON

`Hosting/JsonValues.cs` translates the Power Fx values both ways; the wire format (values, keys, fields, events) is the [protocol](protocol.md), common to any UI. It is the only translation between the engine and a UI: another host or another front end reuses the same contract.

## Limits

- Rendering stays outside the engine: the front end (served by the dev runtime, or Vite in development) plugs into `/ws/<id>` and projects the state ([frontend](frontend.md)).
- Front end served from the assembly: after a front end change, rebuild `dist` (`npm run build`) and recompile to embed it.
- An app opens in the loader's four shapes ([README](../../README.en.md#the-app)); as an archive, it carries **neither `tests/` nor `libraries/`**: the test data comes alongside and the libraries through `--libraries`, otherwise their instances stay opaque.
- A session keeps the app as it was when it connected: after `reload`, the open tabs must reconnect (the page's "Reload" button does it).
- The open apps stay loaded until `DELETE /app/<id>` or the process stops: their media weigh in memory.

## Extending

- Host route: a literal route in `DevServer` (it keeps control over the `/{**path}` catch-all), plus its call on the front end side in `api.ts` ([state](frontend/state.md#host-choosing-an-app)). The origin guard applies to all.
- Message to the UI: `DevSession` and `JsonValues`, then the [protocol](protocol.md).
- Event coming from the UI: `DevSession`'s queue, then the engine's events, and the protocol.
- App shape to open: `Apps.LoadAsync` — the CLI, `dev <app>`, the browsing panel and the drop share this path; a new shape is declared in the library.
- Media served otherwise: `RunContext.MediaUrl`, set when the app is opened; the engine builds no URL.
