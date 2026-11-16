# Dépendances du moteur

Tout ce dont `engine/` dépend, et comment. Le moteur a une propriété qui commande le reste : **il ne suppose aucun hôte** — ni réseau vers une UI, ni fichiers, ni horloge réelle, ni processus. Tout ce qui entre ou sort passe par `RunContext` ([runtime](engine/runtime.md#runcontext)), et seule `Hosting/` suppose un hôte. Aucune dépendance n'est donc obligatoire à l'exécution : un moteur lancé sur des données de test ne touche ni réseau, ni service Microsoft, ni front. [Retour](README.md)

## D'un coup d'œil

| Dépendance | Nature | Obligatoire ? | Confinée à |
|---|---|---|---|
| Power Fx 1.8.1 (`Core`, `Interpreter`, `Json`) | paquet NuGet, MIT | oui, au cœur | `Typing/`, `Execution/` |
| Krafs.Publicizer 2.3.0 | paquet NuGet, build | oui (accès aux internes Power Fx) | `PpCanvas.csproj` |
| YamlDotNet 18.1 | paquet NuGet | oui, à la lecture | `Loading/`, `Testing/` |
| ASP.NET Core (Kestrel) | référence de framework | `dev` seulement | `Hosting/` |
| Azure.Identity 1.21.0 | paquet NuGet | mode direct (`--env`) seulement | `Data/TokenHandler.cs` |
| `reference/*.json` (hors `icons-rendered.json`, relevé source des icônes du front) | ressources embarquées (copies : pp-toolkit, `microsoft/fluentui`) | oui, au chargement et au typage | `Loading/Catalog.cs`, `Typing/BrandPalette.cs` |
| `en.json` | ressource embarquée | oui, pour les messages en anglais | `I18n.cs` |
| `frontend/react/dist` | ressource embarquée | `dev` seulement | `Hosting/WebAssets.cs` |
| Node.js / Vite | build du front, jamais lancé par le moteur | non | `frontend/react`, `publish.mjs` |
| SDK .NET 10 | outil de build | oui (sauf binaire publié) | — |
| pp-toolkit | formats et artefacts, aucun code | indirect | voir [§ pp-toolkit](#pp-toolkit) |
| Dataworld (`database/`) | protocole OData, aucun code | non (`--dataverse`) | `Data/DataverseStore.cs` |
| Services Microsoft | HTTP, aucun code | non (`--env`) | `Data/` |
| Front React | protocole WebSocket, aucun code | non | `Hosting/DevSession.cs` |
| xUnit 2.9.3 | paquet NuGet | tests seulement | `engine/tests/` |

## Paquets NuGet

`engine/src/PpCanvas.csproj`, .NET 10, assembly `pp-canvas`, espace de noms `PpCanvas`.

| Paquet | Version | Usage |
|---|---|---|
| `Microsoft.PowerFx.Core` | 1.8.1 | parseur, typage, `DType`, IR, liaison |
| `Microsoft.PowerFx.Interpreter` | 1.8.1 | `RecalcEngine`, évaluation, valeurs (`RecordValue`, `TableValue`), fonctions de données |
| `Microsoft.PowerFx.Json` | 1.8.1 | `ParseJSON`, objet non typé des réponses de connecteurs |
| `Krafs.Publicizer` | 2.3.0 | rend publics les internes des trois précédents (`PrivateAssets=all`, build seulement) |
| `YamlDotNet` | 18.1 | lecture de `Src/*.pa.yaml`, `tests/*.yaml`, `tests/data/*`, `tests/connectors/*` |
| `Azure.Identity` | 1.21.0 | `DefaultAzureCredential`, jetons OAuth du mode direct |
| `Microsoft.AspNetCore.App` | (framework) | Kestrel, WebSocket, HTTP de l'hôte — runtime de dev seulement |

`InternalsVisibleTo PpCanvas.Tests`.

### Ce qui n'est pas utilisé

- **`Microsoft.PowerFx.Connectors`** (client OData/HTTP vers de vrais services) : volontairement écarté. Les sources se branchent par `ITableStore` ([stores](engine/stores.md)), ce qui garde la main sur la délégation et permet le mode simulé.
- **Le recalcul de `RecalcEngine`** : `SetFormula` n'est pas appelé. Power Fx ne connaît que des noms de premier niveau — ni ligne de galerie, ni instance de composant, ni état de contrôle — ; le runtime suit ses propres dépendances ([réactivité](engine/runtime.md#réactivité)). L'`Engine` ne sert qu'à exposer les fonctions implémentées.

### Power Fx et ses internes

`Krafs.Publicizer` ouvre les internes de `Core`, `Interpreter` et `Json`. C'est ce qui permet de déclarer les fonctions canvas au typage (`Typing/CanvasLibrary`, `Typing/ConnectorFunction`), d'intercepter l'IR pour la délégation (`Execution/Runtime.Delegation`) et de construire des tables locales.

**Surface mesurée** : retirer les `<Publicize>` du `.csproj` donne 264 erreurs de compilation sur **26 types internes**.

| Famille | Types | Usage |
|---|---|---|
| IR, délégation | `IntermediateNode`, `IRTransform`, `RewritingIRVisitor<,>`, `CallNode`, `BinaryOpNode`, `BinaryOpKind`, `ScopeAccessNode`, `ScopeSymbol` | `Execution/Runtime.Delegation` : formule → requête déléguée |
| Typage, valeurs | `DType`, `DKind`, `TexlBinding`, `BuiltinFunction`, `FilterFunctionBase`, `CheckTypesContext`, `ParseUserDefinitionResult`, `TexlStrings`, `InMemoryTableValue` | `Typing/`, `Execution/Runtime.Data`, `Runtime.Tables` : fonctions canvas, types, tables locales |
| Résolution de noms | `INameResolver`, `NameLookupInfo`, `IErrorContainer`, `ComposedReadOnlySymbolTable` | `Typing/AppTypes` : les éléments de l'app en symboles Power Fx |
| Intégration hôte | `IExternalControl`, `IExternalControlTemplate`, `IExternalEntity`, `IExternalOptionSet`, `IExternalRule` | `Typing/StudioEngine`, `AppTypes` : le contrat « hôte canvas » |

S'y ajoute `RecordValue.TryGetField` / `TryGetFieldAsync`, `protected` en surface publique et substitués avec une accessibilité élargie par `ControlRecord`, `LinkedRecord` et `RecordView` : le mécanisme « un contrôle est une valeur Power Fx » ne compile pas non plus sans les internes.

**Version 1.8.1 figée.** Le couplage porte sur des détails d'implémentation : une montée de version est un chantier, pas un bump — d'autant que les écarts connus avec Studio sont relevés et contournés (par exemple `Patch` d'une ligne introuvable réussit sans rien écrire, [support](support.md)). La rétrocompatibilité de Power Fx est excellente : le risque n'est pas la casse, c'est de prendre du retard. La version est la propriété `PowerFxVersion` du `.csproj` ; `scripts/powerfx-latest.sh` (CI, chaque lundi) joue les tests avec la dernière publiée sur nuget.org pour mesurer l'écart. Rendre ces membres publics dans un fork, ou upstreamer la famille `IExternal*` et le hook `IRTransform`, est au [ROADMAP](../../ROADMAP.md#plus-tard).

## Ressources embarquées

Trois jeux de fichiers sont compilés dans l'assembly et lus en mémoire — rien n'est lu du disque à l'exécution.

| Ressource | Nom logique | Lu par |
|---|---|---|
| `reference/controls.json`, `reference/app-screen.json` | `reference/<nom>` | `Loading/Catalog.cs` |
| `reference/hue-snapping.json` | `reference/<nom>` | `Typing/BrandPalette.cs` ([origine](engine/reference.md)) |
| `en.json` | `i18n/en.json` | `I18n.cs` |
| `frontend/react/dist/**` | `web/<chemin>` | `Hosting/WebAssets.cs` |

Le catalogue et le front sont des tables fermées (chemin → contenu) : aucune traversée de chemin n'est possible, un chemin inconnu répond « absent » (`Catalog` lève, `WebAssets` répond 404).

## pp-toolkit

**Aucune référence de code, aucun appel réseau, rien qui puisse manquer à l'exécution.** Cinq couplages, tous par format ou par artefact.

| # | Ce qui vient de pp-toolkit | Où c'est lu | Ce que ça conditionne |
|---|---|---|---|
| 1 | `reference/controls.json`, `reference/app-screen.json` — copies de `pp-toolkit/reference/controls/` | `Loading/Catalog` (embarqué) | Types et défauts des propriétés des 113 contrôles, d'`App` et de `Screen` : le typage de toute app |
| 2 | Layout de projet `libraries/<Lib>/Src/Components/*.pa.yaml` | `Loading/AppLoader.LibraryRoots`, défaut `<app>/../../libraries`, sinon `--libraries` | Composants de bibliothèque : typage et exécution. Introuvable → instances opaques, sans erreur |
| 3 | Format des données de test `tests/data/*.yaml`, `*.csv` — format de `pp data`, spec `docs/fr/data.md` | `Testing/TestData` | Alimentation des tables en mémoire |
| 4 | Format des tests Test Studio `tests/*.yaml` — spec `docs/fr/tests.md` | `Testing/TestLoader` | Commande `test`, rapport JUnit, CI. Extensions locales : `_app.yaml`, `_runtime.yaml` |
| 5 | Fixtures `TestStudio`, `Dataverse` — copies d'apps pp-toolkit | `engine/tests/fixtures/apps/` | Couverture de test du moteur |

**Provenance du catalogue** : MCP `canvas-authoring` de Studio (`describe_control`) → `raw/*.md` → `scripts/controls-parse.mjs` (pp-toolkit) → copie ici. `app-screen.json` est écrit à la main, le MCP ne décrivant ni `App` ni `Screen`. Détail et régénération : [reference](engine/reference.md).

**Règle de correction.** Une propriété manquante ou mal typée se corrige à la source (pp-toolkit), pas dans la copie. Deux limites à cette règle :

- Régénérer demande SDK .NET 10 via `dnx` et une app ouverte dans Studio avec la coédition activée.
- Quand le MCP ne décrit rien, l'amont n'a rien à donner : la correction est alors locale. Le vocabulaire des types est déjà étendu dans ce cas (`Table(Value: Number)` pour `App.SizeBreakpoints`, compris par `Typing/Types.Property`).

**Autres liens** : le moteur est un fork du runtime de tests de pp-toolkit (commit `8534f58`, novembre 2026), les deux évoluent séparément ; l'export d'app hors solution (écriture de `manifest.json` + `.msapp`) reste à produire côté pp-toolkit, la lecture étant faite ici ; un instantané se trouve dans `_upstream/pp-toolkit/`, et `pa-cli/src/pa_cli/licensing.py` sert de référence pour les questions de licence.

## Dataworld (`database/`)

Service local séparé sur SQLite qui répond comme la Web API Dataverse. **Zéro référence de code entre les deux** : le runtime utilise son `DataverseStore` habituel, pointé par `--dataverse <url>`.

- Contrat partagé : protocole OData v4 sur `/api/data/v9.2/` et sémantique d'erreur Dataverse. Aucune authentification côté Dataworld (adresse locale : aucun jeton).
- Format partagé : le `.msapr`. Dataworld en tire le schéma des tables, le runtime en tire le typage ([loading](engine/loading.md)).
- Dataworld sert aussi de **référence de relevé** pour la sémantique des relations N-N, mesurée contre lui ([stores](engine/stores.md#relations-n-n)).
- **Une limite du runtime vient de Dataworld** : ni `$expand` d'une navigation N-N, ni filtre lambda (`any` / `all`) — d'où un filtre sur une colonne N-N non délégable ici (Power Apps le délègue-t-il ? à relever) ([délégation](engine/delegation.md)).
- Port par défaut 5555. Dataworld se pilote aussi par pp-toolkit (`pp data`), les deux dépendances se recoupent.

## Services Microsoft

Tous optionnels, atteints seulement en **mode direct** (`--env <url>`). Aucun SDK métier : `HttpClient`. La Web API Dataverse est documentée ; l'API Power Apps et l'API Hub ne le sont pas publiquement (adresses et formes relevées sur Studio et le player) et peuvent changer sans préavis.

| Service | Adresse | Usage |
|---|---|---|
| Dataverse | `<org>.crm.dynamics.com/api/data/v9.2/` | tables, écritures, relations N-N, métadonnées (`Data/Dataverse.cs`, `DataverseStore.cs`) |
| API Power Apps | `service.powerapps.com` | `primaryRuntimeUrl` d'une API de connecteur, connexions de l'environnement (`Data/Connections.cs`) |
| API Hub | `apihub.azure.com` | appels des connecteurs d'action et tabulaires (`Data/ConnectorClient.cs`, `TabularStore.cs`) |
| Entra ID | via `DefaultAzureCredential` | jetons OAuth (`Data/TokenHandler.cs`) |

**Authentification** : `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` en CI ; session `az` en dev. Jeton gardé jusqu'à 5 minutes avant expiration. En CI, un utilisateur d'application n'a pas de connexion OAuth pour les connecteurs d'action ([support](support.md)).

**Connecteurs tabulaires** : SharePoint en OData v3, SQL Server et Excel en OData v4 — même `TabularStore`, deux dialectes ([stores](engine/stores.md#tabularstore)).

**Formats d'entrée Microsoft** : les quatre formes d'app du chargeur ([loading](engine/loading.md#formes-dune-app)), le `.msapr` et la WADL des connecteurs. Le runtime en est lecteur, pas producteur.

**Contraintes connues** : opérations de connecteur à corps binaire non prises en charge ([support](support.md#connecteurs)) ; en direct, les données ne sont pas remises à zéro entre les cas ([tests](tests.md#exécution)) ; brancher Dataverse en direct entraîne une facturation à la capacité côté client ([ROADMAP](../../ROADMAP.md#et-autour-prospectif)).

## Front

**Le moteur ne dépend pas du front.** Le lien est un protocole JSON sur WebSocket, documenté comme contrat pour tout consommateur ([protocole](protocol.md)) — un second front (htmx + Web Components Fluent) est prévu au [ROADMAP](../../ROADMAP.md#plus-tard) sans changement du moteur.

- **À l'exécution** (`dev` seulement) : les messages du [protocole](protocol.md). Le front ne calcule rien, n'a pas de catalogue, n'anticipe aucun état.
- **Au build** : `frontend/react/dist` est embarqué sous `web/…` s'il existe — le moteur ne le construit jamais (pas de npm dans son build). Commodité de distribution, pas dépendance d'exécution ; `node publish.mjs` construit le front avant de publier pour garantir un embarqué à jour, `-p:IncludeFrontend=false` l'exclut ([hosting](engine/hosting.md#front-servi)).
- **En dev du front** : Vite (port 5173) sert la page et proxie `/ws`, `/app`, `/fs`, `/media` vers le moteur (port 5180) — deux voies, une seule origine pour le front.

Les dépendances propres au front (React 19, Fluent UI v9, Vite, Vitest) sont décrites dans [frontend](frontend.md).

## Build et outillage

| Outil | Requis pour | Contournable ? |
|---|---|---|
| SDK .NET 10 | compiler, `dotnet run`, `dotnet test` | non, sauf avec le binaire publié |
| Node.js + npm | construire le front | oui : le build du moteur ne lance jamais npm ; sans `dist`, `dev` démarre et dit quoi construire ([hosting](engine/hosting.md#front-servi)) |
| `npm install` / `npm run build` | front | à la main dans `frontend/react`, ou `node publish.mjs` (release) |

**Publication** : `node publish.mjs` construit le front puis publie le binaire qui l'embarque (`--no-front` : sans front, sans npm) ; `dotnet publish engine/src -c Release` publie tel quel (le `dist` existant est embarqué, `-p:IncludeFrontend=false` pour l'exclure). Binaire autonome single file, self-contained, compressé, symboles embarqués, ~52 Mo sur win-x64. RID de la machine par défaut, `-r <rid>` pour une autre cible.

**Trimming désactivé** : Power Fx, YamlDotNet et Publicizer passent par la réflexion. Sa réouverture ciblée reste à tenter ([ROADMAP](../../ROADMAP.md#distribution)).

## Tests du moteur

`engine/tests/PpCanvas.Tests.csproj`, référence de projet vers `../src/PpCanvas.csproj` (qui déclare `InternalsVisibleTo PpCanvas.Tests`).

| Paquet | Version |
|---|---|
| `xunit` | 2.9.3 |
| `xunit.runner.visualstudio` | 3.1.4 |
| `Microsoft.NET.Test.Sdk` | 17.14.1 |

Fixtures dans `engine/tests/fixtures/` : 12 apps dépaquetées, un `.msapp` seul, un dossier d'export et son `.zip`, et les bibliothèques de composants — copiées à la sortie. Les tests en direct (`DataverseTests`, `SharePointTests`, `TabularTests`, `DataverseN2NTests`, `Live.cs`) appellent de vrais services ou Dataworld et sont exclus par défaut ([testing](engine/testing.md#tests-du-moteur)).

## Dépendances internes entre couches

Rappel du graphe, vérifié sur les `using` — détail et points d'extension dans [engine](engine.md#dépendances-entre-couches).

```
Model  (aucune dépendance)
  ↑
Loading → Model            Data → Model            Typing → Model
                             ↑                         ↑
              Execution → Model, Typing, Data ─────────┘
                 ↑
    Hosting → Execution, Loading, Model
    Testing → tout (Loading, Typing, Execution, Data, Model)
                 ↑
              Program
```

`Apps.cs` (racine, partagé par la CLI et par `Hosting/AppRegistry`) dépend de `Loading`, `Testing`, `Data`, `Execution` et `Model` : c'est la voie de chargement unique décrite dans [hosting](engine/hosting.md#http-de-lhôte).

`Hosting/` est la seule couche qui suppose un hôte (réseau, horloge réelle). C'est ce qui rend le runtime WASM en production possible sans refonte ([ROADMAP](../../ROADMAP.md#plus-tard)) : `Azure.Identity` y serait remplacé par MSAL.js, et les médias servis autrement que par `GET /media/<id>/<nom>`.

## Ajouter ou remplacer une dépendance

| Besoin | Où |
|---|---|
| Nouvelle source de lignes | classe `ITableStore` dans `Data/`, branchée par `RunContext.Store` — aucune dépendance ajoutée au moteur |
| Nouveau transport de connecteur | implémentation d'`IConnectorService`, fournie par `RunContext.Connectors` |
| Nouveau front | second consommateur du [protocole](protocol.md) — le moteur ne change pas |
| Nouvelle condition déléguée | `Condition` dans `Data/TableQuery.cs` + traduction dans les **trois** stores (`MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter`), qui doivent rester équivalents ([stores](engine/stores.md#étendre)) |
| Nouveau type de colonne | conversions lecture/écriture dans chaque store, plus les six autres endroits listés dans [engine](engine.md#où-toucher-pour) |
| Nouvelle propriété de contrôle | corriger le catalogue à la source (pp-toolkit), pas dans la copie ([reference](engine/reference.md)) |
| Nouveau format d'entrée d'app | `Loading/`, puis `Apps.LoadAsync` — la CLI, `dev <app>`, le panneau d'exploration et le dépôt partagent cette voie |
| Monter Power Fx de version | prévoir le chantier : 26 types internes utilisés (tableau ci-dessus), plus l'accessibilité de `RecordValue.TryGetField`, et les écarts de comportement avec Studio à re-relever |
