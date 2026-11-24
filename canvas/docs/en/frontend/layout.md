# App viewport

The host page (chrome) and the app it displays in a viewport, scaled in Fixed, at the viewport's size in Responsive. The engine holds `App.Width/Height` and `Screen.Width/Height` ([hosting](../engine/hosting.md)). [Back](../frontend.md)

## Files

| File | Role |
|---|---|
| `src/App.tsx` | the chrome's `FluentProvider` then the app's (theme published by the engine), bar (app name, connection, screen, `busy`, `error`), stage, page title `<name> — Preview`, `AppFrame` mounted once `app` is received |
| `src/frame.tsx` | `AppFrame`: viewport and its virtual size, settings (presets, fields, zoom), cap to the stage, scale, `resize` |
| `src/confirm.tsx` | `ConfirmDialog`: the `Confirm` box (Fluent `Dialog` in the app theme), opened by the engine's question, closed by the answer (`client.answer`) |
| `src/transition.tsx` | `ScreenTransitionHost`: host of the current screen; when a screen arrives through a `ScreenTransition`, frozen copy of the screen left (taken before the update) and animation of both (Web Animations), copy removed at the end |
| `src/notices.tsx` | `Notices`: the `Notify` banners (`status.notices`), with the player's look (Fluent v8 `MessageBar`: background and icon by type), stacked over the app at the top of the stage; "Fermer" removes them (`store.dismissNotice`) |
| `src/errorbar.tsx` | `ErrorBar`: the chrome's error bar, the same everywhere — the host's refusal below the bar, the runtime's error in the app's; dismissible `MessageBar` with the red circle icon (Power Apps', not Fluent's diamond), single line with ellipsis when the container is narrow. Text at the player `MessageBar` size (12 px, like the `Notify` banners): `--fontSizeBase300`/`--lineHeightBase300` tokens overridden, not Fluent's 14 px default |
| `src/theme.ts` | chrome theme: Power Apps palette, light/dark/auto mode; `appTheme`, `useAppTheme`: the app's Fluent theme, mounted from the `theme` field |
| `src/index.css` | chrome layout and tokens; the app's styles come from the engine. `.phys` (on-screen footprint), `.box` (virtual box and its `max-*`), `.canvas` (drawn position and scale) |
| `src/scale.ts` | pure functions: `fit`, `center`, `clamp` |

The chrome is made of Fluent v9 components (`Badge`, `Text`, `Spinner`, `MessageBar`, `ToggleButton`, `Divider`, `Label`, `Input`, `Button`), without its own style apart from layout. Its texts follow the browser language (`i18n.ts`, [conventions](../frontend.md#conventions)). The rendered app has its own `FluentProvider`, theme from its engine: its colors stay the engine's, and it stays light whatever the chrome theme.

## AppFrame

- Mounted with a key on the design dimensions: its size starts from them, and starts again from them if they change.
- Viewport size: React state, in **virtual** pixels — those the engine sees. Native handle (`resize: both`) read by a `ResizeObserver`, fields in px, presets (`devices()`: phone 375 × 667, tablet 1024 × 768, desktop 1280 × 800, plus "Design" at the app's dimensions) as `ToggleButton`s pressed while the size matches. Bounded at 120 px (`clamp`).
- **Zoom**: visual zoom of the viewport, 10 % to 400 % and at most the zoom at which the box fills the stage (beyond it, `+` grayed, input brought back to the max), by `±` snapped to multiples of 5 (61 → `−` → 60, 61 → `+` → 65) or by direct input — the draft shows as is, leaving the field takes back the normalized value. The zoom **never** changes the virtual size: the box keeps its own, `transform: scale(ratio)` draws it on screen, and the occupied footprint (`phys`) is size × ratio. The panel shows the chosen zoom, not the computed scale — `fit`'s factors can only be read in the canvas's `transform`.
- **Stage cap**: a second `ResizeObserver` (on `.boxwrap`) gives the available space; the footprint never exceeds it — no overflow, no page scrolling. The virtual size is bounded at `available / ratio` (`maxVirtual`): handles (`maxWidth`/`maxHeight` in CSS), fields, presets and observed sizes go through `cap`, and a shrinking space shrinks the box at once.
- Letterbox bands: `--colorNeutralBackground5`, so they follow the theme.
- Viewport border as `outline`, outside the box: the size read and reported is the app's.
- **Fixed**: canvas at the design dimensions, `transform: scale` from `fit`, placed by `center`.
- **Responsive**: canvas at the viewport's size, without scale; `client.resize` at each change, without delay — the player follows `App.Width` continuously during the gesture ([support](../support.md#screen-and-viewport)), and the `ResizeObserver` already fires only once per frame (React batches the sizes of one turn: the last one goes) —, and at each new `app` (the restarted runtime has forgotten the size). In Fixed, the engine is not told about the zoom nor the viewport size: `App.Width/Height` stay the design's.

## Scale

| Function | Role |
|---|---|
| `fit(window, design, ratio)` | scale `{x, y}`: uniform (`min`) if the ratio is locked, per axis otherwise |
| `center(window, canvas)` | offset `{x, y}` centering the drawn canvas (letterbox) |
| `clamp(value, min = 120)` | bounded integer size; non-number → minimum |

## Extending

- **Preset**: an entry in `devices()` (`frame.tsx`).
- **Zoom bounds**: `stepZoom` and the `Math.min(400, Math.max(10, …))` of the direct input (`frame.tsx`); the scale rule itself is in `scale.ts`.
- **Chrome theme**: palette and accent fixes in `theme.ts`; the bar's button cycles `auto → light → dark` (choice persisted in `localStorage`, `auto` follows `prefers-color-scheme`).
- **App theme**: `appTheme` mounts the 16 published shades as `BrandVariants` (`Darker70`…`Darker10` = 10…70, `Primary` = 80, `Lighter10`…`Lighter80` = 90…160), always with `createLightTheme` — a Power Apps modern theme keeps its light canvas, whatever the luminance of its primary color; `PrimaryForeground` (computed by the engine) goes to `colorNeutralForegroundOnBrand` and `colorNeutralStrokeOnBrand`, `Font` to `fontFamilyBase`. Without a published theme, or incomplete ramp: Fluent's default.
- **`ShowStatusBar` area**: `layout.showStatusBar` is published and received, nothing is rendered — observations and scope of the limit: [support](../support.md#screen-and-viewport).
- Scale rule: `fit` and its tests. The player does not recompute the scale in Fixed when the window is resized ([support](../support.md#screen-and-viewport)); the dev viewport does — the host is master of the size.
