# Dépendances de l'hôte

Tout ce dont `engine/` dépend, et comment. L'hôte n'a plus qu'une dépendance qui commande le reste : **le moteur vient d'un paquet**, [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas). Rien de la sémantique canvas n'est écrit ici : l'hôte branche les ports de la lib (`RunContext`, `ITableStore`, `IConnectorService`, `IChoiceValues`) sur de vraies capacités d'hôte — réseau, fichiers, serveur, format de sortie — et sert une UI. [Retour](README.md)

## D'un coup d'œil

| Dépendance | Nature | Obligatoire ? | Confinée à |
|---|---|---|---|
| `Pp.Canvas` 0.1.2 | paquet NuGet (feed Forgejo), MIT | oui, c'est le moteur | `PpCanvas.csproj` |
| `Pp.Canvas.Fixtures` 0.1.2 | paquet de contenu (feed Forgejo) | tests seulement | `engine/tests/` |
| `Pp.PowerFx.*` 1.8.1-pp.2, `YamlDotNet` | transitifs de la lib | oui, par elle | — (aucune référence directe ici) |
| `Azure.Identity` 1.21.0 | paquet NuGet | mode direct (`--env`) seulement | `Data/TokenHandler.cs`, `Apps.cs` |
| ASP.NET Core (Kestrel) | référence de framework | `dev` seulement | `Hosting/` |
| feed Forgejo | source NuGet (`nuget.config`) | oui, au restore | voir [§ Le feed](#le-feed-forgejo) |
| `en.json` | ressource embarquée | oui, pour les messages en anglais de l'hôte | `I18n.cs` |
| `frontend/react/dist` | ressource embarquée | `dev` seulement | `Hosting/WebAssets.cs` |
| Node.js / Vite | build du front, jamais lancé par l'hôte | non | `frontend/react`, `publish.mjs` |
| SDK .NET 10 | outil de build | oui (sauf binaire publié) | — |
| Dataworld | protocole OData, aucun code | non (`--dataverse`) | `Data/DataverseStore.cs` |
| Services Microsoft | HTTP, aucun code | non (`--env`) | `Data/` |
| Front React | protocole WebSocket, aucun code | non | `Hosting/DevSession.cs` |
| xUnit 2.9.3 | paquet NuGet | tests seulement | `engine/tests/` |
| pp-toolkit | formats et référence de licence, aucun code | non | voir [§ pp-toolkit](#pp-toolkit) |

## Le feed Forgejo

`nuget.config` (racine du dépôt) déclare deux sources et une table de correspondance : `nuget.org` pour tout, le feed Forgejo de `gdelaunay` pour `Pp.*` seul. Sans accès à ce feed, rien ne se restaure : ni build, ni tests. Les paquets du dépôt n'existent que là — pas de publication sur nuget.org.

**Versions épinglées.** `Pp.Canvas` et `Pp.Canvas.Fixtures` sont référencés en version exacte (`[0.1.4]`), jamais en plage : une nouvelle version — y compris un correctif `-pp` ou `-patch` du feed — passe par une revue du diff de la lib, puis un bump explicite ici. Les deux paquets portent le même numéro (gate de release unique côté lib).

**Contrat de nom.** La lib et le fork ouvrent leurs internes aux assemblies `pp-canvas-runtime` et `PpCanvas.Tests` (`InternalsVisibleTo`) : renommer l'exe ou le projet de tests casse l'accès, c'est un changement d'API de la lib.

## Paquets NuGet

`engine/src/PpCanvas.csproj`, .NET 10, assembly `pp-canvas-runtime`, espace de noms `PpCanvas`.

| Paquet | Version | Usage |
|---|---|---|
| `Pp.Canvas` | `[0.1.4]` | moteur : chargement, typage, évaluation réactive, Test Studio, catalogue embarqué |
| `Azure.Identity` | 1.21.0 | `DefaultAzureCredential`, jetons OAuth du mode direct |
| `Microsoft.AspNetCore.App` | (framework) | Kestrel, WebSocket, HTTP de l'hôte — runtime de dev seulement |

`InternalsVisibleTo PpCanvas.Tests`. `PpCanvas.Tests` ajoute `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk` 17.14.1 et `Pp.Canvas.Fixtures` `[0.1.2]`.

**Ce que l'hôte ne fait pas** : il ne publicise rien (Krafs.Publicizer n'est pas ici) et ne référence pas Power Fx directement — l'accès aux internes du moteur Power Fx est une affaire de la lib et du [fork](https://forgejo.gdelaunay.fr/gdelaunay/pp-power-fx), détaillé dans ses dépendances à elle.

## Ressources embarquées

Deux jeux de fichiers sont compilés dans l'assembly et lus en mémoire — rien n'est lu du disque à l'exécution.

| Ressource | Nom logique | Lu par |
|---|---|---|
| `en.json` (messages de l'hôte) | `i18n/en.json` | `I18n.cs`, additionné au catalogue de la lib au démarrage |
| `frontend/react/dist/**` | `web/<chemin>` | `Hosting/WebAssets.cs` |

Ce sont des tables fermées (chemin → contenu) : aucune traversée de chemin n'est possible, un chemin inconnu répond « absent » (`WebAssets` répond 404). Le catalogue des contrôles et la table d'ancrage du thème ne sont plus ici : la lib les embarque dans `Pp.Canvas.dll`.

## Le catalogue vient du paquet

Le catalogue a suivi le moteur : **aucune copie n'est maintenue ici**. `Pp.Canvas` le livre par deux voies :

| Voie | Contenu | Lu par |
|---|---|---|
| ressource embarquée dans `Pp.Canvas.dll` | `reference/controls.json`, `reference/app-screen.json`, `reference/hue-snapping.json` | le moteur (`Loading/Catalog`, `Typing/BrandPalette`) |
| fichiers libres (`contentFiles`, copiés dans la sortie du projet) | `reference/controls.json`, `reference/app-screen.json`, `reference/studio/insert-pane.json` | les tests de conformance du front (`catalog.test.ts`, `render.test.tsx`, par `catalog-file.ts`) ; le volet Insérer de Studio pour un futur éditeur |

La voie fichier existe parce que Node ne lit pas une ressource embarquée : `npm test` construit d'abord le projet qui référence `Pp.Canvas` (script `pretest`), qui restaure le paquet, puis lit `<sortie>/reference/controls.json`. `PP_CANVAS_CATALOG` en donne un autre chemin (autre configuration de build, autre machine).

## pp-toolkit

**Aucune référence de code, aucun appel réseau, rien qui puisse manquer à l'exécution.**

- Les formats que lit l'hôte (sources `pa.yaml`, `.msapr`, WADL, `tests/`) sont lus **par la lib** ; leur couplage à pp-toolkit est documenté avec elle.
- Les fixtures d'app et de bibliothèques de composants viennent du paquet `Pp.Canvas.Fixtures` : la source est le dépôt de la lib.
- `pa-cli/src/pa_cli/licensing.py` du dépôt amont sert de référence pour les questions de licence ([README racine](../../../README.md)).

**Provenance** : le moteur a été extrait de ce dépôt dans `pp-canvas` (novembre 2026), où il évolue seul ; l'hôte et la lib ont le même auteur, mais deux dépôts, deux CI et deux publications.

## Dataworld (service externe)

Service local séparé sur SQLite qui répond comme la Web API Dataverse. Il a son dépôt, [`pp-dataworld`](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld) (outil .NET `Pp.Dataworld` sur le feed Forgejo), où vivent sa doc et ses tests : ce dépôt ne le construit plus et ne le joue plus. **Zéro référence de code entre les deux** : l'hôte utilise son `DataverseStore` habituel, pointé par `--dataverse <url>`.

- Contrat partagé : protocole OData v4 sur `/api/data/v9.2/` et sémantique d'erreur Dataverse. Aucune authentification côté Dataworld (adresse locale : aucun jeton).
- Format partagé : le `.msapr`. Dataworld en tire le schéma des tables, le moteur en tire le typage.
- Dataworld sert aussi de **référence de relevé** pour la sémantique des relations N-N, mesurée contre lui ([données](data.md#relations-n-n)).
- Dataworld ne traduit ni `$expand` d'une navigation N-N, ni filtre lambda (`any` / `all`) : sans conséquence, Studio refuse une colonne N-N dans une condition.
- Port par défaut 5555. Le contrat reste documenté ici ([données](data.md#relations-n-n)), mais les tests en direct de l'hôte tournent contre une instance que le développeur lance lui-même ([testing](testing.md#tests-de-lhôte)). Dataworld se pilote aussi par pp-toolkit (`pp data`).

## Services Microsoft

Tous optionnels, atteints seulement en **mode direct** (`--env <url>`). Aucun SDK métier : `HttpClient`. La Web API Dataverse est documentée ; l'API Power Apps et l'API Hub ne le sont pas publiquement (adresses et formes relevées sur Studio et le player) et peuvent changer sans préavis.

| Service | Adresse | Usage |
|---|---|---|
| Dataverse | `<org>.crm.dynamics.com/api/data/v9.2/` | tables, écritures, relations N-N, métadonnées (`Data/Dataverse.cs`, `DataverseStore.cs`) |
| API Power Apps | `service.powerapps.com` | `primaryRuntimeUrl` d'une API de connecteur, connexions de l'environnement (`Data/Connections.cs`) |
| API Hub | `apihub.azure.com` | appels des connecteurs d'action et tabulaires (`Data/ConnectorClient.cs`, `TabularStore.cs`) |
| Entra ID | via `DefaultAzureCredential` | jetons OAuth (`Data/TokenHandler.cs`) |

**Authentification** : `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` en CI ; session `az` en dev. Jeton gardé jusqu'à 5 minutes avant expiration. En CI, un utilisateur d'application n'a pas de connexion OAuth pour les connecteurs d'action.

**Formats d'entrée Microsoft** : les quatre formes d'app, le `.msapr` et la WADL des connecteurs — lus par la lib, ouverts par l'hôte ([README](../../README.md#lapp)). L'ensemble est lecteur, jamais producteur.

**Contraintes connues** : en direct, les données ne sont pas remises à zéro entre les cas ; brancher Dataverse en direct entraîne une facturation à la capacité côté client ([ROADMAP](../../ROADMAP.md#et-autour-prospectif)).

## Front

**L'hôte ne dépend pas du front pour tourner.** Le lien est un protocole JSON sur WebSocket, documenté comme contrat pour tout consommateur ([protocole](protocol.md)) — le front séparé en sera un second consommateur ([ROADMAP](../../ROADMAP.md#sortie-de-ce-dépôt)).

- **À l'exécution** (`dev` seulement) : les messages du [protocole](protocol.md). Le front ne calcule rien, n'a pas de catalogue, n'anticipe aucun état.
- **Au build** : `frontend/react/dist` est embarqué sous `web/…` s'il existe — l'hôte ne le construit jamais (pas de npm dans son build). Commodité de distribution, pas dépendance d'exécution ; `node publish.mjs` construit le front avant de publier pour garantir un embarqué à jour, `-p:IncludeFrontend=false` l'exclut ([hosting](hosting.md#front-servi)).
- **En dev du front** : Vite (port 5173) sert la page et proxie `/ws`, `/app`, `/fs`, `/media`, `/blob` vers le moteur (port 5180) — deux voies, une seule origine pour le front.

Les dépendances propres au front (React 19, Fluent UI v9, Vite, Vitest) sont décrites dans [frontend](frontend.md).

## Build et outillage

| Outil | Requis pour | Contournable ? |
|---|---|---|
| SDK .NET 10 | compiler, `dotnet run`, `dotnet test` | non, sauf avec le binaire publié |
| accès au feed Forgejo | restaurer `Pp.Canvas` | non : le moteur n'est pas dans ce dépôt |
| Node.js + npm | construire le front | oui : le build de l'hôte ne lance jamais npm ; sans `dist`, `dev` démarre et dit quoi construire ([hosting](hosting.md#front-servi)) |
| `npm ci` / `npm run build` | front | à la main dans `frontend/react`, ou `node publish.mjs` (release) |
| `node scripts/i18n-test.mjs` | vérifier les traductions (CI) | les textes non traduits sont ajoutés par `--write` |

**Publication** : `node publish.mjs` construit le front puis publie le binaire qui l'embarque (`--no-front` : sans front, sans npm) ; `dotnet publish engine/src -c Release` publie tel quel (le `dist` existant est embarqué, `-p:IncludeFrontend=false` pour l'exclure). Binaire autonome single file, self-contained, compressé, symboles embarqués, ~20 Mo sur win-x64. RID de la machine par défaut, `-r <rid>` pour une autre cible.

**Trimming partiel** (`TrimMode=partial`) : seul le framework est élagué. `Pp.Canvas`, le fork Power Fx, `YamlDotNet` et Azure, qui passent par la réflexion, sont gardés entiers (`TrimmerRootAssembly`), comme la sérialisation JSON par réflexion ; la suite de tests jouée sur le binaire publié en fait foi.

## Dépendances internes dans l'hôte

```
lib Pp.Canvas (Model, Loading, Typing, Execution, Testing, Data — ports)
      ↑
Program (CLI) ──▶ Apps (chargement) ──▶ Data (stores, connecteurs, jetons)
      │                                      ↑
      └──▶ Hosting (dev server) ─────────────┘
```

- `Apps.cs` est la voie de chargement unique : `Program` (`test`, `dev <app>`) et `Hosting/AppRegistry` (app ouverte depuis la page) passent par lui.
- `Data/` ne dépend que des types de la lib : il implémente ses ports.
- `Hosting/` est la seule couche qui suppose un réseau et un disque ; c'est aussi la seule à dépendre d'ASP.NET Core.
- Un nouveau consommateur du moteur (pp-studio, runtime WebAssembly) reprend `Apps.cs` et `Data/`, et remplace `Hosting/`.

## Ajouter ou remplacer une dépendance

| Besoin | Où |
|---|---|
| Nouvelle version du moteur | bump de `[0.1.2]` après lecture du diff de la lib, puis `dotnet test canvas/engine` et la suite en direct |
| Nouvelle source de lignes | classe dans `Data/` + branchement dans `Apps.LoadAsync` ([données](data.md#étendre)) |
| Nouveau transport de connecteur | implémentation d'`IConnectorService` fournie par `RunContext.Connectors` |
| Nouveau front | second consommateur du [protocole](protocol.md) — l'hôte ne change pas |
| Nouveau format d'entrée d'app | dans la lib ; ici, seulement `Apps.cs` et l'explorateur de dossiers |
| Paquet nouveau | `engine/src/PpCanvas.csproj` (runtime) ou `engine/tests/PpCanvas.Tests.csproj` (build), version épinglée, et une ligne ici |
