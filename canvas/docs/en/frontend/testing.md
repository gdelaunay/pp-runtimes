# Front end tests

Vitest, `node` environment by default, `jsdom` for DOM mounting. `npm test` in `frontend/react/`. [Back](../frontend.md)

## Files

| File | About |
|---|---|
| `keys.test.ts` | cell keys and targets: parsing, formatting, round trip |
| `store.test.ts` | applying a batch, new screen, a timer's `ack`, numbers per target, the app's layout, theme and focus, notifications, `Notify` banners (stack, timeout, closing) |
| `client.test.ts` | reconnection and `close()`, shape of each outgoing message, a batch's effects (`Launch`, `Copy`, `Download`, `Print`, `Notify` banners put in the store), `SaveData` data (sent on connection, `save` and `clear`, one `localStorage` entry per app) |
| `style.test.ts` | colors, text styles, border and background according to `DisplayMode` |
| `input.test.ts` | pace of sending the input: immediate, after a pause (a single value), flush before the `change`, stop, delay changed while typing; `triggerDelay` from `TriggerOutput` |
| `catalog.test.ts` | `REGISTRY` against the catalog restored from the `Pp.Canvas` package (`catalog-file.ts`, read after `dotnet build`): each key is a real catalog type (a typo ends as a dashed footprint without saying anything), one view per key, each view in its family's file |
| `scale.test.ts` | scale, centering, viewport bounds |
| `theme.test.ts` | the app's Fluent theme mounted from the `theme` field: ramp → `BrandVariants` (10…160), text on `Primary`, font, fallback to Fluent's default |
| `i18n.test.ts` | chrome language: French reference, English from the catalog with values in place, any other language in English, missing text in French |
| `render.test.tsx` | projection of a batch by `react-dom/server`: positions, texts, colors, `Visible`, `DisplayMode`, footprints, icons, layout, errors; focus and accessibility: `tabindex` brought back to 0 or -1, `role="button"` of a reachable label, `aria-label`, `lang` (set on all rendered controls), screen name, `aria-live`, heading tag, ring variables; interaction modes of the modern controls: `View` carries `aria-disabled` or `readOnly`, never `disabled` |
| `browser.test.tsx` | React mounted in jsdom, fake socket: click, typing, `change`, local value against an older `ack`, input changed by the app, delayed input (including an `ack` received during the pause), modern inputs (`TriggerOutput.Keypress` pace, number sent converted), reconnection, `resize`, rendered `AutoHeight` heights (one message per frame, nothing when the published height is the same); gestures of a modern control in `View` (refused, still reachable) and in `Disabled` (out of the tab order); viewport: preset clicked (uniform scale and letterbox), handle read by a fake `ResizeObserver`, zoom (`±`, direct input and its draft, only the footprint changes), stage cap on the virtual size, zoom bounded by the stage; `SetFocus`: `document.activeElement` on the batch's target, set again on the same target in another batch, no effect on a target absent from the DOM |
| `transition.test.tsx` | `ScreenTransition`: copy of the screen left under the animated incoming one (`Cover`) or over it and animated (`UnCover`), removed at the end of the animation; nothing without transition |
| `api.test.ts` | host HTTP: opening a path, dropping the bytes of a `.msapp`, URL carrying the id and the path (`reload`, `close`, `browse`), engine refusal returned with its message, non-JSON response reduced to its status, silent engine as `HostUnreachable` |
| `host.test.tsx` | choosing the app before the protocol: the only loaded app plugs in once, without app the app view mounts empty and nothing is connected, dropping a `.msapp` opens the page on it |
| `explorer.test.tsx` | breadcrumbs (Windows and POSIX paths, roots, truncation at 4) and panel: list of roots, going down, opening an app folder, a package opens on clicking its row, restart at the last folder visited, host message and back to the roots |
| `live.test.tsx` | end to end against a real dev runtime: start screen, click, navigation; and the frozen batch of `testdata.ts` (tree, values, layout, theme, focus) compared with what the runtime publishes |
| `testdata.ts` | startup batch of the `Runtime` fixture (Accueil screen), copied from the runtime and checked by `live.test.tsx` — except `SYNTHETIC`, the controls written for the tests: the modern views and FluentV9 families the fixture does not carry, plus `Visible` false and the footprint of a non-rendered type |
| `test-setup.ts` | French language for all the tests, whatever the machine's |

## Running

- `npm test`: everything, `live.test.tsx` skipped without `PP_DEV_WS`. The `pretest` script builds `engine/src` first: the control catalog ships as loose files in the `Pp.Canvas` package, and `catalog.test.ts` and `render.test.tsx` read it from that output (`PP_CANVAS_CATALOG` for another path). The CI runs the suites (`.github/workflows/`, read by both forges), green on both self-hosted runners ([ROADMAP](../../../ROADMAP.md#distribution)).
- `npm run test:live`, dev runtime launched on the `Runtime` fixture (delivered by the `Pp.Canvas.Fixtures` package into the host tests' output, after a `dotnet build canvas/engine`):

  ```
  dotnet run --project ../../engine/src -- dev ../../engine/tests/bin/Debug/net10.0/fixtures/apps/Runtime
  PP_DEV_WS=ws://localhost:5180/ws npm run test:live
  ```

- `npm run typecheck`: typing only (`tsc --noEmit`, `strict` and `noUncheckedIndexedAccess`; the `build` script already includes it).
- `npm run lint`: ESLint (flat config `eslint.config.js`) with the `react-hooks` rules and those of `typescript-eslint`, deliberately **without** type-checking — `tsc --noEmit` is already stricter on types, and it runs in `build`. The linter carries the structure and hooks rules the editor's language server does not know; it runs in `build`.
- `node scripts/i18n-test.mjs` (repository root): each chrome text has its English translation (also the host's and Dataworld's; the engine's are checked in the library).

## Method

- Static projection for what shows in the HTML; jsdom mounting for effects, hooks and DOM events. jsdom has no rendering engine: sizes and scales are tested on the pure functions (`scale.ts`), and in the DOM one reads back the factor set in the `transform` rather than the serialized string, which jsdom rounds.
- Each mount is unmounted after its test (`afterEach`): a test's ids do not linger in the next one's `document`.
- What jsdom lacks is lent: fake `ResizeObserver` to exercise the handle; the native `WebSocket` does not work under jsdom (fake socket injected by the `Client`'s factory).
- Input in jsdom: prototype `value` setter, then an `input` event (React tracks `value` itself); leaving a field by a bubbling `focusout` (that is what React listens to for `onBlur`).
- Two mounting traps: effects only flush after the first render — wait for the lent `ResizeObserver`s to exist before firing them; and two synchronous `setState`s in the same turn overlap (the second keeps the current render's value) — one gesture after the other is tested by two clicks separated by a wait.
- What is frozen in `testdata.ts` (elements, values, layout) must stay what the runtime publishes: the `live.test.tsx` guard compares it; a case that needs a state the fixture does not publish (`DisplayMode` `Disabled`) sets it itself.

## Extending

- New control: a case in `render.test.tsx`, with its properties in `testdata.ts` (values as the runtime publishes them).
- New event: its shape in `client.test.ts`, its sending from the UI in `browser.test.tsx`.
- New chrome text: ``tr`…` ``, then `node scripts/i18n-test.mjs --write` and its English in `en.json`.
