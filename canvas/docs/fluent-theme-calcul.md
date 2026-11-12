# Calcul du thème Fluent UI (Theme Designer)

Comment le [Theme Designer](https://storybooks.fluentui.dev/react/?path=/docs/theme-theme-designer--docs) de Fluent UI React v9 transforme une couleur clé, une torsion et un dynamisme en thème : c'est le calcul que Power Apps applique aux thèmes modernes d'une app, et que le runtime reproduit (`Typing/BrandPalette.cs`, table d'ancrage `reference/hue-snapping.json`). Lu dans `microsoft/fluentui` (branche `master`) : `packages/react-components/theme-designer/src` et `packages/tokens/src`. Les valeurs chiffrées viennent du code, **exécutées** et confrontées au player : les 16 teintes tombent à l'identique, torsion et dynamisme négatifs compris. Ce que Power Apps y ajoute (verrou de la couleur principale, texte sur `Primary`, teintes retouchées, police) : [§6](#6-ce-que-power-apps-y-ajoute). État pris en charge : [support](support.md#navigation-et-app). [Retour](README.md)

## Vue d'ensemble

```
clé #RRGGBB ─┐
torsion  ────┼─► rampe de marque (16 teintes) ─► createLightTheme / createDarkTheme ─► tokens
vibrance ────┘        brand[10…160]               (mapping fixe brand → tokens)
```

- Seules 3 entrées comptent : **couleur clé**, **hue torsion**, **vibrancy**. Le nom du thème ne sert qu'à l'export.
- Tout ce qui n'est pas « marque » (neutres, statuts, palette, ombres, espacements, polices…) est **constant** et ne dépend pas des entrées.

## 1. Entrées (`Sidebar/Form.tsx`, `Context/ThemeDesignerContext.tsx`)

| Entrée | UI | Valeur transmise au calcul |
|---|---|---|
| Couleur clé | hex saisi (non-hex filtré) ; défaut `#0F6CBD` | `padEnd(7, '0')` (`#0F6` → `#0F60000`) |
| Hue torsion | slider −50…50 (entier), défaut 0 | `valeur / 100` → −0,5…0,5 (° de teinte par unité de L*) |
| Vibrancy | slider −50…50 (entier), défaut 0 | `valeur / 100` → −0,5…0,5 |

- Anti-rebond de 20 ms, puis action `updateThemeWithCustomerAttributes`.
- Elle recalcule la rampe et le thème (clair ou sombre selon `isDark`) et **efface tous les overrides** de tokens.
- `vibrancy` alimente **les deux** points de contrôle : `darkCp = lightCp = vibrancy`. Ce n'est pas un décalage par rapport aux défauts de `getBrandTokensFromPalette` (`2/3` et `1/3`) : à 0, les deux valent 0.
- Le premier rendu utilise la rampe statique `brandWeb` ; l'effet du formulaire la remplace dès le montage par la rampe calculée (key `#0F6CBD`, 0, 0).
- Dans le dialogue de Power Apps (« Créer un thème personnalisé »), torsion et dynamisme vont de **−100 à 100**, au-delà des curseurs du Designer. Le reste du calcul est le même : le port ne borne rien (vérifié à 91 et −71).

## 2. Rampe de marque (`utils/getBrandTokensFromPalette.ts`, `colors/palettes.ts`)

`getBrandTokensFromPalette(keyColor, { hueTorsion, darkCp, lightCp })` appelle `hexColorsFromPalette(keyColor, palette, 16, 1)` : 16 teintes, `linearity = 1`, `curveDepth = 24`. Les clés du résultat vont de `10` à `160` par pas de 10 (teinte *i* → `(i+1)*10`).

### 2.1 Espace de calcul

CIE **Lab D50** (`colors/csswg.ts`, port des fonctions CSS Color 4). `hex_to_LCH` fait : hex → sRGB 0–1 → XYZ D65 → D50 → Lab → LCH. La clé devient `[L, C, h]`.

### 2.2 Courbe (`curvePathFromPalette`)

Deux Béziers quadratiques raccordés à la clé, dans l'espace Lab `(L, a, b)`, avec `(l, a, b) = LCH_to_Lab(clé)` :

| Courbe | P0 | P1 (contrôle) | P2 |
|---|---|---|---|
| Sombre | noir `(0, 0, 0)` | `(l·(1 − darkCp), a, b)` | clé |
| Claire | clé | `(l + (100 − l)·lightCp, a, b)` | blanc `(100, 0, 0)` |

- `darkCp` et `lightCp` sont donc la fraction de L parcourue vers les extrêmes.
- Plus ils sont grands, plus la chroma est conservée près de la clé avant de s'éteindre vers noir/blanc. Plus ils sont petits, plus la chroma décroît linéairement.
- La courbe porte aussi `torsion = hueTorsion` et `torsionT0 = l` (la L* de la clé).

### 2.3 Échantillonnage de la courbe (`colors/geometry.ts`, `paletteShadesFromCurve`)

1. Divisions par courbe : `ceil(24 · (1 + |torsion || 1|) / 2)`. Avec torsion 0 le `|| 1` s'applique, d'où 24. Avec 0,5 : 18.
2. Points régulièrement espacés en *t* de chaque Bézier (formule quadratique standard), doublons consécutifs supprimés (le point clé n'apparaît qu'une fois).
3. **Hélice** (`getPointOnHelix`) : chaque point Lab → LCH, puis `h += torsion · (L − torsionT0)`, puis retour en Lab.
   - La teinte pivote donc autour de la clé (décalage nul à `L = L_clé`).
   - Le sens est inversé entre les teintes plus sombres et plus claires.
   - Torsion 0 : aucune rotation.

### 2.4 Lightness cible de chaque teinte (`colors/hueMap.ts`)

1. `hexToHue(clé)` : teinte HSL entière arrondie (0–359).
2. `hueToSnappingPointsMap[hue]` donne `[min, centre, max]`, une table de 360 entrées générée en amont (« generated from Arman »). Les valeurs sont en fraction de 1, ×100 pour obtenir une L* :

   | | Ordre de grandeur |
   |---|---|
   | min | ≈ 0,85 à 1,1 |
   | centre | ≈ 14,8 à 17,7 |
   | max | ≈ 85,8 à 88,7 |

3. `linearInterpolationThroughPoint(min, max, centre, 16)` produit 16 L* en deux segments linéaires :
   - la valeur `centre` tombe à l'indice `floor(15 · (centre − min)/(max − min))`, soit **2** pour toutes les teintes (teinte 30) ;
   - `[min → centre]` en 2 pas, `[centre → max]` en 13 pas.
4. Avec `linearity = 1`, la composante logarithmique (`getLogSpace`) est pondérée 0. L'échelle de L* est donc **identique pour toutes les clés d'une même teinte HSL** : elle ne dépend ni de la L* de la clé, ni de la torsion, ni de la vibrance.
   - Chaque valeur est bornée à `[min, max]`.
   - Exemple pour une teinte à `centre ≈ 14,85` et `max ≈ 85,85` (valeurs indicatives) : teinte 10 ≈ 0,85, 20 ≈ 7,9, 30 ≈ 14,85, 40 ≈ 20,3, puis +5,46 par pas jusqu'à 160 ≈ 85,85.

Le défaut de Fluent est `linearity = 0,75` ; les apps Power Apps portent la rampe de l'échelle à `1` (relevé au player).

### 2.5 Couleur de chaque teinte

Pour chaque L* cible `l` :

1. Parcours des points de la courbe, avec avance de l'indice tant que `l > points[c+1].L`.
   - Les L* des points doivent donc croître avec l'indice.
   - Voir « Limites » pour les vibrances négatives.
2. Interpolation **linéaire en Lab** `(L, a, b)` entre les deux points encadrants.
3. `snap_into_gamut` : si le point est hors sRGB, la **chroma est réduite par dichotomie** (L et h fixes, tolérance 0,0001) jusqu'à la frontière du gamut.
4. `Lab_to_hex` : Lab → sRGB, par canal `floor(x · 256)` borné à 0…255.

### 2.6 Limites du calcul, et ce qu'en fait le port

- **Vibrance négative** : `darkCp < 0` place le contrôle sombre au-dessus de la L* de la clé, `lightCp < 0` place le contrôle clair en dessous ; la L* du Bézier n'est plus monotone, alors que le parcours du §2.5 la suppose croissante. Fluent peut sortir du tableau (exception) ; le port s'arrête au dernier point. C'est ce qui produit la **marche de chroma entre les teintes 140 et 150** à une vibrance de −47, visible dans le player et reproduite telle quelle : la parité demande de la garder, pas de la corriger.
- **Teinte HSL 360** : `Math.round` peut renvoyer 360 pour une clé quasi rouge pur, alors que la table s'arrête à 359. Le port borne l'indice à 359.
- **Clé sans `#`** : `hexToHue` lit les hex à des offsets fixes depuis le `#`, une clé sans `#` est mal découpée — chez Fluent comme dans le port. Sans objet en pratique : Studio écrit toujours un `#` dans `References/ModernThemes.json`.

## 3. Rampe → thème (`packages/tokens/src/utils`, `alias/lightColor.ts`, `alias/darkColor.ts`)

`createLightTheme(brand)` et `createDarkTheme(brand)` assemblent :

- les tokens de couleur générés par `generateColorTokens(brand)` ;
- les tokens constants (`borderRadius`, tailles et familles de police, `strokeWidths`, espacements, durées, courbes) ;
- `colorPaletteTokens` et `colorStatusTokens` (constants) ;
- les ombres `shadow2…shadow64` : `0 0 <flou> <ambient>, 0 <y> <flou> <key>`, avec des rgba constants (neutres : 0,12 / 0,14 ; marque : 0,30 / 0,25).

**Aucune couleur de marque n'est recalculée.** Chaque token de marque pointe vers une teinte fixe de la rampe ; les neutres sont des gris fixes. Le Theme Designer ne modifie que deux tokens en sombre (voir plus bas).

Côté runtime, ce niveau est celui du front : le moteur publie les 16 teintes (champ `theme` du [protocole](protocol.md)), et `frontend/react/src/theme.ts` les monte en `BrandVariants` pour le `FluentProvider` de l'app, en `createLightTheme` seulement — un thème moderne Power Apps garde son canvas clair. Le player pose les mêmes tokens (46 tokens de marque relevés, aucun écart au mapping ci-dessous, hex en majuscules pour `PowerAppsTheme` et en minuscules pour un thème personnalisé).

### Mapping brand → tokens

Les tokens non listés (neutres, statuts, palettes, ombres) ne dépendent pas de la marque.

| Token | Clair | Sombre |
|---|---|---|
| `colorBrandBackground` | 80 | **70** |
| `colorBrandBackgroundHover` | 70 | **80** |
| `colorBrandBackgroundPressed` | 40 | 40 |
| `colorBrandBackgroundSelected` | 60 | 60 |
| `colorCompoundBrandBackground` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorBrandBackgroundStatic` | 80 | 80 |
| `colorBrandBackground2` (Hover / Pressed) | 160 (150 / 130) | 20 (40 / 10) |
| `colorBrandBackground3Static` / `4Static` | 60 / 40 | 60 / 40 |
| `colorBrandBackgroundInvertedHover` / `Pressed` / `Selected` | 160 / 140 / 150 | idem |
| `colorBrandForeground1` | 80 | 100 → **110** (override designer) |
| `colorBrandForeground2` (Hover / Pressed) | 70 (60 / 30) | 110 → **120** (override designer) (130 / 160) |
| `colorBrandForegroundLink` (Hover / Pressed / Selected) | 70 (60 / 40 / 70) | 100 (110 / 90 / 100) |
| `colorCompoundBrandForeground1` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorBrandForegroundInverted` (Hover / Pressed) | 100 (110 / 100) | 80 (70 / 60) |
| `colorBrandForegroundOnLight` (Hover / Pressed / Selected) | 80 (70 / 50 / 60) | idem |
| `colorNeutralForeground2Brand` / `3Brand` : Hover, Pressed, Selected | 80, 70, 80 | 100, 90, 100 |
| `colorBrandStroke1` | 80 | 100 |
| `colorBrandStroke2` (Hover / Pressed / Contrast) | 140 (120 / 80 / 140) | 50 (50 / 30 / 50) |
| `colorCompoundBrandStroke` (Hover / Pressed) | 80 (70 / 60) | 100 (110 / 90) |
| `colorNeutralStrokeAccessibleSelected` | 80 | 100 |

**Override du Designer** (`createDarkThemeWithUpdatedMapping`) : après `createDarkTheme(brand)`, il force `colorBrandForeground1 = brand[110]` (au lieu de 100) et `colorBrandForeground2 = brand[120]` (au lieu de 110). Les thèmes sombres de Fluent seul gardent le mapping d'origine.

## 4. Overrides manuels et contrôle d'accessibilité

- `addOverride` : l'utilisateur remplace un token par une autre teinte de la rampe. La valeur est stockée dans `lightThemeOverrides` ou `darkThemeOverrides`, et le thème affiché est `{ ...createXTheme(brand), ...overrides }`. Basculer clair/sombre réapplique les overrides du mode choisi.
- Tokens modifiables (`getOverridableTokenBrandColors`) :
  - nom commençant par `color`, contenant `Brand`, sans `Palette`, `Shadow` ni `NeutralStroke` ;
  - ajout de `colorNeutralStrokeAccessibleSelected` ;
  - exclusion de `colorBrandBackgroundInverted` et `colorNeutralForegroundOnBrand`.
- La teinte actuelle de chaque token est retrouvée par **égalité du hex** avec la rampe.
- Contrôle (`getAccessibilityChecker`), sur des paires de tokens (`AccessiblePairs.ts`) :
  - **Contraste WCAG 2.1** : `(L1 + 0,05)/(L2 + 0,05)` sur la luminance relative sRGB, arrondi à 0,1, réussite si ≥ seuil. Une paire avec `transparent` ou un token absent est considérée comme réussie. Les paires dont le hex comparé est déjà testé sont ignorées (`added`).
  - **Écart de luminosité** : `(L*₂ − L*₁)/L*₁ · 100`, tronqué à 0,1, comparé au seuil (≤ si le seuil est négatif, ≥ sinon).

## 5. Export

L'export reprend le nom du thème (`themeName`, défaut `myNewTheme`), la rampe (hex en majuscules) et les overrides exprimés en `nom[teinte]` (`utils/toString.ts`). Le thème est ensuite reconstruit côté projet avec `createLightTheme` / `createDarkTheme`.

## 6. Ce que Power Apps y ajoute

Mécanismes propres à Power Apps, absents du Designer, relevés au player et portés par `BrandPalette` :

- **Couleur principale verrouillée** (`ThemePrimaryColorLocked`) : `Primary` **est** la clé, non recalée sur l'échelle de luminance de la rampe (c'est ce recalage qui assure le contraste dans le calcul de Fluent — non verrouillé, `Primary` vaut la teinte 80, ex. `#45706b` pour une clé `#3ec0c9`). Les 15 autres teintes sont la clé mélangée à noir et à blanc **canal par canal en sRGB 8 bits, par pas de 10 %**, arrondi à l'entier le plus proche : `Darker70…Darker10` = clé × 0,3…0,9, `Lighter10…Lighter80` = clé + (255 − clé) × 0,1…0,8. Torsion et dynamisme sont ignorés, et leurs entrées désactivées dans Studio. Les deux modes ne donnent pas la même rampe (15 teintes sur 16 diffèrent à clé et réglages identiques).
- **Teintes retouchées à la main** : le dialogue de Power Apps permet de modifier chaque teinte de la palette (avec « Réinitialiser » par teinte). L'archive les porte en `ColorOverrides` — 16 cases alignées sur les indices 10…160, vides sauf la teinte retouchée — appliquées **sur la rampe calculée**, verrouillée ou non, réglages extrêmes ou non.
- **Texte sur `Primary`** (`PrimaryForeground`) : noir si la luminosité YIQ `(299·R + 587·G + 114·B) / 1000` de `Primary` atteint 128, blanc sinon — sur `Primary` calculé ou verrouillé comme sur les prédéfinis. Relevé sur 17 thèmes, frontière entre `#7f7f7f` (127, blanc) et `#808080` (128, noir) ; un seuil de contraste WCAG se trompe sur `#767676`, `#777777`, `#7f7f7f`, `#00a000` et `#6a7a7f`, la luminosité HSL sur `#00e000` et `#4040ff`. Ce n'est donc pas le contrôle de contraste du Theme Designer.
- **Thèmes sans données** : `PowerAppsTheme` et les thèmes **prédéfinis du produit** n'ont dans l'archive que leur nom, ni clé ni réglages. Leurs rampes sont des tables du produit, relevées au player (`Copy(JSON(App.Theme))`) et stockées par nom (`BrandPalette.Predefined`) : `PowerAppsTheme` (la statique de Fluent, `brandWeb`), `TeamsTheme`, `SharePointTheme`, `SteelTheme`, `RedTheme`, `OrangeTheme`, `GreenTheme`, `PlatinumTheme` ; police par défaut, texte blanc. Pas un calcul : `GreenTheme` n'est pas monotone (`Darker30` plus clair que `Darker20`). Un nom inconnu prend la rampe de `PowerAppsTheme`.
- **Police** : `App.Theme.Font` rend le **texte** de la liste CSS que l'archive porte (`'Segoe UI', 'Open Sans', sans-serif`, écrit par Studio sans choix de l'utilisateur ; `PowerAppsTheme` n'a pas d'entrée et rend la liste par défaut `'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif`). La propriété `Font` des contrôles classiques est donc typée en texte, bien que le catalogue la déclare en énumération : Studio écrit la règle `App.Theme.Font` à la publication, et une famille du menu (`Font.'Open Sans'`) y entre coercée en libellé.
- **Thèmes classiques** (`References/Themes.json`, « Contrôles et thèmes modernes » désactivé) : hors de ce calcul. Ils n'ont aucun effet sur `App.Theme`, ni sur les contrôles modernes (relevé). Appliquer un thème classique fait **écrire par Studio les valeurs dans les propriétés** de chaque contrôle classique (`Fill: =RGBA(211, 66, 9, 1)`, `HoverFill: =ColorFade(…)`, `Font: =Font.'Open Sans'`…, l'écran reçoit son `Fill`), et un contrôle inséré ensuite les reçoit à l'insertion : le YAML porte déjà le thème. Le runtime n'a donc pas à lire `Themes.json`. Sous un thème moderne, au contraire, aucune propriété de style n'est écrite : le style vient des défauts du catalogue liés à `App.Theme`.

