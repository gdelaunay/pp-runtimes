# References

External sources on running Power Fx and canvas apps, and what each one establishes.

## Microsoft

- [Power-Fx, discussion #384](https://github.com/microsoft/Power-Fx/discussions/384): Power Apps uses `Microsoft.PowerFx.Core` (the same as the engine’s, forked since into `Pp.PowerFx.Core`) for parsing and typing, but not the interpreter: an internal C# backend compiles the formulas to JavaScript. No public JS implementation. Power Virtual Agents (Copilot Studio) runs C# Power Fx in WASM.
- [Power Fx: open source](https://www.microsoft.com/en-us/power-platform/blog/2021/11/02/power-fx-open-source-now-available/) (2021): JavaScript generator for Power Apps, SQL generator for Dataverse formula columns; the C# interpreter targets server hosts.
- [microsoft/Power-Fx](https://github.com/microsoft/Power-Fx): the engine (MIT). `docs/overview.md` for the expected behavior of the runtime ("*recalculates automatically*", "*always live*"), not only of the language; `docs/imperative.md` for `Set`, `Collect` and `Patch` as an imperative language over in-memory data.

## Power Apps player (observed)

The JS served by the player of a published app:

- The app is generated code (`initappmagic`): control tree and property metadata (`__addC`, `__addCP`: type, default, converter, data/design/behavior category), screens loaded on demand (`screenCodegenArray`, `delayloadscreens`).
- Classic controls in WinJS (`WinJS.Class.define`), reactive properties: `modelProperties.X.getValue()` / `setValue()`, one `onChangeX` handler per property.
- Data sources over CDP: `GetRows`, `$filter`, `$apply`, `$top`, `@odata.nextLink`, delegable operators, `maxGetRowsCount`.
- App feature flags (`appPreviewFlags`): `userdefinedtypes`, `errorhandling`, `fluentv9controlspreview`…
- Focus and accessible names, observed on a published app (verdicts kept in [support](support.md#focus-and-accessible-names), observation method below): the classic ring is the border of an always-present overlay (`appmagic-borderfill-container`), the controls carry `outline: none` and the `no-focus-outline` class; a `Classic/TextInput` renders `aria-label` on its `<input>` and an inner `<button aria-label="Effacer la valeur">`, not rendered here; a scrolling gallery is a `role="list"` stop with its rows as `role="listitem"` (`aria-posinset`, `aria-setsize`); modern controls are `fui-*` components driven by tabster, with an inert stop (`data-tabster-dummy`) before a `Toolbar` and at the end of the screen; the app sits in `<iframe id="fullscreen-app-host" title="application">` and its screen in `<div class="a11y" aria-label="<name>">` without role.

### Method for a player observation

- **Two grounds, always to distinguish**: the Studio preview (<https://make.powerapps.com>, `F5`; modern controls: Settings → Updates → "Modern controls and themes" on, then reload the editor), and the **published player** (app saved then shared as a play link) — the reference, what the runtime imitates. They already diverge on gallery loading.
- **DOM**: DevTools → Elements targeting the app's **iframe** (right-click on the control → Inspect). Note `tabindex`, `role`, `aria-*`, `lang`, the rendered tag, and the **computed** styles on focus (`border`, `outline`, `box-shadow`).
- **Accessible name**: DevTools **Accessibility** panel, read the computed name and its source; otherwise give `aria-label`, `aria-labelledby`, the node's text and `title`.
- **Tab sequence**: in the iframe's console, a listener gives it without noting anything by hand — `document.addEventListener('focusin', e => console.log(e.target.id || e.target.tagName, e.target.getAttribute('tabindex')), true)`.
- **What we reproduce**: identically, what a formula can read (converted values, error messages, property defaults); the interface (displayed texts, accessible names) follows the observation but is freely corrected: texts left in English translated, typos and oddities dropped. Two locales only, fr-FR and en-US ([library support page](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md)): a language observation is made in those two, without untangling Power Apps' settings (account, browser, exact tag).
- **One answer = one measurement**: DOM excerpt copied rather than described, tab sequence noted, screenshot when the visual matters, date and ground. No extrapolation from one control to another, and the Microsoft docs are not proof. The verdicts of an observation are recorded in the behavior's doc ([support](support.md)), not in a separate sheet.

## Fluent UI

- [microsoft/fluentui](https://github.com/microsoft/fluentui) (`master` branch): `packages/react-components/theme-designer/src` and `packages/tokens/src`, the theme computation Power Apps applies to its modern themes — observed, explained and checked against the player in [Fluent theme computation](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/fluent-theme-calcul.md), ported by the library’s `Typing/BrandPalette.cs`.

## Power Fx in the browser

- [NETWORG/power-fx-wasm-demo](https://github.com/NETWORG/power-fx-wasm-demo) and [J. Hajek's post](https://hajekj.net/2022/10/17/power-fx-in-javascript/) (2022): Blazor WASM (.NET 7, Power Fx 0.2.3-preview), React front end, `[JSInvokable]` calls (evaluation, language server) in JSON. Proof of feasibility, without AOT or measurements.
- [ECas95/canvas-app-visualizer](https://github.com/ECas95/canvas-app-visualizer): canvas app static analyzer (TypeScript); Blazor WASM host with Power Fx 1.8.1 and a `JSExport` boundary in JSON ([PR #12](https://github.com/ECas95/canvas-app-visualizer/pull/12)), parser loaded on demand in the React app ([PR #13](https://github.com/ECas95/canvas-app-visualizer/pull/13)). Analysis only, no execution.
- [ECas95/powerfx-playground](https://github.com/ECas95/powerfx-playground): partial local evaluator, optional .NET service with the 1.8.1 interpreter.

## pp-toolkit

- `docs/en/tests.md`: the limits of tests on the Microsoft side — no local execution, Test Engine deprecated since April 2026 —, which this runtime lifts.
- `reference/controls/README.md` and `scripts/controls-*.mjs`: generation of the control catalog ([reference](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/reference.md)) — [gdelaunay/pp-toolkit](https://forgejo.gdelaunay.fr/gdelaunay/pp-toolkit.git), commit `8534f58`.
