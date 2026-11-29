# Catalogue des contrôles

Types et valeurs par défaut des propriétés de chaque contrôle canvas : ce que `Loading` ([loading](loading.md#catalog)) utilise pour typer une app. Le dossier `reference/` porte aussi la table d'ancrage du calcul de thème ([typing](typing.md#types)). [Retour](../engine.md)

## Fichiers

| Fichier | Contenu | Origine |
|---|---|---|
| `reference/controls.json` | 118 contrôles (60 Classic, 28 React = modernes, 10 FluentV9, 5 MixedReality, 5 Mobile, 5 AIBuilder, 3 Copilot, 2 Geospatial) | maintenu ici, d'après les relevés dans Studio |
| `reference/app-screen.json` | `App` et `Screen` | écrit à la main (pp-toolkit) |
| `reference/studio/insert-pane.json` | volet Insérer de Studio : catégories, libellés et type inséré par chaque entrée, enfants insérés avec leur parent, contrôles du catalogue que Studio n'insère plus. Propre à Studio : non lu par le runtime, non embarqué | relevé dans Studio 3.26112.12, le 20/11/2026 |
| `reference/hue-snapping.json` | table d'ancrage de luminance du calcul de thème (360 triplets), lue par `Typing/BrandPalette` ([typing](typing.md#types)) | extraite de `microsoft/fluentui` |

Les trois fichiers à la racine de `reference/` sont embarqués dans l'assembly (`EmbeddedResource` sur `reference/*.json`, nom logique `reference/<fichier>`) ; les deux premiers sont lus par `Catalog`. `controls.json` et `app-screen.json` sont maintenus ici ; `hue-snapping.json` est une copie de `theme-designer/src/colors/hueMap.ts` (`hueToSnappingPointsMap`). Le runtime ne les génère pas.

## Origine

- **`controls.json`** : amorcé par `describe_control` du serveur MCP `canvas-authoring` de Studio (via `scripts/controls-dump.mjs` et `controls-parse.mjs` de pp-toolkit), puis corrigé d'après les relevés : c'est le relevé qui fait foi, `describe_control` se trompe souvent ([écarts](#écarts-à-describe_control)). Liste des contrôles, familles et versions relevées dans le volet Insérer de Studio 3.26112.12, le 20/11/2026. Descriptions dans la langue de Studio (français).
- **`app-screen.json`** : le MCP ne décrit ni `App` ni `Screen`. Noms des propriétés vérifiés par `compile_canvas` (toute autre propriété : « Unknown property ») ; types, enums et descriptions de la doc officielle (`object-app.md`, `control-screen.md`) ; propriété sans type : non documentée. La clé `_source` du fichier le rappelle.
- **`hue-snapping.json`** : les 360 triplets `hueToSnappingPointsMap` de `microsoft/fluentui`, `packages/react-components/theme-designer/src/colors/hueMap.ts` ([calcul du thème Fluent](../fluent-theme-calcul.md)).
- Dans le dépôt [gdelaunay/pp-toolkit](https://forgejo.gdelaunay.fr/gdelaunay/pp-toolkit.git), commit `8534f58` : `reference/controls/README.md` et `scripts/controls-*.mjs` font foi pour la génération.
- Vocabulaire étendu localement dans `app-screen.json`, compris par `Typing/Types.Property` : `Table(Value: Number)` (table d'une colonne, là où le MCP ne type pas `App.SizeBreakpoints`) et `Theme` (record du thème moderne, `App.Theme`). Les `default` d'`App` et de `Screen` sont des relevés des contrôles publiés des exports Studio (`msapp/Controls/<id>.json`), pas de la doc : la clé `_source` du fichier le rappelle.

## Format

`controls.json` : objet `nom du contrôle → définition`.

| Clé | Sens | Lue par le runtime |
|---|---|---|
| `name` | nom du contrôle (`Button`, `Classic/TextInput`, `ModernTextInput`…) | oui |
| `nesting.replicates` | le contrôle réplique ses enfants (galerie, formulaire) : ouvre une portée `ThisItem` | oui |
| `inputs`, `outputs` | propriétés d'entrée, de sortie — les deux sont lisibles, seules les entrées se saisissent | oui |
| `inputs.<p>.default`, `outputs.<p>.default` | formule par défaut de la propriété, tenue pour sa valeur quand l'app n'en pose pas | oui (`Element.Defaults`) |
| `variantInputs.<variante>` | entrées propres à une variante | oui |
| `autoLayoutInputs`, `gridLayoutInputs` | entrées d'un enfant de `GroupContainer` (disposition automatique, grille) | oui |
| `version` | version insérée par Studio au relevé (`Control: <nom>@<version>`) ; absente : pas relevée | non |
| `family` | `Classic`, `React` (modernes), `FluentV9`, `MixedReality`, `Mobile` (contrôles natifs mobiles), `AIBuilder`, `Copilot`, `Geospatial` ; dit dans quel fichier du front la vue a sa place (`catalog.test.ts`) | non |
| `variant`, `layout`, `nesting.supports` / `yamlChildren` / `componentDescendants` | | non |

Une propriété : `type` (`Text`, `Number`, `Boolean`, `Color`, `DateTime`, `Date`, `Image`, `Enum`, `Behavior`, `Formulas`, `Record`, `Table`…), `default` (formule), `enum` (nom) et `values`. Autres clés (`required`, `description`) : ignorées.

`app-screen.json` : mêmes définitions sous les clés `App` et `Screen` (`inputs`, `outputs`), plus `_source`.

## Usage par le moteur

- `Catalog.Controls` : par nom, insensible à la casse. `AppLoader` y cherche le type d'un contrôle (`Control` sans `@version`).
- Types des propriétés lisibles (`Props`), formules par défaut (`Defaults`), enums (`Catalog.Enums()` → `AppTypes`).
- Un contrôle absent du catalogue : `Control = null`, élément opaque.
- Comportements spécifiques à un contrôle (saisie, listes de choix) : tables `Inputs` et `Selections` de `Runtime.Controls` ([controls](controls.md)), pas le catalogue.

## Limites du catalogue

- `variant.filtered` (pp-toolkit) : liste de variantes réduite par Microsoft à celles « attendues pour les agents » ; d'autres existent. Exception : la galerie, complétée avec les 14 variantes `BrowseLayout_…_ver5.0` relevées dans Studio, et d'un `Layout` par variante (`Layout.Horizontal` pour les horizontales, `Layout.Vertical` sinon), que lit le défaut de `TemplateSize`.
- Composants (`Component`, `CodeComponent`) : non décrits.

## Écarts à describe_control

Corrections de `controls.json` et `app-screen.json` par rapport à ce que donne `describe_control`, à reprendre si on réamorce une entrée :

- Familles : `describe_control` range en `MixedReality` l'IA, la géolocalisation, Copilot et le lecteur de code-barres, et en `React` les contrôles mobiles natifs (`Geolocation`, `DataWedgeScanner`, `NativePdfViewer`, `NativePenInput`).

- Propriétés `On…` des contrôles : `Behavior` (l'extraction les type `Boolean`).
- Défauts d'enum réduits à `""` (36 entrées `BorderStyle`, `Font`, `Align`, `FontWeight` : contrôles modernes, `Header`, `InteractiveText`, `Toolbar`) : retirés — ils ne se typent pas.
- `Header` : `Logo` et `UserImage` typés `Image` (l'extraction les donne `Record` ; le player les rend en `img`).
- `ModernButton` : défaut de `Size` à 14 (l'extraction donne 24 ; relevé : texte de 14px au player, `Size` non posé à l'insertion) ; `ModernLink` : défaut de `Size` à 15 (l'extraction donne 26 ; relevé DOM : 15 px). `ModernTextInput`, `ModernNumberInput`, `ModernDropdown`, `ModernCombobox`, `ModernDatePicker`, `ModernRadio`, `ModernTabList` : défaut de `Size` à 14 (l'extraction donne 24 ou 26) ; `ModernText` : 15 (l'extraction donne 26) ; `ModernCheckbox`, `ModernToggle` : 0, taille de Fluent (l'extraction donne 24 ; relevé : `Size` 0 dans Studio, libellé de 14px au player). `ModernBadge`, `ModernSpinner` : 0, taille de Fluent ; `ModernInformationButton` : 15 (l'extraction donne 24 ; relevé dans Studio : badge de 12 px, libellé du spinner de 16 px, icône d'info de 24 px).
- `Video` : défauts de `Width` × `Height` à 484 × 272 (l'extraction donne 575 × 323 ; relevé : taille à l'insertion, `Width` et `Height` non posés).
- Sorties d'enum sans nom : `Mode` → `FormMode` (`Form`, `EntityForm`), `ErrorKind` → `ErrorKind` (`Form`), `DisplayMode` → `DisplayMode` (toutes).
- `App` : sorties `Width`, `Height`, `DesignWidth`, `DesignHeight` ; `Theme` typé `Theme`.

## Mettre à jour

Tout relevé dans Studio se reporte directement dans `controls.json` ; on ne régénère pas le fichier. Vérifier avec `dotnet test engine`, dont les tests de chargement et de typage dépendent du catalogue.

`hue-snapping.json` ne suit pas Studio mais `microsoft/fluentui` (branche `master`) : à recopier depuis `hueMap.ts` si le Theme Designer change ses points d'ancrage — `ThemeTests` le verrait.

## Étendre

- Propriété manquante ou mal typée sur un contrôle : la corriger dans `controls.json` d'après un relevé, et noter l'écart s'il vient de `describe_control` ([écarts](#écarts-à-describe_control)). Pas de rustine dans le code.
- Propriété de `App` ou `Screen` : `app-screen.json`.
- Contrôle absent : amorcer son entrée par `describe_control` (`controls-dump.mjs` de pp-toolkit : SDK .NET 10 via `dnx`, une app ouverte dans Studio avec la coédition activée), puis la vérifier par relevé. Sans entrée, il reste opaque.