## Apps de relevé

Sept exports d'une même app (`Essai Nouvelle App`, export **hors solution** : `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`, une archive aux mêmes entrées que le `.msapr` des fixtures, sans le préfixe `msapp/`), sous `_upstream/`. Seul le thème change de l'un à l'autre ; c'est la base des verdicts ci-dessus et de la fixture `engine/tests/fixtures/apps/Themes` (testée par `ThemeTests`).

| Export | Thème actif | Ce qu'il établit |
|---|---|---|
| `themes-1-powerapps` | `PowerAppsTheme` | l'entrée sans réglage : rampe statique de Fluent |
| `themes-2-orange` | `Orange` (personnalisé, clé `#E8590C`) | la rampe calculée, torsion 0, dynamisme 0 |
| `themes-3-bleumarin` | `Bleu marin` (clé `#0B2A5B`) | idem, autre teinte HSL |
| `themes-4-classique-corail` | modernes désactivés, classique Corail | un thème classique ne change pas `App.Theme` |
| `themes-5-locked` | `Locked` (clé `#3ec0c9`, torsion 59, dynamisme −47, verrou) | le mélange par pas de 10 %, `PrimaryForeground` noir |
| `themes-6-unlocked` | `unLocked` (mêmes clé et réglages, sans verrou) | l'écart verrou / non verrou |
| `themes-7-multiples` | `powerappsred-unlocked-modified-torsion-variance` (clé `#bd3133`) | torsion 91 et dynamisme −71, une teinte retouchée, `RedTheme` (prédéfini, sans données) |

