# Moteur canvas

Exécute une canvas app sans Power Apps : charge ses sources, type ses formules, les évalue sur l'interpréteur Power Fx, avec des données en mémoire ou en direct. Assembly `pp-canvas` (.NET 10, espace de noms `PpCanvas`), `engine/src/`.

Dépendances : Power Fx 1.8.1 (internes publicisés par Krafs.Publicizer), `YamlDotNet`, `Azure.Identity`, ASP.NET Core (runtime de dev seulement), le catalogue `reference/*.json` embarqué — détail et couplages (pp-toolkit, Dataworld, services Microsoft, front, outillage) : [dependencies](dependencies.md). [Retour](README.md)

## Flux

```
Src/*.pa.yaml + libraries/<Lib> + *.msapr ──Loading──▶ CanvasApp (Model)
tests/                  ──Testing──▶ AppTests : suites, RunContext (données, connecteurs, utilisateur)
CanvasApp + scripts     ──Typing (AppTypes)──▶ Config, Globals, Contexts, Tables
Runtime(app, scripts, RunContext)  : évalue chaque formule, valeurs en cache avec leurs dépendances (Execution)
                                     ◀── Data : ITableStore, IConnectorService
TestRunner ──▶ SuiteReport ──▶ console (Program) / JUnitReport
Apps.LoadAsync(chemin) ──▶ CanvasApp + RunContext   (CLI, ou page via AppRegistry)
DevServer ──WebSocket /ws/<id>──▶ DevSession : un Runtime par UI, événements ──▶ Runtime ──▶ Publication ──▶ JSON
```

## Modules

