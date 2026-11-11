# Relevés Power Apps Studio — 2026-11-12

Relevés de `PROMPT-RELEVES-STUDIO.md` (§4), faits dans Studio et son aperçu (player) via Chrome.

**Conditions** : environnement « Développement », app canvas vierge format tablette (1366×768), langue fr-FR. Contrôles posés par collage YAML. Valeurs lues sur des `Label` témoins, ou via `Copy(JSON(…))` puis lecture du presse-papiers (valeurs exactes, sans lecture d'écran).

**Légende** : ✅ hypothèse confirmée · ❌ hypothèse contredite · ➕ comportement nouveau.

---

## 4.4 Rendu : Slider, Combobox multi, DatePicker

### `ModernSlider` — rythme d'`OnChange`

`Min 0`, `Max 10`, `Default 0`, `OnChange: Set(n, n+1)`.

| Geste | `OnChange` | Valeur |
|---|---|---|
| Clic sur la piste (saut 6 → 9) | 1 | valeur cible |
| Flèche ← ×3 | 3 (un par cran) | 9 → 6 |
| Glissé continu, à la main (6 → 10) | **4 (un par cran)** | 6 → 10 |

✅ `OnChange` part **à chaque cran franchi pendant le glissé**, pas au relâchement : le rythme actuel du front (un `input` par étape) est le bon. Relevé fait à la main, les événements souris synthétiques du pilote ne produisant pas de vrai glissé.

### `ModernCombobox` — sélection multiple

| Constat | |
|---|---|
| ➕ `SelectMultiple` vaut **true par défaut** | cases à cocher dans la liste |
| Champ fermé, 0 élément | placeholder « Rechercher des éléments » |
| Champ fermé, 1 élément | le libellé (`b`) |
| Champ fermé, n éléments | libellés joints par **`, `** (`a, b`) |
| Ordre du texte affiché | **ordre de la table `Items`**, pas l'ordre de sélection (b puis a → `a, b`) |
| ➕ Ordre de `SelectedItems` | **ordre de sélection** (`Concat(SelectedItems, Value1, "\|")` → `b\|a`) |
| Texte trop long (largeur 160, 5 éléments) | tronqué par une ellipse CSS (`Alpha long, Beta …`), jamais « n sélectionnés » |
| Champ ouvert (focus) | placeholder + bouton ✕ d'effacement, pas les libellés |

### `ModernDatePicker` — saisie clavier

| Constat | |
|---|---|
| ➕ `IsEditable` vaut **false par défaut** | champ non saisissable : le clic ouvre le calendrier et la frappe y part. C'est ce qui faisait échouer l'essai `jj/mm/aaaa` précédent. |
| Avec `IsEditable: true` | le clic ouvre aussi le calendrier ; **Échap** le ferme et laisse le curseur dans le champ |
| Pendant la frappe | **rien n'est publié** (`SelectedDate` inchangée, aucun `OnChange`) |
| Validation | à **Entrée** (qui rouvre le calendrier sur la date) **ou au blur** |
| `OnChange` | une fois par validation qui change la date ; même date revalidée → aucun `OnChange` |
| Affichage après validation | reformaté au `Format` (défaut `LongAbbreviated`) : `samedi 15 mars 2025` |

Formats tapés (locale fr-FR, validation au blur sauf mention) :

| Saisie | Résultat `SelectedDate` | Texte du champ |
|---|---|---|
| `15/03/2025` (Entrée) | 2025-03-15 | `samedi 15 mars 2025` |
| `2025-04-20` | 2025-04-20 | `dimanche 20 avril 2025` |
| `16.03.2025` | 2025-03-16 | reformaté |
| `17-03-2025` | 2025-03-17 | reformaté |
| `5/3/25` | 2025-03-05 (année sur 2 chiffres → 20xx) | reformaté |
| `18 mars 2025` | 2025-03-18 (mois en toutes lettres accepté) | reformaté |
| `03/15/2025` | ➕ **2026-03-03** (jj/mm : le mois 15 déborde sur l'année suivante) | `mardi 3 mars 2026` |
| `31/02/2025` | ➕ **2025-03-03** (le jour déborde) | `lundi 3 mars 2025` |
| `15032025` | refusé : valeur inchangée, pas d'`OnChange` | **texte brut conservé** |
| `abc` (Entrée ou blur) | refusé : valeur inchangée, pas d'`OnChange` | texte **restauré** à la date courante |
| champ vidé | **blank**, `OnChange` déclenché | placeholder |

Conséquence : la saisie suit le rythme « validation » (Entrée / blur), pas la frappe. Elle ne se câble donc pas sur le `useField` commun tel quel. L'analyse est jj/mm/aaaa avec débordement des jours et des mois, à la manière d'un `Date` JS.

---

## 4.2 `ItemDisplayText` des listes modernes

| Contrôle | Défaut `ItemDisplayText` | Hypothèse |
|---|---|---|
| `ModernDropdown` | `ThisItem.Value1` | ✅ |
| `ModernCombobox` | `ThisItem.Value1` | ✅ |
| `ModernRadio` | `ThisItem.Value` | ✅ |
| `ModernTabList` | `ThisItem.Value` | ✅ |

| Constat | |
|---|---|
| Schéma des Items | ❌ **Studio n'adapte pas** le défaut au schéma : `Items` en `{Value:…}`, `{Nom:…}` ou `["s1","s2"]` sur un Dropdown/Combobox, ou en `{Value1:…}` sur un Radio/TabList → erreur de compilation « nom non valide » sur `ItemDisplayText` |
| Rendu d'un `ItemDisplayText` en erreur (compilation ou `Text(1/0)` à l'exécution) | lignes présentes et **sélectionnables**, libellé **vide** (aucun repli sur une autre colonne) ; un TabList affiche un point |
| Libellé blank (`If(ThisItem.Value1="a"; "A")`) | `A` puis une ligne vide ; pas de repli |
| ➕ Fonctions restreintes | « Cette propriété limite les fonctions utilisables à un ensemble de fonctions simples » : `Blank()` est **refusé à la compilation** ; `If`, `Text`, `&` et la division passent |
| Multi-colonnes `ThisItem.Value1 & " - " & ThisItem.Value2` | `a - x`, `b - y` : rendu par ligne ✅ |
| ➕ Sélection initiale | Dropdown : aucune · Radio : aucune · **TabList : le 1er élément** · Combobox : aucune |

À corriger côté front : le repli `itemText` (colonne `Value`, sinon 1re colonne scalaire) n'existe pas dans le player, qui affiche un libellé vide.

---

## 4.1 Images — contrôle `Image`

Image PNG 300×100 dans un contrôle 200×200 (fond gris, bordure rouge), `CalculateOriginalDimensions: true` sauf mention.

| Contrôle | Réglage | DW | DH | OX | OY | OW | OH | EXIF |
|---|---|---|---|---|---|---|---|---|
| iFit | Fit | 200 | 66,66666667 | 0 | 66,66666667 | 300 | 100 | 1 |
| iFill | Fill | 600 | 200 | **−200** | 0 | 300 | 100 | 1 |
| iStretch | Stretch | 200 | 200 | 0 | 0 | 300 | 100 | 1 |
| iCenter | Center | 300 | 100 | **−50** | 50 | 300 | 100 | 1 |
| iTile | Tile | 300 | 100 | 0 | 0 | 300 | 100 | 1 |
| iPadFit | Fit + Padding G10 D30 H5 B15, bordure 4 | 200 | 66,66666667 | 0 | 66,66666667 | 300 | 100 | 1 |
| iPadFill | Fill + même padding/bordure | 600 | 200 | −200 | 0 | 300 | 100 | 1 |
| iJpg | JPEG 300×100 **sans EXIF**, Fit | 200 | 66,66666667 | 0 | 66,66666667 | 300 | 100 | **0** |
| iExT | JPEG EXIF orientation 6, `ApplyEXIFOrientation` true | 200 | 66,66666667 | 0 | 66,66666667 | **100** | **300** | 6 |
| iExF | idem, `ApplyEXIFOrientation` false | 66,66666667 | 200 | 66,66666667 | 0 | **100** | **300** | **1** |
| iNoCalc | `CalculateOriginalDimensions` false | **0** | **0** | 0 | 0 | **0** | **0** | 1 |

Verdicts :

- ✅ Fit = contain, Fill = cover, Stretch = remplissage, Center = sans échelle et centré.
- ✅ Les offsets sont le centrage `(boîte − affichée)/2` pour Fit, Fill et Center ; **négatifs** quand l'image déborde.
- ✅ Tile : sans échelle, offsets 0.
- ✅ **Pas d'arrondi** : valeurs décimales pleines (66,66666667).
- ❌ **Boîte de contenu = `Width × Height` brut** : Padding et `BorderThickness` n'entrent pas dans les mesures, même si le rendu, lui, insère bien l'image dans le padding. Le code soustrait padding et bordure (`Runtime.Images.cs:41-42`).
- ❌ `CalculateOriginalDimensions=false` → **0, pas blank**, et **toutes** les mesures valent 0 (`Displayed*` et `Offset*` compris). `EXIFOrientation` reste 1. Le code renvoie blank pour `Original*` et calcule `Displayed*`.
- ❌/➕ `EXIFOrientation` sans EXIF vaut **1 pour un PNG**, mais **0 pour un JPEG** sans segment EXIF.
- ➕ EXIF orientation 6 :
  - `OriginalWidth/Height` sont **toujours orientés** (100×300), quelle que soit `ApplyEXIFOrientation`.
  - `ApplyEXIFOrientation=false` fait passer `EXIFOrientation` à **1**.
  - **Bizarrerie** : `Displayed*`/`Offset*` sont calculés sur l'orientation **inverse** de celle affichée.
    - true : rendu tourné (vertical), mais mesures calculées sur 300×100 brut.
    - false : rendu non tourné (horizontal), mais mesures calculées sur 100×300.
  - À reproduire tel quel ou à documenter comme écart volontaire.

### `Sizing` des images modernes

- Le volet Insérer, contrôles modernes activés, ne propose **aucune image moderne** : « Média → Image » pose le contrôle classique `Image`, sans propriété `Sizing`.
- Les contrôles modernes qui portent une image sont `ModernCard` (`Image`, `HeaderImage`, `ImagePosition`, `ImagePlacement`, `ImageRatio`, déjà au catalogue), `ModernAvatar` (`Image`) et ➕ **`ModernPersona@1.2.2`** (« Persona », en aperçu, **absent du catalogue**). Le Persona a `Image`, `Size`, `Shape`, `TextPosition`, `Presence`, mais pas de `Sizing`.
- Également hors catalogue, en aperçu : « Groupe d'avatars » et « Stream ».
- Conclusion : **pas de propriété `Sizing`** dans cette version de Studio. Le reste ROADMAP « Sizing des images modernes » est à reformuler ou à clore.

---

## 4.3 Thème

### Thèmes prédéfinis — rampes exactes

Lues par `Copy(JSON(App.Theme))`. Ordre : Darker70 … Darker10 · **Primary** · Lighter10 … Lighter80 · PrimaryForeground. Police de tous les prédéfinis : `'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif`.

| Studio (fr) | `App.Theme.Name` | D70 | D60 | D50 | D40 | D30 | D20 | D10 | **Primary** | L10 | L20 | L30 | L40 | L50 | L60 | L70 | L80 | Fg |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Power Apps | PowerAppsTheme | 061724 | 082338 | 0a2e4a | 0c3b5e | 0e4775 | 0f548c | 115ea3 | **0f6cbd** | 2886de | 479ef5 | 62abf5 | 77b7f7 | 96c6fa | b4d6fa | cfe4fa | ebf3fc | ffffff |
| Teams | TeamsTheme | 2b2b40 | 2f2f4a | 333357 | 383966 | 3d3e78 | 444791 | 4f52b2 | **5b5fc7** | 7579eb | 7f85f5 | 9299f7 | aab1fa | b6bcfa | c5cbfa | dce0fa | e8ebfa | ffffff |
| SharePoint | SharePointTheme | 091e1f | 0b2829 | 0d3133 | 0e3d40 | 0f4b4f | 0f575c | 0e656b | **0c757d** | 17878f | 2799a1 | 3babb2 | 55b9c2 | 74ccd4 | 94dae0 | b6eaf0 | d7f2f5 | ffffff |
| Acier | SteelTheme | 000000 | 0a1518 | 0e232a | 0d323d | 094150 | 005164 | 0f6176 | **287086** | 3e8095 | 5390a4 | 68a0b3 | 7eb0c2 | 96c0d0 | aed0dd | c8e0e9 | e3f0f5 | ffffff |
| Rouge | RedTheme | 000000 | 200f0b | 361613 | 4f1d1a | 692220 | 842826 | a02c2c | **bd3133** | d73a3c | e94f4c | f8665e | ff8176 | ff9d92 | ffb8ae | ffd0ca | ffe8e5 | ffffff |
| Orange | OrangeTheme | 270f02 | 311302 | 441b03 | 5c2504 | 7c3003 | a04008 | ba4a08 | **e05606** | f0620f | f77426 | f98845 | faa06b | fbbf9d | fdcfb4 | fee5d7 | ffefe4 | ffffff |
| Vert | GreenTheme | 092108 | 12250d | 123410 | 113d0f | 164412 | 154412 | 196b14 | **2d8028** | 34982f | 48a33e | 51ae4c | 66b962 | 83c87d | a6d799 | c2e5b9 | e0f3db | ffffff |
| Platine | PlatinumTheme | 121414 | 1e2122 | 292e30 | 353d3f | 424b4e | 4f5a5e | 5c6a6e | **6a7a7f** | 7a8a8f | 8b9a9f | 9cabaf | afbbbf | c2cccf | d6dde0 | eaeef0 | f3f5f6 | ffffff |

Notes :

- Toutes les valeurs sont opaques (`…ff`).
- `PowerAppsTheme` est la rampe statique déjà en place.
- ➕ GreenTheme n'est **pas monotone** (D30 `164412` plus clair que D20 `154412`) : ce sont des tables du produit, pas un calcul à reproduire.

### `PrimaryForeground` — la règle est YIQ, pas WCAG

Thèmes personnalisés créés pour l'occasion, **couleur principale verrouillée** (donc `Primary` = clé), sauf OrLibre.

| Thème | Primary | Luminance WCAG | Contraste blanc | YIQ | Observé |
|---|---|---|---|---|---|
| Gris757575 | 757575 | 0,1779 | 4,61 | 117 | blanc |
| Gris767676 | 767676 | **0,1812** | 4,54 | 118 | **blanc** ❌ (règle actuelle : noir) |
| Gris777777 | 777777 | 0,1845 | 4,48 | 119 | **blanc** (exclut « blanc si contraste ≥ 4,5 ») |
| Gris7f7f7f | 7f7f7f | 0,2122 | 4,00 | 127 | blanc |
| Gris808080 | 808080 | 0,2159 | 3,95 | **128** | **noir** |
| Vert00a000 | 00a000 | 0,2514 | **3,48** | 93,9 | **blanc** (exclut tout seuil WCAG) |
| Vert00e000 | 00e000 | 0,533 | 1,7 | 131,5 | noir (exclut la luminosité HSL < 50 %) |
| Bleu4040ff | 4040ff | 0,120 | 6,0 | 85,8 | blanc (exclut la luminosité HSL ≥ 50 %) |
| OrLibre (clé ffd700, **non verrouillé**) | 796618 (recalé) | — | — | 98,8 | blanc |
| relevé existant `Locked` | 3ec0c9 | 0,429 | 2,19 | 154 | noir |

❌ **Règle établie** :

```
PrimaryForeground = noir (#000000) si (299·R + 587·G + 114·B) / 1000 ≥ 128, sinon blanc (#FFFFFF)
```

- Elle porte sur `Primary` (calculé ou verrouillé) et sur les 8 prédéfinis.
- Elle colle aux 17 cas relevés ; la frontière est entre 127 (blanc) et 128 (noir).
- La règle actuelle (contraste WCAG, seuil de luminance 0,179) se trompe sur `767676`, `777777`, `7f7f7f`, `00a000` et Platine (`6a7a7f`, luminance 0,185 → blanc observé).

### Rampe verrouillée — confirmée

Les 8 thèmes verrouillés vérifient exactement la règle de `fluent-theme-calcul.md` §6 (mélange sRGB 8 bits par pas de 10 %, arrondi au plus proche), 16 teintes sur 16.

Rampes complètes, pour des fixtures (même ordre que plus haut) :

```
Gris808080  262626 333333 404040 4d4d4d 5a5a5a 666666 737373 808080 8d8d8d 999999 a6a6a6 b3b3b3 c0c0c0 cccccc d9d9d9 e6e6e6 000000
Gris767676  232323 2f2f2f 3b3b3b 474747 535353 5e5e5e 6a6a6a 767676 848484 919191 9f9f9f adadad bbbbbb c8c8c8 d6d6d6 e4e4e4 ffffff
Gris757575  232323 2f2f2f 3b3b3b 464646 525252 5e5e5e 696969 757575 838383 919191 9e9e9e acacac bababa c8c8c8 d6d6d6 e3e3e3 ffffff
Gris777777  242424 303030 3c3c3c 474747 535353 5f5f5f 6b6b6b 777777 858585 929292 a0a0a0 adadad bbbbbb c9c9c9 d6d6d6 e4e4e4 ffffff
Gris7f7f7f  262626 333333 404040 4c4c4c 595959 666666 727272 7f7f7f 8c8c8c 999999 a5a5a5 b2b2b2 bfbfbf cccccc d9d9d9 e5e5e5 ffffff
Vert00a000  003000 004000 005000 006000 007000 008000 009000 00a000 1aaa1a 33b333 4dbd4d 66c666 80d080 99d999 b3e3b3 cceccc ffffff
Vert00e000  004300 005a00 007000 008600 009d00 00b300 00ca00 00e000 1ae31a 33e633 4de94d 66ec66 80f080 99f399 b3f6b3 ccf9cc 000000
Bleu4040ff  13134d 1a1a66 202080 262699 2d2db3 3333cc 3a3ae6 4040ff 5353ff 6666ff 7979ff 8c8cff a0a0ff b3b3ff c6c6ff d9d9ff ffffff
OrLibre     040301 1d190a 302911 3d3413 4c4015 5b4d16 6a5917 796618 897418 998118 aa8f17 bb9d15 ccac13 ddba0f efc908 ffd929 ffffff
```

- OrLibre (clé `ffd700`, torsion 0, dynamisme 0, **non verrouillé**) : cas de test de la rampe calculée (`BrandPalette.Ramp`) avec une clé très claire.
- Police d'un thème personnalisé : `'Segoe UI', 'Open Sans', sans-serif` ✅.

### Thèmes classiques

« Contrôles et thèmes modernes » se règle dans Paramètres → Mises à jour → Nouveau. Désactivé, le bouton « Thème » de la barre d'outils revient avec les thèmes classiques : Bleu tendre, Bleu, Clair, Corail, Rouge, Acier, Dune, Lavande, Marron foncé…

| Constat | |
|---|---|
| `App.Theme` après désactivation des modernes | ✅ **inchangé** : reste le dernier thème moderne actif (OrLibre) |
| `App.Theme` après application de Corail | ✅ **inchangé** |
| Contrôles modernes (Slider, TabList…) sous Corail | gardent les couleurs d'`App.Theme` |
| Contrôles classiques sous Corail | ➕ Studio **écrit les valeurs** dans les propriétés du contrôle (voir ci-dessous) |
| Écran sous Corail | `Fill` écrit `RGBA(255;255;255;1)` |
| Contrôle classique sous thème moderne (avant) | **aucune** propriété de style écrite : le style vient des défauts liés à `App.Theme` |

YAML d'un `Classic/Button@2.2.0` après application de Corail (seules `OnSelect`, `Text`, `X`, `Y` étaient posées avant) :

```yaml
BorderColor: =ColorFade(Self.Fill, -15%)
Color: =RGBA(255, 255, 255, 1)
DisabledBorderColor: =RGBA(166, 166, 166, 1)
Fill: =RGBA(211, 66, 9, 1)
Font: =Font.'Open Sans'
HoverBorderColor: =ColorFade(Self.BorderColor, 20%)
HoverColor: =RGBA(255, 255, 255, 1)
HoverFill: =ColorFade(RGBA(211, 66, 9, 1), -20%)
PressedBorderColor: =Self.Fill
PressedColor: =Self.Fill
PressedFill: =Self.Color
```

`Label@2.5.1` : `BorderColor: =RGBA(131, 24, 75, 1)`, `Font: =Font.'Open Sans'`.

Conséquence : un thème classique est **déjà matérialisé dans le YAML des contrôles** au moment où on l'applique. Le runtime n'a pas besoin de lire `References/Themes.json` pour rendre les contrôles existants, seulement pour les contrôles insérés ensuite, qui reçoivent aussi ces valeurs à l'insertion. Le contenu brut de `Themes.json` (la palette de 71 entrées) n'est pas lisible depuis Studio, et l'export `_upstream/themes-4-classique-corail` n'existe pas sur ce poste.

---

## Synthèse des écarts avec le code actuel

| Item | Code actuel | Relevé | Fichier |
|---|---|---|---|
| Image : boîte de contenu | Width − padding − 2×bordure | **Width × Height brut** | `engine/src/Execution/Runtime.Images.cs:41-42` |
| Image : `CalculateOriginalDimensions=false` | `Original*` blank, `Displayed*` calculés | **toutes les mesures à 0** | `Runtime.Images.cs:35` |
| Image : `EXIFOrientation` sans EXIF | 1 pour tout format | PNG → 1, **JPEG sans APP1 → 0** | `engine/src/Execution/ImageInfo.cs:56` |
| Image : EXIF 5–8 | `Original*` échangés seulement si `ApplyEXIFOrientation` | `Original*` **toujours** orientés ; `EXIFOrientation` → 1 si `Apply` faux ; `Displayed*` sur l'orientation inverse du rendu | `Runtime.Images.cs:31` |
| `PrimaryForeground` | contraste WCAG, seuil de luminance 0,179 | **YIQ ≥ 128 → noir** | `engine/src/Typing/BrandPalette.cs` (`Foreground`) |
| Thèmes prédéfinis | rampe statique Fluent pour tous | 8 rampes relevées (table plus haut) | `BrandPalette.cs` / `AppTypes` |
| ItemDisplayText blank/erreur | repli `itemText` (`Value`, puis 1re colonne) | **libellé vide** | `frontend/react/src/views/view.ts`, `views/modern.tsx` |
| Combobox | aucun texte en multi | `, ` dans l'ordre des Items, ellipse ; `SelectMultiple` vrai par défaut | `views/modern.tsx` (`ModernComboboxView`) |
| DatePicker | `<input type="date">` natif | `IsEditable` faux par défaut ; validation Entrée/blur ; jj/mm/aaaa avec débordement | `views/modern.tsx` (`ModernDatePickerView`) |
| TabList | — | 1er onglet sélectionné par défaut | à vérifier |
| Catalogue | — | `ModernPersona@1.2.2`, Groupe d'avatars, Stream absents | `reference/controls.json` |
| Sizing moderne | « à identifier » | n'existe pas | `canvas/ROADMAP.md` |

## Reste à relever

- Image : colonne image Dataverse (`Full` contre `Value`), en direct `--env` (optionnel).
- Thème classique : contenu de `References/Themes.json` sur un export `.msapp` (la palette n'est pas visible depuis Studio).
