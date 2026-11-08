# Fiche thèmes — relevés et décision avant de coder

Note de travail (cadre et méthode dans l'historique de `fiche-dev.md`, supprimée une fois ses relevés intégrés). Objet : rendre le thème choisi d'une canvas app (palette, polices) et le traduire en thème Fluent pour le front. Avancement : [canvas/ROADMAP.md](canvas/ROADMAP.md) (« À combler » → Thème), état pris en charge : [canvas/docs/support.md](canvas/docs/support.md#navigation-et-app).

## Ce que le dépôt sait déjà

| | État |
|---|---|
| Typage | `App.Theme` et les thèmes modernes sont des records `{ Name, Font, Colors }` (`canvas/engine/src/Typing/Types.cs`) ; `Colors` = 16 teintes `Darker70`…`Lighter80` plus `PrimaryForeground` |
| Valeurs | **fixes pour tous les thèmes** : rampe de marque par défaut de Fluent UI, police `Segoe UI` (`Types.ThemeColors`) — rien ne vient de l'app |
| Ce que lit le `.msapr` | `References/ModernThemes.json` : uniquement des noms (`EntityName`, `ThemeName`) ; la fixture `Dataverse` n'a que `PowerAppsTheme` |
| Règle App publiée | les exports portent `Theme = PowerAppsTheme` (Category Design) dans `msapp/Controls/<id>.json` — entrée que le moteur ne lit pas (il ne lit que `Src/*.pa.yaml` et `Properties.json`) |
| Thèmes classiques | `References/Themes.json` : `CurrentTheme` et `CustomThemes[]` avec `palette` (71 entrées, valeurs en formules : `RGBA(…)`, `%Color.RESERVED%.X`, `ColorFade(…)`) et `styles` (propriété → `%Palette.X%` par type de contrôle). Flag `showclassicthemes` à false dans les fixtures ; hors scope tant que non relevé |
| Publication | `App.Theme` est un record → **non publié** (le protocole n'envoie ni records ni tables). Le front lit des valeurs déjà résolues, et les défauts du catalogue citent déjà le thème (`Image.BorderColor = App.Theme.Colors.Darker40`, polices des classiques) → changer le thème change beaucoup de valeurs publiées |
| Front | `canvas/frontend/react` rend des valeurs plates (`#rrggbbaa`, nom de police) ; aujourd'hui, rien ne consomme de thème |

## Calcul du thème Fluent UI (Theme Designer)

Comment le [Theme Designer](https://storybooks.fluentui.dev/react/?path=/docs/theme-theme-designer--docs) de Fluent UI React v9 transforme ses entrées en thème. Source : [canvas/docs/fluent-theme-calcul.md](canvas/docs/fluent-theme-calcul.md) (branche `docs/fluent-theme-calcul`), lu dans `microsoft/fluentui` (branche `master`) : `packages/react-components/theme-designer/src` et `packages/tokens/src`. Les valeurs chiffrées sont **déduites du code, pas exécutées**. C'est le Designer de Fluent, pas le player Power Apps : ce que fait le player reste à relever.

### Vue d'ensemble

```
clé #RRGGBB ─┐
torsion  ────┼─► rampe de marque (16 teintes) ─► createLightTheme / createDarkTheme ─► tokens
vibrance ────┘        brand[10…160]               (mapping fixe brand → tokens)
```

- Seules 3 entrées comptent : **couleur clé**, **hue torsion**, **vibrancy**. Le nom du thème ne sert qu'à l'export.
- Tout ce qui n'est pas « marque » (neutres, statuts, palette, ombres, espacements, polices…) est **constant** et ne dépend pas des entrées.

### 1. Entrées (`Sidebar/Form.tsx`, `Context/ThemeDesignerContext.tsx`)

| Entrée | UI | Valeur transmise au calcul |
|---|---|---|
| Couleur clé | hex saisi (non-hex filtré) ; défaut `#0F6CBD` | `padEnd(7, '0')` (`#0F6` → `#0F60000`) |
| Hue torsion | slider −50…50 (entier), défaut 0 | `valeur / 100` → −0,5…0,5 (° de teinte par unité de L*) |
| Vibrancy | slider −50…50 (entier), défaut 0 | `valeur / 100` → −0,5…0,5 |

- Anti-rebond de 20 ms, puis action `updateThemeWithCustomerAttributes`.
- Elle recalcule la rampe et le thème (clair ou sombre selon `isDark`) et **efface tous les overrides** de tokens.
- `vibrancy` alimente **les deux** points de contrôle : `darkCp = lightCp = vibrancy`. Ce n'est pas un décalage par rapport aux défauts de `getBrandTokensFromPalette` (`2/3` et `1/3`) : à 0, les deux valent 0.
- Le premier rendu utilise la rampe statique `brandWeb` ; l'effet du formulaire la remplace dès le montage par la rampe calculée (key `#0F6CBD`, 0, 0).

### 2. Rampe de marque (`utils/getBrandTokensFromPalette.ts`, `colors/palettes.ts`)

`getBrandTokensFromPalette(keyColor, { hueTorsion, darkCp, lightCp })` appelle `hexColorsFromPalette(keyColor, palette, 16, 1)` : 16 teintes, `linearity = 1`, `curveDepth = 24`. Les clés du résultat vont de `10` à `160` par pas de 10 (teinte *i* → `(i+1)*10`).

#### 2.1 Espace de calcul

CIE **Lab D50** (`colors/csswg.ts`, port des fonctions CSS Color 4). `hex_to_LCH` fait : hex → sRGB 0–1 → XYZ D65 → D50 → Lab → LCH. La clé devient `[L, C, h]`.

#### 2.2 Courbe (`curvePathFromPalette`)

Deux Béziers quadratiques raccordés à la clé, dans l'espace Lab `(L, a, b)`, avec `(l, a, b) = LCH_to_Lab(clé)` :

| Courbe | P0 | P1 (contrôle) | P2 |
|---|---|---|---|
| Sombre | noir `(0, 0, 0)` | `(l·(1 − darkCp), a, b)` | clé |
| Claire | clé | `(l + (100 − l)·lightCp, a, b)` | blanc `(100, 0, 0)` |

- `darkCp` et `lightCp` sont donc la fraction de L parcourue vers les extrêmes.
- Plus ils sont grands, plus la chroma est conservée près de la clé avant de s'éteindre vers noir/blanc. Plus ils sont petits, plus la chroma décroît linéairement.
- La courbe porte aussi `torsion = hueTorsion` et `torsionT0 = l` (la L* de la clé).

#### 2.3 Échantillonnage de la courbe (`colors/geometry.ts`, `paletteShadesFromCurve`)

1. Divisions par courbe : `ceil(24 · (1 + |torsion || 1|) / 2)`. Avec torsion 0 le `|| 1` s'applique, d'où 24. Avec 0,5 : 18.
2. Points régulièrement espacés en *t* de chaque Bézier (formule quadratique standard), doublons consécutifs supprimés (le point clé n'apparaît qu'une fois).
3. **Hélice** (`getPointOnHelix`) : chaque point Lab → LCH, puis `h += torsion · (L − torsionT0)`, puis retour en Lab.
   - La teinte pivote donc autour de la clé (décalage nul à `L = L_clé`).
   - Le sens est inversé entre les teintes plus sombres et plus claires.
   - Torsion 0 : aucune rotation.

#### 2.4 Lightness cible de chaque teinte (`colors/hueMap.ts`)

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

#### 2.5 Couleur de chaque teinte

Pour chaque L* cible `l` :

1. Parcours des points de la courbe, avec avance de l'indice tant que `l > points[c+1].L`.
   - Les L* des points doivent donc croître avec l'indice.
   - Voir « Limites » pour les vibrances négatives.
2. Interpolation **linéaire en Lab** `(L, a, b)` entre les deux points encadrants.
3. `snap_into_gamut` : si le point est hors sRGB, la **chroma est réduite par dichotomie** (L et h fixes, tolérance 0,0001) jusqu'à la frontière du gamut.
4. `Lab_to_hex` : Lab → sRGB, par canal `floor(x · 256)` borné à 0…255.

#### 2.6 Limites (déduites, non testées)

- Vibrance **négative** : `darkCp < 0` place le contrôle sombre au-dessus de la L* de la clé, `lightCp < 0` place le contrôle clair en dessous. La L* du Bézier n'est alors plus monotone.
  - Le parcours `while (l > points[c+1].L) c++` suppose des L* croissantes.
  - Il risque de mal encadrer ou de sortir du tableau.
- Teinte HSL 360 : `Math.round` peut renvoyer 360 pour une clé quasi rouge pur. La table n'a que 360 entrées (0–359), donc l'accès renverrait `undefined`.
- `hexToHue` lit les 6 premiers hex : une clé sans `#` est mal découpée.

### 3. Rampe → thème (`packages/tokens/src/utils`, `alias/lightColor.ts`, `alias/darkColor.ts`)

`createLightTheme(brand)` et `createDarkTheme(brand)` assemblent :

- les tokens de couleur générés par `generateColorTokens(brand)` ;
- les tokens constants (`borderRadius`, tailles et familles de police, `strokeWidths`, espacements, durées, courbes) ;
- `colorPaletteTokens` et `colorStatusTokens` (constants) ;
- les ombres `shadow2…shadow64` : `0 0 <flou> <ambient>, 0 <y> <flou> <key>`, avec des rgba constants (neutres : 0,12 / 0,14 ; marque : 0,30 / 0,25).

**Aucune couleur de marque n'est recalculée.** Chaque token de marque pointe vers une teinte fixe de la rampe ; les neutres sont des gris fixes. Le Theme Designer ne modifie que deux tokens en sombre (voir plus bas).

#### Mapping brand → tokens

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

### 4. Overrides manuels et contrôle d'accessibilité

- `addOverride` : l'utilisateur remplace un token par une autre teinte de la rampe. La valeur est stockée dans `lightThemeOverrides` ou `darkThemeOverrides`, et le thème affiché est `{ ...createXTheme(brand), ...overrides }`. Basculer clair/sombre réapplique les overrides du mode choisi.
- Tokens modifiables (`getOverridableTokenBrandColors`) :
  - nom commençant par `color`, contenant `Brand`, sans `Palette`, `Shadow` ni `NeutralStroke` ;
  - ajout de `colorNeutralStrokeAccessibleSelected` ;
  - exclusion de `colorBrandBackgroundInverted` et `colorNeutralForegroundOnBrand`.
- La teinte actuelle de chaque token est retrouvée par **égalité du hex** avec la rampe.
- Contrôle (`getAccessibilityChecker`), sur des paires de tokens (`AccessiblePairs.ts`, non détaillé ici) :
  - **Contraste WCAG 2.1** : `(L1 + 0,05)/(L2 + 0,05)` sur la luminance relative sRGB, arrondi à 0,1, réussite si ≥ seuil. Une paire avec `transparent` ou un token absent est considérée comme réussie. Les paires dont le hex comparé est déjà testé sont ignorées (`added`).
  - **Écart de luminosité** : `(L*₂ − L*₁)/L*₁ · 100`, tronqué à 0,1, comparé au seuil (≤ si le seuil est négatif, ≥ sinon).

### 5. Export

L'export reprend le nom du thème (`themeName`, défaut `myNewTheme`), la rampe (hex en majuscules) et les overrides exprimés en `nom[teinte]` (`utils/toString.ts`). Le thème est ensuite reconstruit côté projet avec `createLightTheme` / `createDarkTheme`.

### Reproduire en dehors du Designer

Pour obtenir la même rampe, reprendre telles quelles `colors/` (`csswg.ts`, `geometry.ts`, `hueMap.ts`, `palettes.ts`) et `getBrandTokensFromPalette`. Appeler ensuite `createLightTheme` / `createDarkTheme` de `@fluentui/react-components`, puis appliquer l'override sombre du §3.

## Ce qu'il reste à établir

Le calcul Fluent ci-dessus remplace le relevé de l'algorithme de génération de la rampe. Ne restent que le lien avec Power Apps et ce que le player en fait. Deux sections : ce qui se relève dans Studio / le player, puis ce qui se vérifie dans le `.msapr`, l'archive et les fichiers de l'app (dont les relevés Studio ci-dessus servent d'entrée).

### Relevés Studio et player

App `Essai Nouvelle App` (thèmes modernes actifs), relevés du 08/11/2026. `App.Theme` expose `Name`, `Font` (chaîne CSS) et `Colors` (15 teintes + `Primary` + `PrimaryForeground`).

| # | Résultat |
|---|---|
| S1 | Dialogue « Créer un thème personnalisé » : nom, police (`Segoe UI` par défaut), couleur clé (hex/RGB, option « Verrouiller couleur principale »), **torsion** et **dynamisme** (−50…50, comme le Designer), palette générée de 16 teintes, aperçu des contrôles. Pas de choix clair/sombre |
| S2 | Les teintes sont nommées `Darker70`…`Darker10` = `brand` 10…70, `Primary` = `brand` 80, `Lighter10`…`Lighter80` = `brand` 90…160. `Primary` n'est pas la clé saisie (`#E8590C` → `#a84310`). Comparaison à la rampe calculée du §2 : **à faire** (A6) |
| S3 | `PowerAppsTheme` identique dans Studio et dans le player publié : égal à la rampe `brandWeb`, `Primary = #0f6cbd`. `Font` = `'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif` (et non `Segoe UI` seul). À comparer à la rampe fixe de `Types.ThemeColors` |
| S4 | Pas de thème clair/sombre natif : sans objet |
| S5 | Le player pose ~436 variables Fluent v9 (`--color*`, `--shadow*`, `--font*`, `--spacing*`…) sur un `FluentProvider`, dans l'iframe `runtime-app.powerplatform.com`. Le mapping clair du §3 est confirmé sur les 46 tokens de marque relevés (`PowerAppsTheme`, mode clair) : aucun écart. Même relevé pour Orange : les 46 tokens suivent le même mapping, appliqué à la rampe de l'app (colorBrandBackground = Primary = #a84310) : le player pose la rampe de 16 teintes telle quelle, sans recalcul. Seule différence de forme : hex en majuscules pour PowerAppsTheme, en minuscules pour un thème personnalisé |
| S6 | Chaque teinte de la palette est modifiable (hex/RGB, « Réinitialiser » par teinte) ; une description de rôle s'affiche par teinte. Équivalent du `addOverride` du Designer, mais sur les 16 teintes, pas sur les tokens |
| S7 | Pas de réglage `showclassicthemes` : les thèmes classiques (Bleu tendre, Bleu, Clair, Corail, Rouge, Acier, Dune, Lavande, Marron foncé) reviennent dans le menu Thème de la barre quand « Contrôles et thèmes modernes » (Paramètres → Mises à jour) est désactivé, après rechargement de Studio. Choisir Corail ne change pas `App.Theme` : la règle App reste `Theme = 'Bleu marin'` (nom du thème moderne, entre apostrophes) et `App.Theme.*` garde les valeurs du thème moderne. Pas de correspondance classique → `App.Theme` à établir ; A4 compare la palette de `Themes.json` à l'export 4 |

Valeurs relevées (`Darker70` → `Darker10`, puis `Lighter10` → `Lighter80`) :

| | Power Apps | Orange (clé `#E8590C`) | Bleu marin (clé `#0B2A5B`) |
|---|---|---|---|
| `Primary` | `#0f6cbd` | `#a84310` | `#57628a` |
| `PrimaryForeground` | `#ffffff` | `#ffffff` | `#ffffff` |
| `Darker70` → `Darker10` | `#061724` `#082338` `#0a2e4a` `#0c3b5e` `#0e4775` `#0f548c` `#115ea3` | `#060200` `#241307` `#3c1d0c` `#50240f` `#652c10` `#7b3411` `#913b11` | `#020207` `#0f162a` `#0e244d` `#173060` `#293c6a` `#394875` `#48557f` |
| `Lighter10` → `Lighter80` | `#2886de` `#479ef5` `#62abf5` `#77b7f7` `#96c6fa` `#b4d6fa` `#cfe4fa` `#ebf3fc` | `#bf4b0f` `#d7530e` `#eb6019` `#f2773b` `#f88d58` `#fda275` `#ffb794` `#ffccb4` | `#677094` `#767d9f` `#858caa` `#959ab5` `#a4a9c0` `#b4b8cb` `#c4c7d6` `#d4d6e1` |
| `Font` | liste CSS ci-dessus | `'Segoe UI', 'Open Sans', sans-serif` | idem |

Les valeurs de Bleu marin viennent d'un zoom de capture, `Darker50` (`#0e244d`) est à confirmer. Torsion et dynamisme valent 0 pour les deux thèmes personnalisés.

Méthode : un libellé dont `Text` évalue `JSON(App.Theme.Colors.<teinte>)` (locale française : séparateur `;`), lu sur le canevas ou dans l'info-bulle de la barre de formule.

### Vérifs dans le `.msapr`, l'archive et les fichiers de l'app

À faire après les relevés Studio : chacun publie une app dont on lit l'archive.

Exports de l'app `Essai Nouvelle App` (même app, seul le thème choisi change ; `Screen8` est l'écran de démarrage ; `Bleu marin` et `Orange` existent dans les trois) :

| Export | Thème actif |
|---|---|
| `themes-1-powerapps` | `PowerAppsTheme` |
| `themes-2-orange` | `Orange` (personnalisé) |
| `themes-3-bleumarin` | `Bleu marin` (personnalisé) |
| 	hemes-4-classique-corail | modernes désactivés, thème classique Corail, App.Theme = Bleu marin |

Réserve : Studio a appliqué le thème moderne aux contrôles classiques de l'app entre les exports 1 et 2 (message « Le thème moderne a été appliqué aux contrôles classiques ») : des couleurs de contrôles classiques peuvent différer sans lien avec A5.

| # | Question | Méthode |
|---|---|---|
| A1 (ex-T1) | Où vit la palette d'un thème moderne dans l'archive ? (`ModernThemes.json` ne donne que le nom : entrée plus riche quand un thème personnalisé existe, règle du contrôle App, `Themes/<id>.json`, autre ?) | Après S1 : publier, `pp pull`, lister les entrées du `.msapr` et diff avant/après le passage en thèmes modernes |
| A2 (ex-T3) | Comment l'app désigne le thème choisi : seulement la règle `App.Theme`, ou aussi un nom (`ThemeName`) ? Que change un thème dans les sources YAML ? | Changer le thème dans Studio, publier, diff `Src/App.pa.yaml` et `msapp/Controls/1.json` |
| A3 | L'archive stocke-t-elle la clé / la torsion / la vibrancy (S1) ou directement les 16 teintes ? Clair **et** sombre, ou un seul mode ? Overrides de tokens (S6) ? | Diff des `.msapr` des thèmes `Bleu marin` et `Orange`, en clair puis en sombre |
| A4 (ex-T5, côté archive) | La `palette` de `Themes.json` correspond-elle aux valeurs `App.Theme.*` relevées en S7 ? | Comparer les 71 entrées de la palette au relevé du player |
| A5 (ex-T6) | Un thème moderne applique-t-il des valeurs par contrôle (le pendant des `styles` classiques), et où sont-elles écrites ? | Deux apps identiques, deux thèmes modernes, diff des `msapp/Controls/*.json` |
| A6 | Le calcul Fluent déduit du code est-il exact ? Rampe, mapping clair/sombre, limites (vibrance négative, teinte HSL 360, clé sans `#`) | Exécuter `getBrandTokensFromPalette` et `createLightTheme` / `createDarkTheme` sur les clés des apps de test ; comparer aux valeurs de S2/S3 et à l'archive (A3) |

## Décision de protocole — à valider avant de coder

`App.Theme` est un record, non publié. Publier le thème choisi prendrait l'une de ces formes :

- **A. un champ `theme` dans le message de démarrage**, comme `app` pour le layout : objet plat `{ name, font, colors: { darker70 … lighter80, primaryForeground } }`, envoyé une fois. Avantage : le front peut monter tout de suite son thème Fluent (la rampe de 16 teintes suffit à `createLightTheme` / `createDarkTheme`, le reste est constant) ; coût : un champ de protocole de plus, et un front qui applique globalement ce que le moteur applique déjà contrôle par contrôle.
- **B. rien de nouveau sur le fil** : le moteur évalue les formules par défaut du catalogue qui citent `App.Theme.*` et publie les valeurs plates par contrôle ; le thème ne sert au front que s'il veut habiller Fluent avant. Avantage : contrat inchangé, cohérent avec « le front projette ce que le moteur publie » ; coût : le front ne voit pas le thème comme un tout.

Recommandation : **B**, et consacrer le travail à la source des valeurs — `Types.ThemeValue` ne doit plus inventer la rampe mais lire celle de l'app (A1–A3), éventuellement la calculer selon le §2 si l'archive ne porte que la clé. A seulement si le front veut un thème Fluent complet dès le démarrage.

Dans les deux cas : la palette vient du `.msapr` de l'app ou de la doc Microsoft, jamais d'une déduction ; ce qui manque reste ici et dans la ROADMAP.

## Fixture à préparer (après S1–S3 et A1–A3)

`canvas/engine/tests/fixtures/apps/Themes` : app avec `fluentv9controlspreview` vrai, deux thèmes modernes dont un nommé, un écran qui affiche `App.Theme.Name`, `App.Theme.Font`, `App.Theme.Colors.Primary`, et son `.msapr` avec la vraie `References/ModernThemes.json` relevée. Tests : `LoaderTests` (thèmes lus), `RecalcTests` (une formule qui lit le thème), `DevSessionTests` (message de démarrage si la forme A est retenue).