| Module | Dossier / fichiers | Doc |
|---|---|---|
| Modèle | `Model/` | [model](engine/model.md) |
| Chargement | `Loading/` | [loading](engine/loading.md) |
| Catalogue des contrôles | `reference/` (à la racine de `canvas/`, embarqué) | [reference](engine/reference.md) |
| Typage | `Typing/` | [typing](engine/typing.md) |
| Runtime (noyau, réactivité) | `Execution/Runtime.cs`, `Runtime.{Recalc,Publish,Events,Layout}`, `Lines`, `ControlRecord`, `FormulaRewriter`, `Runtime.Functions` | [runtime](engine/runtime.md) |
| Contrôles | `Execution/Runtime.{Controls,Galleries,Forms,Components,Timers}` | [controls](engine/controls.md) |
| Tables | `Execution/Runtime.{Data,Tables}` | [tables](engine/tables.md) |
| Délégation | `Execution/Runtime.Delegation` | [delegation](engine/delegation.md) |
| Connecteurs | `Loading/Wadl`, `Typing/ConnectorFunction`, `Execution/Runtime.Connectors`, `Data/{IConnectorService,ConnectorClient}` | [connectors](engine/connectors.md) |
| Sources de lignes | `Data/` | [stores](engine/stores.md) |
| Tests et CLI | `Testing/`, `Program.cs`, `Apps.cs` | [testing](engine/testing.md) |
| Langue des messages | `I18n.cs`, `en.json` | [conventions](#conventions) |
| Runtime de dev | `Hosting/` | [hosting](engine/hosting.md) |

Tests du moteur lui-même : `engine/tests/` (xUnit), décrits dans [testing](engine/testing.md#tests-du-moteur).

## Power Fx open source

- **Fourni** : `Engine` / `RecalcEngine` (parseur, typage, évaluation ; `RecalcEngine` recalcule aussi les formules quand leurs dépendances changent, non utilisé ici), fonctions de données (`Set`, `Collect`, `ClearCollect`, `Patch`, `Clear` ; son `Remove` refuse une table et `RemoveFlags.All` : le runtime le remplace), regex et JSON (à activer dans la config), valeurs (`RecordValue`, `TableValue`… : de simples conteneurs sans réseau, une table Dataverse est un `TableValue` en mémoire).
- **Non fourni** : fonctions canvas (effets sur l'environnement : `Navigate`, `Notify`, `Reset`, `SubmitForm`…), rendu des contrôles. `Microsoft.PowerFx.Connectors` (client OData / HTTP vers de vrais services, sans mode local) n'est pas utilisé : une source locale se branche par `TableValue`.

## Dépendances entre couches

- `Model` : aucune dépendance. Produit par `Loading`, lu par tous.
- `Loading` : dépend de `Model` seulement.
- `Data` : dépend de `Model` seulement.
- `Typing` : dépend de `Model`. Déclare `ICanvasHost` et `IConnectorHost`, que `Runtime` implémente.
- `Execution` : dépend de `Model`, `Typing`, `Data`.
- `Testing` : dépend de tout ; `Program` assemble.
- `Hosting` : dépend de `Execution`, `Loading` et `Model`, et passe par `Apps` (racine) pour charger. Seule couche qui suppose un hôte (réseau, horloge réelle) : le moteur n'en suppose aucun.

## Points d'extension entre couches

| Interface | Déclarée dans | Implémentée par |
|---|---|---|
| `ICanvasHost` | `Typing/CanvasLibrary` | `Runtime` : exécute les fonctions canvas |
| `IConnectorHost` | `Typing/ConnectorFunction` | `Runtime.Connectors` |
| `ITableStore` | `Data/ITableStore` | `MemoryStore`, `DataverseStore`, `TabularStore` |
| `IConnectorService` | `Data/IConnectorService` | `SimulatedConnectors`, `ConnectorClient` |
| `RunContext.Store`, `.Connectors` | `Execution/Runtime` | fournis par `Program` (`--env`) ou `Testing` |
| `ITracer` | Power Fx | `Runtime` (`Trace`) |

## Conventions

- Modèle en `record` immuables ; noms logiques partout, noms d'affichage résolus au typage.
- Formules en syntaxe en-US (sources `pa.yaml`), quelle que soit la locale.
- Locale de l'app (`Runtime.Culture`) : celle de l'évaluation (`Language()`, `Text`, `Value`, `Calendar.*`) et des valeurs converties en texte ; dans le runtime de dev, fr-FR ou en-US selon le navigateur ([hosting](engine/hosting.md#session)), sinon fr-FR, la locale des relevés.
- Messages en français ou en anglais (`I18n.cs`) : `T($"…")`, dont la clé est le texte français écrit dans le code, l'anglais venant de `en.json` (embarqué) ; messages de Power Fx dans la même langue (`ErrorCulture`). Langue : `CultureInfo.CurrentUICulture`, française ou sinon anglaise ; fixée au démarrage par `PP_LANG` (`fr`, `en`), sinon par le système, et dans le runtime de dev par la langue du navigateur ([hosting](engine/hosting.md#session)). Restent en français, quelle que soit la langue, les textes relevés dans Power Apps que l'app lit (« Le champ « X » est obligatoire. », erreurs réseau notifiées) : leur version anglaise est à relever. `node scripts/i18n-test.mjs` vérifie que chaque texte est traduit (`--write` ajoute les manquants à `en.json`).
- Fonctions du runtime seulement : préfixe `__` (`__Set`, `__Track`, `__Query`, `__Aggregate`).
- Erreur d'une source (écriture refusée, appel de connecteur) : `RejectedException`, rendue en erreur Power Fx par le runtime, comme une panne du réseau. Toute autre exception est une panne du moteur : rendue elle aussi en erreur pour ne pas arrêter l'app, mais gardée dans `Runtime.Faults` (typage compris, `AppTypes.Faults`) — le cas de test échoue (« panne du moteur »), le runtime de dev l'écrit au journal.
- Chargement : toutes les erreurs de données de test levées ensemble, avec fichier et ligne (`InvalidDataException`).

## Où toucher pour…

| Besoin | Endroit |
|---|---|
| Fonction canvas | `Typing/CanvasLibrary.Functions` (signature), `Runtime.InvokeAsync` / `InvokeMoreAsync` (effet) |
| Propriété d'un contrôle | `reference/controls.json` (type, défaut), `Runtime.ComputePropertyAsync` (valeur calculée) |
| État lu par une propriété (cache, dépendances, UI à l'écoute) | `Runtime.Recalc` : atome lu (`Track`) et écrit (`Invalidate`) |
| Comportement d'un contrôle de saisie ou de liste | tables `Inputs` et `Selections` de `Runtime.Controls` |
| Formule acceptée par Studio, refusée par le moteur | `FormulaRewriter` (exécution), `StudioEngine` (typage) |
| Type de colonne | `Model.Column`, `Msapr.ColumnType` / `Cdp.Column`, `Types.Record`, `Runtime.Data` (`Value`, `Raw`), `TestData.Convert`, stores |
| Fonction déléguée | `Runtime.Delegation` : `Rewriter.Visit`, `Builder` |
| Nouvelle source de lignes | `ITableStore` + classe dans `Data/`, branchée par `RunContext.Store` |
| Option de la CLI | `Program.cs` (lecture), `Apps.cs` (effet sur le contexte) |
| Format de `tests/` | `TestLoader`, `TestData`, `ConnectorData` |

## Tenir la doc à jour

Règles communes — format d'une page, maison d'un fait, contenu : [docs](README.md#règles).

- Un fichier par module.
- Changement dans un module : mettre à jour son fichier, et la ligne « Où toucher pour… » si le point d'entrée change.
- Nouveau module : un fichier dans `docs/fr/engine/` et sa traduction dans `docs/en/engine/`, une ligne dans *Modules*.
