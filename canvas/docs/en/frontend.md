# Frontend

Projects the state of an app served by the dev runtime, and sends back the user's events. Vite + React 19 + TypeScript, `frontend/react/`; the paths below start from there. What is rendered: [support](support.md#rendered-controls). [Back](README.md)

Two ways, one origin for the front end: `dist/` is produced by `npm run build`, then embedded in the engine if it exists at build time ([hosting](hosting.md#served-front-end)) and served by `pp-canvas-runtime dev`; in development, `npm run dev` (Vite) keeps the page hot-reloaded — `node dev.mjs` (root of `canvas/`) launches engine and Vite together. Single origin and routes proxied to the engine: [protocol](protocol.md#one-origin).

Dependencies: `react`, `react-dom`, `@fluentui/react-components` v9 (`FluentProvider`), `@fluentui/react-datepicker-compat` (date field), `@fluentui/react-icons` (imported per family, `@fluentui/react-icons/svg/mic`: the main entry pulls every icon, 18 MB that Vite loads whole in dev; the lint forbids it), `dompurify` (sanitizing `HtmlViewer`'s `HtmlText`); tests: `vitest`, `jsdom`.

## Flow

```
WebSocket /ws/<id> ─▶ Client.onmessage ─▶ Store.apply(batch)
                                     │ status (screen, layout, ack…); values; batch number per target
                                     ▼
              useStatus / useTarget ──▶ App ─ AppFrame ─ CurrentScreen ─ ControlNode ─▶ REGISTRY[type] ─▶ view
view (click, typing), AppFrame (size) ──▶ Client.select / input / change / resize ──▶ WebSocket
```

The app to plug in is chosen beforehand, over HTTP ([host](frontend/state.md#host-choosing-an-app)): without an app, the app view shows empty; "Change app" puts the folder browsing panel on the stage, without leaving it. Once an app is open, its panel floats at the top left: collapsed, an icon button; expanded (the button stays in place), the tree of its screens, one per root — a click opens the screen (`navigate`), the current one is in bold.

## Modules

| Module | Files | Doc |
|---|---|---|
| Host (choosing an app, its screens) | `api.ts`, `host.tsx`, `explorer.tsx`, `screens.tsx` | [state](frontend/state.md#host-choosing-an-app) |
| State and transport | `protocol.ts`, `keys.ts`, `store.ts`, `runtime.tsx`, `client.ts` | [state](frontend/state.md) |
| Control rendering | `render.tsx`, `views/view.ts`, `views/classic/`, `views/modern.tsx`, `views/fluent-v9.tsx`, `style.ts`, `a11y.ts`, `icons.ts`, `classic-icons.ts`, `input.ts`, `field.ts` | [rendering](frontend/rendering.md) |
| App viewport | `frame.tsx`, `scale.ts`, `App.tsx`, `confirm.tsx`, `errorbar.tsx`, `theme.ts`, `index.css` | [layout](frontend/layout.md) |
| Chrome language | `i18n.ts`, `en.json` | [conventions](#conventions) |
| Tests | `*.test.ts(x)`, `testdata.ts`, `test-setup.ts` | [testing](frontend/testing.md) |

Entry: `main.tsx` mounts `Host`, which chooses the app (the one in `?app=<id>`, the only open one, otherwise empty app view), then creates a `Store` and a `Client` plugged into `/ws/<id>` and mounts `App` under `RuntimeProvider`; `App` carries the `FluentProvider` (chrome theme). `VITE_WS_URL` explicitly overrides the WebSocket base.

## Dependencies between modules

- `protocol.ts`, `keys.ts`, `scale.ts`, `style.ts`, `api.ts`: no dependency (except types from `protocol.ts`).
- `store.ts`: `protocol`, `keys`. `client.ts`: `protocol`, `store`.
- `explorer.tsx`: `api`. `host.tsx`: `api`, `store`, `client`, `explorer`, `App`.
- `screens.tsx`: `runtime`.
- `runtime.tsx`: `store`, `client`; the components' only access to the store and the client.
- `render.tsx`, `frame.tsx`: `runtime`, `keys`, `style` or `scale`. The views (`views/*`): `views/view.ts` for their contract, `runtime`, `style`, `a11y`, `icons`, `input`, `field`. `field.ts`: `runtime`, `input`. A view never imports another view: `render.tsx` is the only place that knows the three families.

## Conventions

- The front end re-evaluates nothing and anticipates nothing: the state comes from the engine alone (contract: [protocol](protocol.md#what-the-ui-must-do)). The only exception: a field's local value while typing ([field](frontend/rendering.md#views)). Choosing the app is outside this: the host handles it (`api.ts`), not the protocol.
- Nothing is a singleton: store and client come from the `RuntimeProvider`.
- A component reads the state through `useStatus(selector)` (global status) or `useTarget(target)` (a control's values), never by subscribing to everything; `useTarget` only gives access to its target ([state](frontend/state.md#hooks-and-reading-rules)).
- Properties read by a `Read` and converted by `num`, `bool`, `word`, `cssColor`: a value of another type is `undefined`.
- Power Apps names kept as is (types, properties, enums); comments in French.
- Chrome texts in French or English depending on the browser language (`i18n.ts`): ``tr`…` ``, whose key is the French text, the English coming from `en.json`; the engine follows the same language, its messages arrive translated. The texts the controls show ("Aucun élément à afficher", accessible names…) also go through ``tr`…` `` ([support](support.md)). Tests: French enforced (`test-setup.ts`).
- The chrome (bar, viewport) is made of Fluent v9 components with the theme tokens, without its own style apart from layout (`index.css`); the rendered app keeps the styles computed by the engine, in its own `FluentProvider` mounted from the `theme` field.
- Heavy library of a single control (PDF.js, Babylon.js, barcode reader): imported through `import()` in its view, on first use, never at the top of the file; the build moves it out of the main bundle, into a file named after it (`vite.config.ts`: `LAZY`, Babylon in `assets/babylon/`). Loading the page pays nothing for it.

## Where to change…

| Need | Place |
|---|---|
| New control | a view in its family's file (`views/classic/`, `views/modern.tsx`, `views/fluent-v9.tsx`), entry in `REGISTRY` (`render.tsx`) |
| Style shared by controls | `style.ts` |
| New input (field) | `field.ts` (`useField`), pace in `input.ts` |
| Focus, accessible name, language, ring | `a11y.ts` (published values → attributes) and `index.css` (`classicFocus`) |
| `DisplayMode` of a modern control (`disabled`, `aria-disabled`, `readOnly`, refused gestures) | `interaction` (`a11y.ts`) |
| Classic icon | `classic-icons.json` (`classic-icons.ts`); `ModernIcon`: `CLASSIC_ICONS` (`icons.ts`) |
| New protocol message | `protocol.ts` (types), `client.ts` (sending) or `store.ts` (receiving), [protocol](protocol.md) |
| New call to the host (open, browse) | `api.ts` (route and types), `explorer.tsx` (the UI using it), [hosting](hosting.md#host-http) |
| Global status field | `Status` (`store.ts`), read by `useStatus` |
| Viewport, zoom, presets, scale | `frame.tsx`, `scale.ts` |
| Chrome theme (light/dark/auto) | `useTheme` (`theme.ts`) |
| App theme (ramp published by the engine) | `appTheme`, `useAppTheme` (`theme.ts`), `theme` in `App.tsx` |
| Chrome text | ``tr`…` `` (`i18n.ts`), then `node scripts/i18n-test.mjs --write` and the English in `en.json` |

## Keeping the docs up to date

Common rules — page format, home of a fact, content: [docs](README.md#rules).

- One file per module in `docs/fr/frontend/`, and its translation in `docs/en/frontend/`.
- Control or property rendered: [support](support.md#rendered-controls). Entry point that changes: "Where to change…".
