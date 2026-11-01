# Runtime canvas

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source (MIT, `Microsoft.PowerFx.Core` et `Interpreter` 1.8.1). Aujourd'hui : chargement d'une app, typage de ses formules, exécution de ses tests Test Studio, sans rendu. La suite : [ROADMAP.md](ROADMAP.md).

| Dossier | Rôle |
|---|---|
| `engine/` | moteur C# (.NET 10) et CLI `pp-canvas` |
| `reference/` | catalogue des contrôles (types et défauts des propriétés), extrait de la doc Microsoft par pp-toolkit, embarqué dans le moteur |
| `frontend/` | rendu des contrôles modernes (Fluent), à venir : [plan](frontend/README.md) |

## Utilisation

Prérequis : SDK .NET 10.

```
dotnet run --project engine/src -- test <dossier de l'app>   # joue les tests Test Studio de l'app
dotnet test engine                                           # tests du moteur lui-même
```

Une app est un dossier `Src/*.pa.yaml` (sources de Studio), avec en option son `*.msapr` (sources de données) et `tests/*.yaml` (une suite par fichier, propriétés globales dans `tests/_app.yaml` ; format : `docs/tests.md` de pp-toolkit). Code de sortie : 0 si tous les cas réussissent, 1 si un cas échoue, 2 si l'app ne se charge pas (YAML invalide : fichier et ligne indiqués).

## Architecture

Une couche par dossier de `engine/src/` :

| Dossier | Rôle |
|---|---|
| `Model/` | app chargée : éléments (App, écrans, composants, contrôles) et leurs formules, sources de données, enums |
| `Loading/` | lecture de l'app : `Src/*.pa.yaml` (YamlDotNet), `.msapr` (tables Dataverse, choix, thèmes), catalogue des contrôles |
| `Typing/` | ce que Studio ajoute au moteur : fonctions canvas (`CanvasLibrary`), Self/Parent et `Filter` multi-conditions (`StudioEngine`), types du catalogue et de Dataverse (`Types`), inférence des types (`AppTypes`) |
| `Execution/` | `Runtime` : état, évaluation des formules, fonctions canvas à effets ; réécritures pour le moteur standard (`FormulaRewriter`) |
| `Testing/` | lecture de `tests/*.yaml`, exécution des suites et des cas, rapport |
| `Program.cs` | CLI |

**Typage.** Studio ne déclare aucun type : `AppTypes` les déduit de toutes les formules de l'app et des tests, par passes successives, avec `StudioEngine` : variables globales (`Set`), de contexte (`UpdateContext`, `Navigate`), collections (`Collect`), formules nommées, lignes des galeries et formulaires, fonctions des composants et de l'utilisateur. La validation des formules à l'écriture (fonctions de test hors des tests, `Reset` d'un contrôle non réinitialisable…) relève de Studio et de pp-toolkit, pas du runtime : une formule invalide donne une erreur à son exécution.

**Exécution.** Sur le moteur standard (`Engine`, pas `RecalcEngine`) avec les symboles d'`AppTypes`. Chaque contrôle est un `RecordValue` dont les propriétés sont évaluées à chaque lecture : pas de graphe de dépendances ni de notification de changement, ce qui suffit sans rendu. Les fonctions canvas (`Navigate`, `Notify`…) sont déclarées par `CanvasLibrary` et exécutées par le runtime (`ICanvasHost`). Chaque cas de test part d'une app neuve.

**Pris en charge.**

- Propriétés des contrôles : formule, défaut du catalogue, valeur saisie par `SetProperty`, sortie d'un contrôle de saisie initialisée par son entrée (`Text` ← `Default`…) ; `Self`, `Parent`, formules nommées de `App.Formulas`.
- `App.OnStart`, écran de départ, `Set`, `UpdateContext`, `Navigate` et `Back` (`OnVisible` / `OnHidden`, contexte), `Select`, `Reset`, `Notify`, `Trace`, `Assert`, `SetProperty`, `Collect`, `ClearCollect`, `Patch`, `Remove`, `Filter` à plusieurs conditions.
- Sans effet : `Launch`, `Copy`, `Download`, `Print`, `Exit`, `SetFocus`, `RequestHide`, `Concurrent` ; `Param` vide. Les autres fonctions canvas donnent une erreur « non pris en charge ».
- Tables Dataverse de l'app (`.msapr`) : typées (colonnes, choix, lookups, relations), vides en mémoire. Connecteurs, composants de bibliothèque, contrôles hors catalogue : noms connus, non typés.
- Test Studio : `OnTestCaseStart`, `OnTestCaseComplete` (`TestCaseResult`), `OnTestSuiteComplete` (`TestSuiteResult`) ; un cas sans étape est ignoré, comme dans Studio.

**Écart connu.** `Set(v, {a: 1}); Set(v, {b: 2})` : Studio type `v` par l'union des champs, que le `Set` du moteur refuse ensuite pour un record incomplet.

## Tests du moteur

`engine/tests/` (xUnit) : statut attendu de chaque cas Test Studio de trois apps (`fixtures/apps`), lecture des éléments et des tables Dataverse, erreurs de chargement.

| App | Contenu |
|---|---|
| `Runtime` | écrite pour le moteur : saisie, collections, navigation, contexte, formules nommées |
| `TestStudio` | copie de pp-toolkit (`pptst_pptestsstudio`) : plusieurs suites, `_app.yaml` |
| `Dataverse` | copie de pp-toolkit (`pptst_testcomposants`) : tables Dataverse et choix, composant de bibliothèque ; cas « écart connu » |

## Ce que fournit Power Fx open source

- **`Engine` / `RecalcEngine`** (`Microsoft.PowerFx.Interpreter`) : parseur, typage, évaluation ; `RecalcEngine` recalcule en plus les formules quand leurs dépendances changent (`SetFormula(name, expr, onUpdate)`, `UpdateVariable`).
- **Fonctions de données** : `Set`, `Collect`, `ClearCollect`, `Patch`, `Remove`, `Clear` sont implémentées par le moteur.
- **Valeurs** (`RecordValue`, `TableValue`…) : de simples conteneurs, sans réseau ; une table Dataverse peut être un `TableValue` en mémoire.

Ce qu'il ne fournit pas : les fonctions canvas, qui sont des effets sur l'environnement (`Navigate`, `Notify`, `Reset`, `SubmitForm`…), et le rendu des contrôles. `Microsoft.PowerFx.Connectors` est un client OData / HTTP vers de vrais services, sans mode local, et n'est pas nécessaire : une source locale se branche par `TableValue`.

Le code du moteur vient du runtime de tests de pp-toolkit (octobre 2026) ; les deux projets évoluent séparément.
