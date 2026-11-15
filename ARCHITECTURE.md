# Architecture de pp-runtimes

Deux runtimes locaux pour Power Platform, indépendants l'un de l'autre et sans service Microsoft obligatoire :

- **`canvas/`** : exécute une canvas app Power Apps (typage et évaluation des formules sur Power Fx open source), joue ses tests Test Studio en console ou en CI, et la rend dans un navigateur.
- **`database/`** (DataWorld) : service HTTP qui répond comme la Web API Dataverse, sur SQLite.

Les deux ne partagent aucun code : seulement un format (`.msapr`) et un protocole (OData `/api/data/v9.2/`).

```mermaid
flowchart LR
  app["app : Src/*.pa.yaml, .msapr, .msapp, tests/"] --> engine
  subgraph canvas
    engine["moteur pp-canvas (C#)"] -- "WebSocket /ws/<id>" --> front["front React (navigateur)"]
    front -- "HTTP /app, /fs, /blob" --> engine
  end
  engine -- "test : console, JUnit" --> ci[CI / terminal]
  engine -- "--dataverse (OData)" --> dw["DataWorld (SQLite)"]
  engine -- "--env (jetons Entra)" --> ms["Dataverse, API Power Apps, API Hub"]
  msapr[".msapr + data/*.yaml|csv"] --> dw
```

## canvas/

| Dossier | Rôle |
|---|---|
| `engine/src/` | moteur et CLI `pp-canvas` (.NET 10, assembly unique) |
| `engine/tests/` | tests xUnit du moteur, fixtures d'apps dans `fixtures/apps/` |
| `frontend/react/` | front Vite + React 19 + Fluent UI v9 |
| `reference/` | catalogue des contrôles (JSON), embarqué dans l'assembly |
| `docs/` | documentation de référence, une page par module |
| `dev.mjs`, `publish.mjs` | lanceurs : dev à chaud (moteur + Vite), publication du binaire |

### Moteur (`engine/src/`)

Chaîne : **charger → typer → évaluer**. Détail par module : [canvas/docs/engine.md](canvas/docs/engine.md).

| Module | Responsabilité |
|---|---|
| `Model/` | records immuables : `CanvasApp`, éléments, sources de données, connecteurs |
| `Loading/` | lecture des quatre formes d'app (dossier dépaqueté, `.msapp`, dossier d'export, `.zip`), du `.msapr`, du catalogue embarqué ; `Staging` pose les archives déposées dans `%TEMP%/pp-canvas-msapp/` |
| `Typing/` | inférence des types de toute l'app (`AppTypes`), fonctions canvas déclarées (`CanvasLibrary`), règles de Studio (`StudioEngine`) |
| `Execution/` | `Runtime` (classe partielle, 17 fichiers) : état de l'app, cache réactif des propriétés (`Runtime.Recalc`), fonctions à effets, contrôles, tables, délégation, publication vers une UI |
| `Data/` | sources de lignes derrière `ITableStore` (`MemoryStore`, `DataverseStore`, `TabularStore`) et connecteurs derrière `IConnectorService` ; jetons (`TokenHandler`) |
| `Testing/` | chargement des tests et données de test, `TestRunner`, rapport JUnit |
| `Hosting/` | runtime de dev : Kestrel (`DevServer`), registre des apps ouvertes, une `DevSession` par WebSocket |
| `Program.cs`, `Apps.cs` | CLI (`test`, `dev`) et point de chargement commun |

Points structurants :

- **Le moteur ne suppose aucun hôte** : tout ce qui entre ou sort (données, connecteurs, URL de médias, téléchargements) passe par `RunContext`. Seul `Hosting/` touche au réseau local.
- **Réactivité maison** : chaque propriété lue est une cellule gardée avec ses lectures (« atomes ») ; une écriture invalide les cellules dépendantes. `RecalcEngine` de Power Fx ne sert qu'à évaluer. L'option `Verify` recalcule tout sans cache et relève les écarts.
- **Internes de Power Fx** : `Krafs.Publicizer` rend publics les internes de Power Fx 1.8.1 (26 types utilisés). La version est figée.
- **Un `Runtime` n'est pas thread-safe** : `DevSession` traite les événements un à un ; `TestRunner` réutilise un runtime remis à zéro par cas.

### Runtime de dev et protocole

`pp-canvas dev` écoute `http://localhost:5180` (sans authentification, origine et hôte filtrés sur la boucle locale) :

| Route | Rôle |
|---|---|
| `GET /`, `GET /{chemin}` | front embarqué (table fermée de ressources) |
| `GET/POST /app`, `POST /app/upload`, `POST /app/{id}/reload`, `DELETE /app/{id}` | apps ouvertes : par chemin disque ou archive déposée |
| `GET /fs?path=` | explorateur de dossiers (noms seulement) |
| `/ws/{id}` | session : un `Runtime` par onglet |
| `GET /media/…`, `GET /image/…`, `GET/POST /blob/…` | médias de l'app, images de tables, fichiers déposés (en mémoire) |

