# Fiche thèmes — relevés et décision avant de coder

Note de travail, comme [fiche-dev.md](fiche-dev.md). Objet : rendre le thème choisi d'une canvas app (palette, polices) et le traduire en thème Fluent pour le front. Avancement : [canvas/ROADMAP.md](canvas/ROADMAP.md) (« À combler » → Thème), état pris en charge : [canvas/docs/support.md](canvas/docs/support.md#navigation-et-app).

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

## Ce qu'il faut relever

| # | Question | Méthode |
|---|---|---|
| T1 | Où vit la palette d'un thème moderne dans l'archive ? (`ModernThemes.json` ne donne que le nom : entrée plus riche quand un thème personnalisé existe, règle du contrôle App, `Themes/<id>.json`, autre ?) | Studio, coédition activée : passer une app de test en « Contrôles et thèmes modernes » (`fluentv9controlspreview` à true), publier, `pp pull`, lister les entrées du `.msapr` et diff avant/après |
| T2 | De quoi se compose un thème moderne personnalisé (couleur de marque, clair/sombre, police, arrondis ?) et que valent ses 16 teintes ? | Panneau Thème de Studio : créer deux thèmes (`Bleu marin`, `Orange`), lire les teintes rendues |
| T3 | Comment l'app désigne le thème choisi : seulement la règle `App.Theme`, ou aussi un nom (`ThemeName`) ? Que change un thème dans les sources YAML ? | Changer le thème dans Studio, publier, diff `Src/App.pa.yaml` et `msapp/Controls/1.json` |
| T4 | Que valent `App.Theme.Font` et les teintes pour `PowerAppsTheme` lui-même dans le player (les 17 attendues) | Écran test avec un libellé par teinte + `App.Theme.Name` et `App.Theme.Font`, app publiée, relever les valeurs |
| T5 | Thèmes classiques : la `palette` de `Themes.json` correspond-elle aux valeurs `App.Theme.*` (17 teintes modernes contre 71 entrées classiques : la correspondance reste à établir) | App avec `showclassicthemes` à true et un thème classique choisi ; comparer player et archive |
| T6 | Un thème moderne applique-t-il des valeurs par contrôle (le pendant des `styles` classiques), et où sont-elles écrites ? | Deux apps identiques, deux thèmes modernes, diff des `msapp/Controls/*.json` |

## Connaissances à verser

- Génération de la rampe de marque Fluent à partir d'une couleur (algorithme, et correspondance entre la nomenclature Fluent `brand` 10…20 et `Darker*/Lighter*` de Power Apps) ; ce que fait le player (API de thème, `createTheme`, `brandVariants`…). Ça remplace le relevé T2.
- Un thème moderne porte-t-il clair **et** sombre dans le `.msapr`, et lequel s'applique ?

## Décision de protocole — à valider avant de coder

`App.Theme` est un record, non publié. Publier le thème choisi prendrait l'une de ces formes :

- **A. un champ `theme` dans le message de démarrage**, comme `app` pour le layout : objet plat `{ name, font, colors: { darker70 … lighter80, primaryForeground } }`, envoyé une fois. Avantage : le front peut monter tout de suite son thème Fluent ; coût : un champ de protocole de plus, et un front qui applique globalement ce que le moteur applique déjà contrôle par contrôle.
- **B. rien de nouveau sur le fil** : le moteur évalue les formules par défaut du catalogue qui citent `App.Theme.*` et publie les valeurs plates par contrôle ; le thème ne sert au front que s'il veut habiller Fluent avant. Avantage : contrat inchangé, cohérent avec « le front projette ce que le moteur publie » ; coût : le front ne voit pas le thème comme un tout.

Recommandation : **B**, et consacrer le travail à la source des valeurs — `Types.ThemeValue` ne doit plus inventer la rampe mais lire celle de l'app (T1–T3). A seulement si le front veut un thème Fluent complet dès le démarrage.

Dans les deux cas : la palette vient du `.msapr` de l'app ou de la doc Microsoft, jamais d'une déduction ; ce qui manque reste ici et dans la ROADMAP.

## Fixture à préparer (après T1–T3)

`canvas/engine/tests/fixtures/apps/Themes` : app avec `fluentv9controlspreview` vrai, deux thèmes modernes dont un nommé, un écran qui affiche `App.Theme.Name`, `App.Theme.Font`, `App.Theme.Colors.Primary`, et son `.msapr` avec la vraie `References/ModernThemes.json` relevée. Tests : `LoaderTests` (thèmes lus), `RecalcTests` (une formule qui lit le thème), `DevSessionTests` (message de démarrage si la forme A est retenue).
