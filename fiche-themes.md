# Fiche thèmes — relevés et décision avant de coder

Note de travail (cadre et méthode dans l'historique de `fiche-dev.md`, supprimée une fois ses relevés intégrés). Objet : rendre le thème choisi d'une canvas app (palette, polices) et le traduire en thème Fluent pour le front. Avancement : [canvas/ROADMAP.md](canvas/ROADMAP.md) (« À combler » → Thème), état pris en charge : [canvas/docs/support.md](canvas/docs/support.md#navigation-et-app).

## Ce que le dépôt sait déjà

| | État |
|---|---|
| Typage | `App.Theme` et les thèmes modernes sont des records `{ Name, Font, Colors }` (`canvas/engine/src/Typing/Types.cs`) ; `Colors` = 16 teintes `Darker70`…`Lighter80` plus `PrimaryForeground` |
| Valeurs | **celles de l'app** : rampe de marque calculée depuis la clé du thème (`canvas/engine/src/Typing/BrandPalette.cs`), `PowerAppsTheme` garde la rampe statique de Fluent UI |
| Ce que lit le `.msapr` | `References/ModernThemes.json` : nom (`EntityName`, `ThemeName`) et, pour un thème personnalisé, `BasePaletteColor`, `HueTorsion`, `Vibrancy`, `ThemePrimaryColorLocked`, `Font` ; la fixture `Dataverse` n'a que `PowerAppsTheme` |
| Règle App publiée | les exports portent `Theme = PowerAppsTheme` (Category Design) dans `msapp/Controls/<id>.json` — entrée que le moteur ne lit pas (il ne lit que `Src/*.pa.yaml` et `Properties.json`) ; la règle est aussi dans `Src/App.pa.yaml` (`Theme: =Orange`), et c'est par là que le moteur connaît le thème actif |
| Thèmes classiques | `References/Themes.json` : `CurrentTheme` et `CustomThemes[]` avec `palette` (71 entrées, valeurs en formules : `RGBA(…)`, `%Color.RESERVED%.X`, `ColorFade(…)`) et `styles` (propriété → `%Palette.X%` par type de contrôle). Flag `showclassicthemes` à false dans les fixtures ; hors scope tant que non relevé |
| Publication | `App.Theme` est un record → **non publié** (le protocole n'envoie ni records ni tables). Le front lit des valeurs déjà résolues, et les défauts du catalogue citent déjà le thème (`Image.BorderColor = App.Theme.Colors.Darker40`, polices des classiques) → changer le thème change beaucoup de valeurs publiées |
| Front | `canvas/frontend/react` rend des valeurs plates (`#rrggbbaa`, nom de police) ; aujourd'hui, rien ne consomme de thème |

## Calcul du thème Fluent UI (Theme Designer)

Comment le [Theme Designer](https://storybooks.fluentui.dev/react/?path=/docs/theme-theme-designer--docs) de Fluent UI React v9 transforme ses entrées en thème. Source : [canvas/docs/fluent-theme-calcul.md](canvas/docs/fluent-theme-calcul.md) (branche `docs/fluent-theme-calcul`), lu dans `microsoft/fluentui` (branche `master`) : `packages/react-components/theme-designer/src` et `packages/tokens/src`. Les valeurs chiffrées ont d'abord été **déduites du code, puis exécutées** : le player rend ces valeurs à l'identique (A6), aux mécanismes propres à Studio près (verrou de la couleur principale, texte sur `Primary`, police), relevés plus bas.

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

#### 2.6 Limites — tranché au relevé

- Vibrance **négative** : `darkCp < 0` place le contrôle sombre au-dessus de la L* de la clé, `lightCp < 0` place le contrôle clair en dessous. La L* du Bézier n'est alors plus monotone, et le parcours `while (l > points[c+1].L) c++` encadre mal. **Le player rend ces valeurs tordues** (thème `unLocked`, vibrance −47 : marche visible entre 140 et 150, `#69ced8` → `#a8d5dc`, relevée à l'identique) → la parité demande de les reproduire, pas de les corriger. Le port s'arrête au dernier point là où Fluent sortirait du tableau (une exception), sans autre divergence.
- Teinte HSL 360 : `Math.round` peut renvoyer 360 pour une clé quasi rouge pur, la table n'a que 360 entrées (0–359) → Fluent retournerait `undefined`. Le port borne à 359 : rien à reproduire, aucun thème relevé dans ce cas.
- `hexToHue` lit les hex à des offsets fixes depuis le `#` : une clé sans `#` est mal découpée, chez Fluent comme dans le port (l'archive écrit toujours un `#`).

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

Fait côté moteur : `canvas/engine/src/Typing/BrandPalette.cs` porte le calcul (`colors/` et `getBrandTokensFromPalette`, table d'ancrage embarquée dans `canvas/reference/hue-snapping.json`) et rend les 16 teintes, vérifiées au player. Les tokens Fluent (`createLightTheme` / `createDarkTheme` et l'override sombre du §3) restent à monter côté front s'il habille son `FluentProvider` avec le thème de l'app — la rampe lui suffirait, le reste est constant.

## Ce qu'il reste à établir

Le calcul Fluent ci-dessus est confirmé au player, teinte par teinte (A6). Les verdicts archive par archive sont dans « Vérifs » plus bas, les mécanismes propres à Studio (verrou de la couleur principale, texte sur `Primary`) sous ce paragraphe, et les restes dans « Ce qui reste à relever » à la fin.

### Relevés Studio et player

App `Essai Nouvelle App` (thèmes modernes actifs), relevés du 08/11/2026. `App.Theme` expose `Name`, `Font` (chaîne CSS) et `Colors` (15 teintes + `Primary` + `PrimaryForeground`).

| # | Résultat |
|---|---|
| S1 | Dialogue « Créer un thème personnalisé » : nom, police (`Segoe UI` par défaut), couleur clé (hex/RGB, option « Verrouiller couleur principale »), **torsion** et **dynamisme** (−100…100, là où les curseurs du Designer de Fluent s'arrêtent à ±50), palette générée de 16 teintes, aperçu des contrôles. Pas de choix clair/sombre |
| S2 | Les teintes sont nommées `Darker70`…`Darker10` = `brand` 10…70, `Primary` = `brand` 80, `Lighter10`…`Lighter80` = `brand` 90…160. `Primary` n'est pas la clé saisie (`#E8590C` → `#a84310`). Comparaison à la rampe calculée du §2 : **faite**, identique teinte par teinte (A6) |
| S3 | `PowerAppsTheme` identique dans Studio et dans le player publié : égal à la rampe `brandWeb`, `Primary = #0f6cbd`. `Font` = `'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif` (et non `Segoe UI` seul). C'est la chaîne que le moteur met en défaut du record (`Typing.Types.DefaultFont`, `PowerAppsTheme` n'ayant aucune entrée dans l'archive) |
| S4 | Pas de thème clair/sombre natif : sans objet |
| S5 | Le player pose ~436 variables Fluent v9 (`--color*`, `--shadow*`, `--font*`, `--spacing*`…) sur un `FluentProvider`, dans l'iframe `runtime-app.powerplatform.com`. Le mapping clair du §3 est confirmé sur les 46 tokens de marque relevés (`PowerAppsTheme`, mode clair) : aucun écart. Même relevé pour Orange : les 46 tokens suivent le même mapping, appliqué à la rampe de l'app (colorBrandBackground = Primary = #a84310) : le player pose la rampe de 16 teintes telle quelle, sans recalcul. Seule différence de forme : hex en majuscules pour PowerAppsTheme, en minuscules pour un thème personnalisé |
| S6 | Chaque teinte de la palette est modifiable (hex/RGB, « Réinitialiser » par teinte) ; une description de rôle s'affiche par teinte. Équivalent du `addOverride` du Designer, mais sur les 16 teintes, pas sur les tokens. **Forme d'archive relevée** (export 7) : `ColorOverrides`, tableau de 16 cases alignées sur les indices 10…160, vide sauf la teinte retouchée (`"#1b55d1"` à l'indice 9 = 100 = `Lighter20`) |
| S7 | Pas de réglage `showclassicthemes` : les thèmes classiques (Bleu tendre, Bleu, Clair, Corail, Rouge, Acier, Dune, Lavande, Marron foncé) reviennent dans le menu Thème de la barre quand « Contrôles et thèmes modernes » (Paramètres → Mises à jour) est désactivé, après rechargement de Studio. Choisir Corail ne change pas `App.Theme` : la règle App reste `Theme = 'Bleu marin'` (nom du thème moderne, entre apostrophes) et `App.Theme.*` garde les valeurs du thème moderne. Pas de correspondance classique → `App.Theme` à établir (A4) |

Valeurs relevées (`Darker70` → `Darker10`, puis `Lighter10` → `Lighter80`) :

| | Power Apps | Orange (clé `#E8590C`) | Bleu marin (clé `#0B2A5B`) |
|---|---|---|---|
| `Primary` | `#0f6cbd` | `#a84310` | `#57628a` |
| `PrimaryForeground` | `#ffffff` | `#ffffff` | `#ffffff` |
| `Darker70` → `Darker10` | `#061724` `#082338` `#0a2e4a` `#0c3b5e` `#0e4775` `#0f548c` `#115ea3` | `#060200` `#241307` `#3c1d0c` `#50240f` `#652c10` `#7b3411` `#913b11` | `#020207` `#0f162a` `#0e244d` `#173060` `#293c6a` `#394875` `#48557f` |
| `Lighter10` → `Lighter80` | `#2886de` `#479ef5` `#62abf5` `#77b7f7` `#96c6fa` `#b4d6fa` `#cfe4fa` `#ebf3fc` | `#bf4b0f` `#d7530e` `#eb6019` `#f2773b` `#f88d58` `#fda275` `#ffb794` `#ffccb4` | `#677094` `#767d9f` `#858caa` `#959ab5` `#a4a9c0` `#b4b8cb` `#c4c7d6` `#d4d6e1` |
| `Font` | liste CSS ci-dessus | `'Segoe UI', 'Open Sans', sans-serif` | idem |

Les valeurs de Bleu marin venaient d'un zoom de capture : confirmées, le calcul du §2 les donne à l'identique. Torsion et dynamisme valent 0 pour les deux thèmes personnalisés (d'où les exports 5 et 6, § Vérifs).

Méthode : un libellé dont `Text` évalue `JSON(App.Theme.Colors.<teinte>)` (locale française : séparateur `;`), lu sur le canevas ou dans l'info-bulle de la barre de formule.

### Vérifs dans le `.msapr`, l'archive et les fichiers de l'app — verdicts

Exports de l'app `Essai Nouvelle App` (même app, seul le thème change ; `Screen8` écran de démarrage). Sous `_upstream/`, en export **hors solution** : `manifest.json` + `Microsoft.PowerApps/apps/<id>/<guid>-document.msapp`, une archive aux mêmes entrées que le `.msapr` des fixtures, sans le préfixe `msapp/`, avec `Src/` dedans au lieu du disque — le moteur ne l'accepte pas encore (ROADMAP, « Export d'app hors solution »), les fixtures sont extraites à la main :

| Export | Thème actif | Ce qu'il apporte |
|---|---|---|
| `themes-1-powerapps` | `PowerAppsTheme` | l'entrée sans réglage |
| `themes-2-orange` | `Orange` (personnalisé) | une clé, torsion 0, dynamisme 0 |
| `themes-3-bleumarin` | `Bleu marin` (personnalisé) | idem, autre teinte HSL |
| `themes-4-classique-corail` | modernes désactivés, classique Corail, `App.Theme` = Bleu marin | `Themes.json` → `CurrentTheme: coralTheme`, règle App inchangée (S7) |
| `themes-5-locked` | `Locked` | clé `#3ec0c9`, torsion 59, dynamisme −47, `ThemePrimaryColorLocked: true` |
| `themes-6-unlocked` | `unLocked` | mêmes clé et réglages, verrou à false |
| `themes-7-multiples` | `powerappsred-unlocked-modified-torsion-variance` | une clé `#bd3133` en quatre thèmes (verrou ou pas, 0/0 et 91/−71), une teinte retouchée partout, `RedTheme` (prédéfini, sans données) |

| # | Verdict |
|---|---|
| A1 | **Tranché** : la palette ne vit nulle part. `References/ModernThemes.json` porte l'entrée du thème personnalisé — `BasePaletteColor`, `HueTorsion`, `Vibrancy`, `ThemePrimaryColorLocked`, `Font` — mais pas les teintes : le consommateur les calcule. Rien d'autre (pas de `Themes/<id>.json`, aucun hex dans les contrôles publiés) |
| A2 | **Tranché** : le thème actif est désigné par la règle `Theme` de `Src/App.pa.yaml` (`=Orange`, `='Bleu marin'`), nom d'un global typé en thème ; c'est la seule entrée qui change entre les exports 1, 2 et 3 (leurs `ModernThemes.json` sont identiques) |
| A3 | **Tranché** : l'archive stocke clé, torsion, dynamisme, verrou et police, pas les teintes. Un seul mode (pas de pair clair/sombre, S4). Les teintes retouchées à la main (S6) sont portées par `ColorOverrides` (export 7) : 16 cases alignées sur les indices, vide sauf la modifiée |
| A4 | **Tranché (non)** : aucune correspondance à établir, S7 l'a déjà montré. La `palette` classique (71 entrées en formules : `RGBA(…)`, `%Color.RESERVED%.X`, `ColorFade(…)`) nourrit les `styles` des contrôles classiques par `%Palette.X%`, elle ne passe pas par `App.Theme`. Les thèmes classiques restent hors scope : tout est dans l'archive, mais il faudrait évaluer ces formules |
| A5 | **Tranché (non)** : entre les exports 2 et 3 (mêmes écrans, seul le thème change), seuls `Src/App.pa.yaml` et `msapp/Controls/1.json` diffèrent, et uniquement la règle App `Theme` (`"Orange"` contre `"'Bleu marin'"`). **Aucun hex dans les 9 contrôles publiés des six exports** (les règles `Font`, elles, sont bien écrites contrôle par contrôle : `App.Theme.Font` avec les modernes, `Font.'Open Sans'` avec les classiques — voir « Police ») : un thème moderne n'applique pas de valeurs par contrôle dans l'archive, c'est le runtime qui les calcule (le chemin de la décision B) |
| A6 | **Tranché** : `getBrandTokensFromPalette` exécuté sur les sources de `_upstream/fluentui` (le paquet `@fluentui/theme-designer` est `private`, non publié) rend **exactement** les valeurs relevées — 16/16 pour Orange, Bleu marin et `unLocked` (torsion 59, dynamisme −47), marche entre 140 et 150 comprise, que le player montre aussi. Le mapping clair du §3 est confirmé par S5. Restait le verrou, propre à Studio : mécanisme retrouvé ci-dessous |

#### Couleur principale verrouillée (`ThemePrimaryColorLocked`)

Le Designer de Fluent ne connaît pas ce verrou. Relevé sur `Locked` : `Primary` **est** la clé, et les autres teintes sont la clé mélangée à noir et à blanc **canal par canal en sRGB 8 bits, par pas de 10 %**, arrondi à l'entier le plus proche — `Darker70…Darker10` = clé × 0,3…0,9, `Lighter10…Lighter80` = clé + (255 − clé) × 0,1…0,8. Les 15 valeurs tombent à l'unité près. Torsion et dynamisme sont ignorés : leurs entrées sont désactivées dans Studio et la rampe ne tourne pas (teinte Lab constante à ±1°).

Sans verrou, même clé et mêmes réglages (`unLocked`) : `Primary` = teinte 80 de la rampe de Fluent (`#45706b`), la clé recalée sur l'échelle de luminance de la rampe. L'« ajustement pour le contraste » cherché est cet ancrage, pas une opération séparée sur la clé.

**Verrouillé et non verrouillé ne donnent pas la même rampe** (vérifié sur une paire à la même clé `#bd3133`, réglages identiques : `Primary` `#bd3133` contre `#b53031`, 15 teintes différentes sur 16). Le modèle du mélange par pas de 10 % tient sur cette seconde clé, et les overrides s'appliquent de la même façon verrouillé ou non — la case retouchée (`#1b55d1`) remplace la teinte calculée dans les deux cas.

#### Étendue des réglages

`HueTorsion` et `Vibrancy` valent des entiers de −100 à 100 dans le dialogue de Power Apps (l'export 7 en porte 91 et −71), alors que les curseurs du Designer de Fluent s'arrêtent à ±50. Le reste du calcul est le même : la valeur divisée par 100, aux deux points de contrôle pour le dynamisme. Relevé : 15 teintes sur 16 à l'identique à ces réglages extrêmes, la 16ᵉ étant la retouche manuelle. Le port ne borne donc rien.

#### `PrimaryForeground`

Le texte sur `Primary` est blanc ou noir selon celui des deux qui contraste le plus (rapport WCAG 2.1 sur la luminance relative sRGB ; seuil équivalent à une luminance de 0,179) : `#000000` sur `#3ec0c9` (Locked), `#ffffff` sur `#0f6cbd`, `#a84310`, `#57628a`, `#45706b`. Cinq relevés, aucun contre-exemple ; un seul cas clair, à retenter à l'occasion.

#### Police (`Font`)

Relevé : `App.Theme.Font` rend le **texte** de la liste CSS de l'archive — `'Segoe UI', 'Open Sans', sans-serif'` pour les quatre thèmes personnalisés (l'utilisateur n'a rien choisi ni tapé, c'est le défaut écrit par Studio ; `PowerAppsTheme` n'a pas d'entrée et rend la chaîne par défaut de S3). `Label1.Font` d'un Label classique auquel on ne touche pas rend **rien** dans Studio.

Les archives publiées tranchent le reste : la règle `Font` des contrôles classiques y est écrite avec `InvariantScript: "App.Theme.Font"` (Controls/15.json des exports 1, 2, 3, 5, 6). Le catalogue déclare donc `Font` en énumération (les familles du menu) mais la valeur que Studio y met est la liste CSS du thème : le moteur type `Font` en **texte** (`Types.Property`), ce qui accepte aussi une famille du menu — une valeur d'énumération (`Font.'Open Sans'`) y entre coercée en libellé (`Runtime.Coerce`). Le front reçoit une famille CSS applicable telle quelle, sans avoir à connaître les énumérés.

Divergence assumée : un contrôle classique sans règle posée publie le défaut (la liste du thème), là où Studio affiche une case vide. C'est ce que le player applique, et c'est ce dont le front a besoin.

Prendre le contre-pied (garder `Font` en énumération et n'y mettre que des membres du menu) obligeait à inventer quelle famille de la chaîne est « la » police : la chaîne commence par `Segoe UI` même quand le thème vise Open Sans.

Le pendant classique (export 4, thèmes modernes désactivés) : la même règle est écrite cette fois en `Font.'Open Sans'` — le `%Font.RESERVED%.'Open Sans'` des `styles` de `References/Themes.json`, matérialisé contrôle par contrôle au publié. Un thème classique applique donc bien des valeurs par contrôle, un thème moderne non (A5).

## Décision de protocole — **B retenue, et implémentée**

`App.Theme` n'est pas publié. Le moteur évalue les formules par défaut du catalogue qui citent le thème (193 occurrences dans `reference/controls.json` : `Rectangle.Fill = App.Theme.Colors.Primary`, `Classic/Button Color = …PrimaryForeground`, `Image.BorderColor = …Darker40`, `Font = App.Theme.Font`) et publie des valeurs plates par contrôle : changer le thème change les valeurs, pas le contrat. Le front projette et garde sa rampe de chrome (`frontend/react/src/theme.ts`).

Reste ouvert, si un jour le front habille son `FluentProvider` avec le thème de l'app : la rampe doit passer sur le fil (16 teintes dans le message de démarrage). Le recalculer côté front n'est pas propre : `@fluentui/theme-designer` n'est pas publié, il faudrait vendoriser le port en TS et le maintenir à double.

## Fixture — **faite**

`canvas/engine/tests/fixtures/apps/Themes` : `Themes.msapr` (`msapp/Properties.json` et la vraie `References/ModernThemes.json`, entrées des exports 5, 6 et 7 réunies : `PowerAppsTheme`, `Bleu marin`, `Orange`, `unLocked`, `Locked`, les quatre `powerappsred-*`, `RedTheme`), `Src/App.pa.yaml` (`Theme: =Orange`), `Src/Ecran.pa.yaml` (un `Label` sur `App.Theme.Name`, un `Rectangle` et un `Classic/Button` sans formule, donc rendus par les défauts du catalogue).

Tests dans `engine/tests/ThemeTests.cs` : rampe de chaque thème contre les relevés, `PrimaryForeground`, réglages lus dans l'archive, valeurs publiées (défauts qui citent le thème), thèmes en globaux, et publication quand le thème actif change. `LoaderTests` vérifie les noms.

## Ce qui reste à relever

- La forme d'archive d'une teinte retouchée à la main (S6), et le verrou sur une clé que l'ancrage ne modifie pas (un cas où verrouillé et non verrouillé se ressemblent).
- Les **thèmes prédéfinis du produit** : `RedTheme` (export 7) n'a dans l'archive que son nom, comme `PowerAppsTheme`, mais sa rampe n'est pas celle de Fluent — elle est interne au produit. Le moteur lui donne la statique de Fluent en attendant : couleurs fausses pour une app qui le choisit. À moins de relever et embarquer les rampes des thèmes prédéfinis (liste et noms à établir).
- La valeur publiée de `App.Theme.Font` et de la propriété `Font` d'un contrôle classique : le player rend la liste CSS pour `App.Theme.Font`, le catalogue type `Font` en énumération (22 défauts `Font = App.Theme.Font`), le moteur publie la famille (`Segoe UI`). Un relevé d'un contrôle publié trancherait. Ce que les exports portent : `Font: "'Segoe UI', 'Open Sans', sans-serif"` pour les quatre thèmes personnalisés, rien pour `PowerAppsTheme` (le player rend alors la chaîne par défaut, S3).