WebSocket : le front envoie un événement numéroté (`seq` : `input`, `change`, `select`, `pick`, `sort`, `search`, `files`, `viewport`, `resize`, `heights`) ; le moteur répond par un lot (`ack`, `screen`, `props`, `rows`, `selected`, `texts`, `theme`, `focus`, `error`). Contrat complet : [canvas/docs/protocol.md](canvas/docs/protocol.md).

### Front (`frontend/react/src/`)

Le front projette l'état du moteur et n'évalue rien. `main.tsx` → `Host` (choix de l'app, `api.ts`) → `Store` + `Client` (WebSocket) → `App` → `render.tsx` → vues (`views/classic/`, `views/modern.tsx`, `views/fluent-v9.tsx`). Détail : [canvas/docs/frontend.md](canvas/docs/frontend.md).

## database/ (DataWorld)

`dataworld serve <app.msapr | dossier>… [--db] [--data] [--port]` écoute `http://localhost:5555`, sans authentification. Détail : [database/docs/database.md](database/docs/database.md).

| Module (`src/`) | Responsabilité |
|---|---|
| `Schema/` | tables lues dans les `.msapr` (`EntityMetadata`), fusion entre apps |
| `Storage/` | SQLite (une table par table Dataverse, métadonnées dans `_dataworld_tables`), collation sans casse ni accents, conversions de valeurs |
| `OData/` | `$filter`, `$select`, `$orderby`, `$top`, `$expand`, `$apply` traduits en SQL paramétré |
| `Api/` | routes, écritures (upsert, cascade, N-N), `EntityDefinitions`, `WhoAmI`, solutions |
| `Seed.cs` | données initiales YAML/CSV, chargées si la base est vide |

Une requête à la fois (verrou global). Le schéma est en lecture seule : il vient des `.msapr`.

## Données et services externes

| Mode | Option | Effet |
|---|---|---|
| Mémoire (défaut) | — | tables depuis `tests/data/`, connecteurs simulés par `tests/connectors/` ; aucun réseau |
| DataWorld ou Dataverse seul | `--dataverse <url>` | tables Dataverse lues et **écrites** à cette URL ; jeton `DefaultAzureCredential` sauf adresse locale |
| Environnement réel | `--env <url>` | tables, connecteurs tabulaires et d'action en direct (Dataverse, `api.powerapps.com`, API Hub) |

Aucun accès à un environnement réel sans l'une de ces deux options.

## Dépendances

| Brique | Dépendances |
|---|---|
| Moteur | Power Fx 1.8.1 (`Core`, `Interpreter`, `Json`), Krafs.Publicizer 2.3.0 (build), YamlDotNet 18.1, Azure.Identity 1.21, ASP.NET Core (framework) |
| Front | React 19, Fluent UI v9, DOMPurify ; Vite, Vitest, ESLint, TypeScript |
| DataWorld | Microsoft.Data.Sqlite 10, YamlDotNet 18.1, ASP.NET Core |
| Tests | xUnit, `Microsoft.AspNetCore.TestHost` (DataWorld) |

Inventaire et couplages (pp-toolkit, formats Microsoft) : [canvas/docs/dependencies.md](canvas/docs/dependencies.md).

## Build et livraison

| Besoin | Commande (depuis la racine) |
|---|---|
| Lancer une app | `dotnet run --project canvas/engine/src -- dev [app]` |
| Jouer ses tests | `dotnet run --project canvas/engine/src -- test <app>` |
| Front (obligatoire pour la page) | `cd canvas/frontend/react && npm install && npm run build`, puis recompiler le moteur |
| Dev à chaud | `node canvas/dev.mjs [app]` |
| Binaire autonome | `node canvas/publish.mjs` → `canvas/engine/src/bin/Release/net10.0/<rid>/publish/pp-canvas[.exe]` |
| DataWorld | `dotnet run --project database/src -- serve <app.msapr>` |
| Tests | `dotnet test canvas/engine`, `dotnet test database/DataWorld.slnx`, `npm test` dans `canvas/frontend/react` |

Le front construit (`dist/`) est embarqué dans l'assembly s'il existe au moment du build ; le moteur ne lance jamais npm. Pas de CI, pas de versionnage, pas de cible de publication.

Les tests marqués `LiveFact` ne tournent que si `PP_CANVAS_ENV` ou `PP_CANVAS_CONNECTORS_ENV` est défini : ils écrivent alors dans l'environnement visé.

## Par où commencer

1. [canvas/README.md](canvas/README.md) puis `Program.cs` → `Apps.LoadAsync` → `AppLoader.Load` → `AppTypes` → `Runtime.EvalAsync`.
2. Réactivité : `Execution/Runtime.Recalc.cs`, puis `Runtime.Publish.cs`.
3. Runtime de dev : `Hosting/DevServer.cs`, `DevSession.cs`, et côté front `client.ts`, `store.ts`, `render.tsx`.
4. DataWorld : `Api/WebApi.cs` (routage), `OData/Query.cs`, `Api/Writes.cs`.
5. Table « Où toucher pour… » de [canvas/docs/engine.md](canvas/docs/engine.md).
