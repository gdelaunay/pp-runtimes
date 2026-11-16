# Fluent UI theme computation (Theme Designer)

How the Fluent UI React v9 [Theme Designer](https://storybooks.fluentui.dev/react/?path=/docs/theme-theme-designer--docs) turns a key color, a torsion and a vibrancy into a theme: it is the computation Power Apps applies to an app's modern themes, and that the runtime reproduces (`Typing/BrandPalette.cs`, anchor table `reference/hue-snapping.json`). Read in `microsoft/fluentui` (`master` branch): `packages/react-components/theme-designer/src` and `packages/tokens/src`. The figures come from the code, **executed** and checked against the player: the 16 shades come out identical, negative torsion and vibrancy included. What Power Apps adds to it (primary color lock, text on `Primary`, adjusted shades, font): [§6](#6-what-power-apps-adds). Supported state: [support](support.md#navigation-and-app). [Back](README.md)

## Overview

```
key #RRGGBB ─┐
torsion  ────┼─► brand ramp (16 shades) ─► createLightTheme / createDarkTheme ─► tokens
vibrancy ────┘        brand[10…160]               (fixed mapping brand → tokens)
```

- Only 3 inputs matter: **key color**, **hue torsion**, **vibrancy**. The theme name is only used for export.
- Everything that is not "brand" (neutrals, statuses, palette, shadows, spacing, fonts…) is **constant** and does not depend on the inputs.

## 1. Inputs (`Sidebar/Form.tsx`, `Context/ThemeDesignerContext.tsx`)

| Input | UI | Value passed to the computation |
|---|---|---|
| Key color | typed hex (non-hex filtered); default `#0F6CBD` | `padEnd(7, '0')` (`#0F6` → `#0F60000`) |
| Hue torsion | slider −50…50 (integer), default 0 | `value / 100` → −0.5…0.5 (° of hue per unit of L*) |
| Vibrancy | slider −50…50 (integer), default 0 | `value / 100` → −0.5…0.5 |

- 20 ms debounce, then the `updateThemeWithCustomerAttributes` action.
- It recomputes the ramp and the theme (light or dark depending on `isDark`) and **clears all the token overrides**.
- `vibrancy` feeds **both** control points: `darkCp = lightCp = vibrancy`. It is not an offset from the defaults of `getBrandTokensFromPalette` (`2/3` and `1/3`): at 0, both are 0.
- The first render uses the static `brandWeb` ramp; the form's effect replaces it on mount with the computed ramp (key `#0F6CBD`, 0, 0).
- In the Power Apps dialog ("Create a custom theme"), torsion and vibrancy range from **−100 to 100**, beyond the Designer's sliders. The rest of the computation is the same: the port bounds nothing (checked at 91 and −71).

## 2. Brand ramp (`utils/getBrandTokensFromPalette.ts`, `colors/palettes.ts`)

`getBrandTokensFromPalette(keyColor, { hueTorsion, darkCp, lightCp })` calls `hexColorsFromPalette(keyColor, palette, 16, 1)`: 16 shades, `linearity = 1`, `curveDepth = 24`. The result's keys go from `10` to `160` by steps of 10 (shade *i* → `(i+1)*10`).

### 2.1 Computation space

CIE **Lab D50** (`colors/csswg.ts`, port of the CSS Color 4 functions). `hex_to_LCH` does: hex → sRGB 0–1 → XYZ D65 → D50 → Lab → LCH. The key becomes `[L, C, h]`.

### 2.2 Curve (`curvePathFromPalette`)

Two quadratic Béziers joined at the key, in Lab space `(L, a, b)`, with `(l, a, b) = LCH_to_Lab(key)`:

| Curve | P0 | P1 (control) | P2 |
|---|---|---|---|
| Dark | black `(0, 0, 0)` | `(l·(1 − darkCp), a, b)` | key |
| Light | key | `(l + (100 − l)·lightCp, a, b)` | white `(100, 0, 0)` |

- `darkCp` and `lightCp` are thus the fraction of L travelled towards the extremes.
- The larger they are, the more chroma is kept near the key before fading towards black/white. The smaller they are, the more linearly the chroma decreases.
- The curve also carries `torsion = hueTorsion` and `torsionT0 = l` (the key's L*).

### 2.3 Sampling the curve (`colors/geometry.ts`, `paletteShadesFromCurve`)

1. Divisions per curve: `ceil(24 · (1 + |torsion || 1|) / 2)`. With torsion 0 the `|| 1` applies, hence 24. With 0.5: 18.
2. Points evenly spaced in *t* on each Bézier (standard quadratic formula), consecutive duplicates removed (the key point appears only once).
3. **Helix** (`getPointOnHelix`): each Lab point → LCH, then `h += torsion · (L − torsionT0)`, then back to Lab.
   - The hue therefore pivots around the key (zero offset at `L = L_key`).
   - The direction is reversed between the darker and the lighter shades.
   - Torsion 0: no rotation.

### 2.4 Target lightness of each shade (`colors/hueMap.ts`)

1. `hexToHue(key)`: rounded integer HSL hue (0–359).
2. `hueToSnappingPointsMap[hue]` gives `[min, center, max]`, a table of 360 entries generated upstream ("generated from Arman"). The values are fractions of 1, ×100 to get an L*:

   | | Order of magnitude |
   |---|---|
   | min | ≈ 0.85 to 1.1 |
   | center | ≈ 14.8 to 17.7 |
   | max | ≈ 85.8 to 88.7 |

3. `linearInterpolationThroughPoint(min, max, center, 16)` produces 16 L* in two linear segments:
   - the `center` value falls at index `floor(15 · (center − min)/(max − min))`, that is **2** for all hues (shade 30);
   - `[min → center]` in 2 steps, `[center → max]` in 13 steps.
4. With `linearity = 1`, the logarithmic component (`getLogSpace`) has weight 0. The L* scale is therefore **identical for all keys of the same HSL hue**: it depends neither on the key's L*, nor on the torsion, nor on the vibrancy.
   - Each value is bounded to `[min, max]`.
   - Example for a hue with `center ≈ 14.85` and `max ≈ 85.85` (indicative values): shade 10 ≈ 0.85, 20 ≈ 7.9, 30 ≈ 14.85, 40 ≈ 20.3, then +5.46 per step up to 160 ≈ 85.85.

Fluent's default is `linearity = 0.75`; Power Apps apps bring the ramp's scale to `1` (observed on the player).

### 2.5 Color of each shade

For each target L* `l`:

1. Walk through the curve's points, advancing the index while `l > points[c+1].L`.
   - The points' L* must therefore increase with the index.
   - See "Limits" for negative vibrancies.
2. **Linear interpolation in Lab** `(L, a, b)` between the two surrounding points.
3. `snap_into_gamut`: if the point is outside sRGB, the **chroma is reduced by bisection** (L and h fixed, tolerance 0.0001) down to the gamut boundary.
4. `Lab_to_hex`: Lab → sRGB, per channel `floor(x · 256)` bounded to 0…255.

### 2.6 Limits of the computation, and what the port does with them

- **Negative vibrancy**: `darkCp < 0` places the dark control above the key's L*, `lightCp < 0` places the light control below; the Bézier's L* is no longer monotonic, whereas the walk of §2.5 assumes it increases. Fluent can go out of the array (exception); the port stops at the last point. This is what produces the **chroma step between shades 140 and 150** at a vibrancy of −47, visible on the player and reproduced as is: parity requires keeping it, not fixing it.
- **HSL hue 360**: `Math.round` can return 360 for a key close to pure red, whereas the table stops at 359. The port bounds the index at 359.
- **Key without `#`**: `hexToHue` reads the hex at fixed offsets from the `#`, a key without `#` is badly split — in Fluent as in the port. Not relevant in practice: Studio always writes a `#` in `References/ModernThemes.json`.

## 3. Ramp → theme (`packages/tokens/src/utils`, `alias/lightColor.ts`, `alias/darkColor.ts`)

`createLightTheme(brand)` and `createDarkTheme(brand)` assemble:

- the color tokens generated by `generateColorTokens(brand)`;
- the constant tokens (`borderRadius`, font sizes and families, `strokeWidths`, spacing, durations, curves);
- `colorPaletteTokens` and `colorStatusTokens` (constant);
- the shadows `shadow2…shadow64`: `0 0 <blur> <ambient>, 0 <y> <blur> <key>`, with constant rgba (neutral: 0.12 / 0.14; brand: 0.30 / 0.25).

**No brand color is recomputed.** Each brand token points to a fixed shade of the ramp; the neutrals are fixed grays. The Theme Designer only changes two tokens in dark (see below).

On the runtime side, this level is the front end's: the engine publishes the 16 shades (`theme` field of the [protocol](protocol.md)), and `frontend/react/src/theme.ts` mounts them as `BrandVariants` for the app's `FluentProvider`, with `createLightTheme` only — a Power Apps modern theme keeps its light canvas. The player sets the same tokens (46 brand tokens observed, no difference from the mapping below, uppercase hex for `PowerAppsTheme` and lowercase for a custom theme).

### Brand → tokens mapping

The tokens not listed (neutrals, statuses, palettes, shadows) do not depend on the brand.

| Token | Light | Dark |
|---|---|---|
| `colorBrandBackground` | 80 | **70** |
| `colorBrandBackgroundHover` | 70 | **80** |
| `colorBrandBackgroundPressed` | 40 | 40 |
| `colorBrandBackgroundSelected` | 60 | 60 |
| `colorCompoundBrandBackground` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorBrandBackgroundStatic` | 80 | 80 |
| `colorBrandBackground2` (Hover / Pressed) | 160 (150 / 130) | 20 (40 / 10) |
| `colorBrandBackground3Static` / `4Static` | 60 / 40 | 60 / 40 |
| `colorBrandBackgroundInvertedHover` / `Pressed` / `Selected` | 160 / 140 / 150 | same |
| `colorBrandForeground1` | 80 | 100 → **110** (designer override) |
| `colorBrandForeground2` (Hover / Pressed) | 70 (60 / 30) | 110 → **120** (designer override) (130 / 160) |
| `colorBrandForegroundLink` (Hover / Pressed / Selected) | 70 (60 / 40 / 70) | 100 (110 / 90 / 100) |
| `colorCompoundBrandForeground1` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorBrandForegroundInverted` (Hover / Pressed) | 100 (110 / 100) | 80 (70 / 60) |
| `colorBrandForegroundOnLight` (Hover / Pressed / Selected) | 80 (70 / 50 / 60) | same |
| `colorNeutralForeground2Brand` / `3Brand`: Hover, Pressed, Selected | 80, 70, 80 | 100, 90, 100 |
| `colorBrandStroke1` | 80 | 100 |
| `colorBrandStroke2` (Hover / Pressed / Contrast) | 140 (120 / 80 / 140) | 50 (50 / 30 / 50) |
| `colorCompoundBrandStroke` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorNeutralStrokeAccessibleSelected` | 80 | 100 |

**Designer override** (`createDarkThemeWithUpdatedMapping`): after `createDarkTheme(brand)`, it forces `colorBrandForeground1 = brand[110]` (instead of 100) and `colorBrandForeground2 = brand[120]` (instead of 110). Fluent's own dark themes keep the original mapping.

## 4. Manual overrides and accessibility check

- `addOverride`: the user replaces a token with another shade of the ramp. The value is stored in `lightThemeOverrides` or `darkThemeOverrides`, and the displayed theme is `{ ...createXTheme(brand), ...overrides }`. Switching light/dark reapplies the overrides of the chosen mode.
- Overridable tokens (`getOverridableTokenBrandColors`):
  - name starting with `color`, containing `Brand`, without `Palette`, `Shadow` or `NeutralStroke`;
  - plus `colorNeutralStrokeAccessibleSelected`;
  - minus `colorBrandBackgroundInverted` and `colorNeutralForegroundOnBrand`.
- The current shade of each token is found by **hex equality** with the ramp.
- Check (`getAccessibilityChecker`), on pairs of tokens (`AccessiblePairs.ts`):
  - **WCAG 2.1 contrast**: `(L1 + 0.05)/(L2 + 0.05)` on the sRGB relative luminance, rounded to 0.1, passes if ≥ threshold. A pair with `transparent` or a missing token is considered passing. Pairs whose compared hex is already tested are skipped (`added`).
  - **Lightness gap**: `(L*₂ − L*₁)/L*₁ · 100`, truncated to 0.1, compared with the threshold (≤ if the threshold is negative, ≥ otherwise).

## 5. Export

The export takes the theme name (`themeName`, default `myNewTheme`), the ramp (uppercase hex) and the overrides expressed as `name[shade]` (`utils/toString.ts`). The theme is then rebuilt on the project side with `createLightTheme` / `createDarkTheme`.

## 6. What Power Apps adds

Power Apps-specific mechanisms, absent from the Designer, observed on the player and ported by `BrandPalette`:

- **Locked primary color** (`ThemePrimaryColorLocked`): `Primary` **is** the key, not snapped to the ramp's luminance scale (it is this snapping that ensures contrast in Fluent's computation — unlocked, `Primary` is shade 80, e.g. `#45706b` for a key `#3ec0c9`). The other 15 shades are the key mixed with black and white **channel by channel in 8-bit sRGB, by steps of 10 %**, rounded to the nearest integer: `Darker70…Darker10` = key × 0.3…0.9, `Lighter10…Lighter80` = key + (255 − key) × 0.1…0.8. Torsion and vibrancy are ignored, and their inputs disabled in Studio. The two modes do not give the same ramp (15 shades out of 16 differ with identical key and settings).
- **Shades adjusted by hand**: the Power Apps dialog lets you change each shade of the palette (with "Reset" per shade). The archive carries them as `ColorOverrides` — 16 slots aligned on the indices 10…160, empty except the adjusted shade — applied **on the computed ramp**, locked or not, extreme settings or not.
- **Text on `Primary`** (`PrimaryForeground`): black if the YIQ brightness `(299·R + 587·G + 114·B) / 1000` of `Primary` reaches 128, white otherwise — on a computed or locked `Primary` as on the predefined ones. Observed on 17 themes, boundary between `#7f7f7f` (127, white) and `#808080` (128, black); a WCAG contrast threshold is wrong on `#767676`, `#777777`, `#7f7f7f`, `#00a000` and `#6a7a7f`, HSL lightness on `#00e000` and `#4040ff`. It is therefore not the Theme Designer's contrast check.
- **Themes without data**: `PowerAppsTheme` and the **product's predefined themes** have only their name in the archive, neither key nor settings. Their ramps are product tables, observed on the player (`Copy(JSON(App.Theme))`) and stored by name (`BrandPalette.Predefined`): `PowerAppsTheme` (Fluent's static one, `brandWeb`), `TeamsTheme`, `SharePointTheme`, `SteelTheme`, `RedTheme`, `OrangeTheme`, `GreenTheme`, `PlatinumTheme`; default font, white text. Not a computation: `GreenTheme` is not monotonic (`Darker30` lighter than `Darker20`). An unknown name takes `PowerAppsTheme`'s ramp.
- **Font**: `App.Theme.Font` returns the **text** of the CSS list the archive carries (`'Segoe UI', 'Open Sans', sans-serif`, written by Studio without the user's choice; `PowerAppsTheme` has no entry and returns the default list `'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif`). The `Font` property of the classic controls is therefore typed as text, although the catalog declares it as an enumeration: Studio writes the rule `App.Theme.Font` at publication, and a family from the menu (`Font.'Open Sans'`) goes in coerced to its label.
- **Classic themes** (`References/Themes.json`, "Modern controls and themes" off): outside this computation. They have no effect on `App.Theme`, nor on the modern controls (observed). Applying a classic theme makes **Studio write the values into the properties** of each classic control (`Fill: =RGBA(211, 66, 9, 1)`, `HoverFill: =ColorFade(…)`, `Font: =Font.'Open Sans'`…, the screen gets its `Fill`), and a control inserted afterwards gets them on insertion: the YAML already carries the theme. The runtime therefore does not need to read `Themes.json`. Under a modern theme, on the contrary, no style property is written: the style comes from the catalog defaults linked to `App.Theme`.

## Observation apps

Seven exports of the same app (`Essai Nouvelle App`, export **outside a solution**: `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`, an archive with the same entries as the fixtures' `.msapr`, without the `msapp/` prefix), under `_upstream/`. Only the theme changes from one to the next; it is the basis of the verdicts above and of the fixture `engine/tests/fixtures/apps/Themes` (tested by `ThemeTests`).

| Export | Active theme | What it establishes |
|---|---|---|
| `themes-1-powerapps` | `PowerAppsTheme` | the entry without settings: Fluent's static ramp |
| `themes-2-orange` | `Orange` (custom, key `#E8590C`) | the computed ramp, torsion 0, vibrancy 0 |
| `themes-3-bleumarin` | `Bleu marin` (key `#0B2A5B`) | same, another HSL hue |
| `themes-4-classique-corail` | modern off, classic Corail | a classic theme does not change `App.Theme` |
| `themes-5-locked` | `Locked` (key `#3ec0c9`, torsion 59, vibrancy −47, lock) | the mix by steps of 10 %, black `PrimaryForeground` |
| `themes-6-unlocked` | `unLocked` (same key and settings, without lock) | the lock / no lock gap |
| `themes-7-multiples` | `powerappsred-unlocked-modified-torsion-variance` (key `#bd3133`) | torsion 91 and vibrancy −71, one adjusted shade, `RedTheme` (predefined, without data) |

Add to these observations in Studio and its preview ("Développement" environment): the ramps of the eight predefined themes, `PrimaryForeground` on eight locked themes with keys chosen around the threshold (grays `#757575` to `#808080`, `#00a000`, `#00e000`, `#4040ff`, ramps tested by `ThemeTests`), a computed ramp with a very light key (`#ffd700`), and the application of a classic theme (Corail).

The archive stores key, torsion, vibrancy, lock, font and `ColorOverrides` — **not the shades**: the consumer computes them. The active theme is designated by the `Theme` rule of `Src/App.pa.yaml` (`=Orange`, `='Bleu marin'`), the only entry differing between exports 1, 2 and 3.

## Reproducing

The port is in `engine/src/Typing/BrandPalette.cs` (`Ramp`, `Brand`, `Locked`, `Foreground`) with the anchor table `reference/hue-snapping.json` (`hueToSnappingPointsMap`, 360 triplets). Take `colors/` (`csswg.ts`, `geometry.ts`, `hueMap.ts`, `palettes.ts`) and `getBrandTokensFromPalette` as is to get the same ramp elsewhere; then apply §6 for the Power Apps mechanisms. On the front end side, `frontend/react/src/theme.ts` mounts the shades as a Fluent theme (§3).