S'y ajoutent des relevés dans Studio et son aperçu (environnement « Développement ») : les rampes des huit thèmes prédéfinis, `PrimaryForeground` sur huit thèmes verrouillés de clés choisies autour du seuil (gris `#757575` à `#808080`, `#00a000`, `#00e000`, `#4040ff`, rampes testées par `ThemeTests`), une rampe calculée à clé très claire (`#ffd700`), et l'application d'un thème classique (Corail).

L'archive stocke clé, torsion, dynamisme, verrou, police et `ColorOverrides` — **pas les teintes** : le consommateur les calcule. Le thème actif est désigné par la règle `Theme` de `Src/App.pa.yaml` (`=Orange`, `='Bleu marin'`), seule entrée qui diffère entre les exports 1, 2 et 3.

## Reproduire

Le port est dans `engine/src/Typing/BrandPalette.cs` (`Ramp`, `Brand`, `Locked`, `Foreground`) avec la table d'ancrage `reference/hue-snapping.json` (`hueToSnappingPointsMap`, 360 triplets). Reprendre telles quelles `colors/` (`csswg.ts`, `geometry.ts`, `hueMap.ts`, `palettes.ts`) et `getBrandTokensFromPalette` pour obtenir la même rampe ailleurs ; appliquer ensuite le §6 pour les mécanismes Power Apps. Côté front, `frontend/react/src/theme.ts` monte les teintes en thème Fluent (§3).
