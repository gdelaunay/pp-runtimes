# Runtime canvas

[English](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/canvas/README.en.md)

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source (MIT).

Projet indépendant, non affilié à Microsoft ni approuvé par Microsoft ; comportements relevés par observation, pour l'interopérabilité ([README racine](../README.md)).

Le runtime charge une app exportée (`Src/*.pa.yaml`, `*.msapr`), type ses formules comme Studio, et joue ses **tests Test Studio** dans un terminal ou une CI, avec des données de test en mémoire ou celles d'un environnement réel. Le runtime de dev sert sa page à un navigateur, y laisse choisir l'app à ouvrir, et lui en sert l'état par WebSocket, à la même origine ; suite : [ROADMAP](ROADMAP.md).

## Ce que ça fait

- Saisie, listes de choix, galeries (imbriquées), formulaires, composants locaux et de bibliothèque, timers, navigation, formules nommées, données d'exemple créées par Studio (`ComboBoxSample`).
- Tables Dataverse et connecteurs tabulaires (SharePoint, SQL Server, Excel) : cache, écritures, contraintes, lookups, relations, délégation.
- Connecteurs d'action (Office 365, personnalisés), simulés ou en direct.
- Fonctions canvas à effets (`Patch`, `Collect`, `SubmitForm`, `Navigate`, `Errors`, `Validate`…).
- Réactivité : valeurs des propriétés en cache avec leurs dépendances, `OnUpdate` pour une UI à l'écoute ([détail](docs/fr/engine/runtime.md#réactivité)).
- Rapport JUnit pour la CI.
- Rendu dans un navigateur (runtime de dev + front React) : écran courant, contrôles classiques et modernes ([liste](docs/fr/support.md)), clic, saisie et focus (`SetFocus`, tabulation, noms accessibles), thème de l'app, sous-fenêtre à l'échelle (Fixe) ou à sa taille (Réactif).

Chaque comportement est celui de Power Apps, relevé dans la doc Microsoft ou vérifié dans Studio : [détail et limites](docs/fr/support.md).

## Quickstart

`MonApp` est le chemin (depuis `canvas/`, ou absolu) d'une app : dossier **dépaqueté** (`Src/*.pa.yaml`, produit par `pac unpack`), `.msapp` exporté de Studio lu tel quel, dossier d'export classique ou son `.zip` ([format](#lapp)).

Faire tourner une app dans un navigateur (prérequis : SDK .NET 10 et Node.js) :

```
cd frontend/react && npm ci && npm run build && cd ../..   # front, une fois : il n'est pas dans Git
dotnet run --project engine/src -- dev                     # ou : dev MonApp, pour l'ouvrir directement
```

Le moteur sert sa page sur `http://localhost:5180` : sans app sur la ligne de commande, elle propose d'en ouvrir une — chemin collé, explorateur de dossiers, ou app déjà ouverte. Avec `dev MonApp`, l'app est ouverte au démarrage et la page l'affiche directement. Le front (`frontend/react/dist/`) est embarqué s'il existe au build ; le moteur ne le construit jamais. Sans front embarqué, `dev` démarre quand même et dit quoi construire. Pour travailler sur le front à chaud : `node dev.mjs` (moteur + Vite).

Jouer ses tests Test Studio (SDK .NET 10 seul) :

```
dotnet run --project engine/src -- test MonApp
```

## L'app

Une app est un dossier dépaqueté (`pac unpack monapp.msapp`) avec ses sources et ses tests ; le runtime lit aussi le `.msapp` tel quel et le dossier d'export classique — l'archive ne porte alors ni `tests/` ni `libraries/` :

```
MonApp/
  Src/*.pa.yaml            sources de Studio
  MonApp.msapr             (option) sources de données, connecteurs
  tests/
    projets.yaml           une suite par fichier
    data/projets.yaml      lignes de test
    connectors/*.yaml      réponses simulées
```

Les composants de bibliothèque d'une app sont lus dans `<app>/../../libraries/<Lib>/Src/Components/*.pa.yaml` (structure d'un projet pp-toolkit), ou dans le dossier de `--libraries`.

## Tests

```yaml
# tests/projets.yaml
Suite: Projets
Cases:
  - Name: Création
    Steps:
      - SetProperty(txtNom.Text, "Alpha")
      - Select(btnCreer)
      - Assert(CountRows(Projets) = 1)
```

```
Projets
  ✓ Création

1 réussi(s), 0 échoué(s)
```

Code de sortie : 0 tout réussi, 1 un cas échoue, 2 chargement impossible. Format des tests, données, réponses simulées, mode direct, CI : [docs/fr/tests.md](docs/fr/tests.md).

## Commandes

Prérequis : SDK .NET 10 (sauf pour le binaire publié). `…` = `dotnet run --project engine/src` (ou le binaire `pp-canvas`). Messages en français ou en anglais : `PP_LANG` (`fr`, `en`), sinon la langue du système ; la page suit celle du navigateur.

| Commande | Effet |
|---|---|
| `… -- test <app> --junit rapport.xml` | + rapport JUnit |
| `… -- test <app> --env https://<org>.crm.dynamics.com` | tables, listes et connecteurs en direct |
| `… -- test <app> --dataverse <url>` | tables Dataverse seules (environnement ou Dataworld local) |
| `… -- test <app> --libraries <dossier>` | composants de bibliothèque lus dans ce dossier |
| `… -- --version` | version du runtime |
| `… -- dev [<app>] [--port 5180]` | runtime de dev : sert le front construit sur `GET /` à la même origine que son HTTP et son WebSocket. Sans `<app>`, la page s'ouvre vide et « Changer d'app » pose le panneau d'exploration (`GET /fs` : dossiers et `.msapp`) pour ouvrir une app par son chemin (`POST /app`) ou la recharger (`POST /app/<id>/reload`), et glisser un `.msapp` ou un `.zip` d'export sur la page l'ouvre aussi (`POST /app/upload`, cache par empreinte) ; avec `<app>`, elle est ouverte au démarrage. Une UI par WebSocket (`/ws/<id>`), les médias de l'app sur `GET /media/<id>/<nom>` (`--env`, `--dataverse`, `--libraries` comme pour `test`, pour toute app ouverte ; `--front-port <n>` : front de développement admis comme origine) |
| `node dev.mjs [<app>]` | helper de dev : le moteur (`dev`, hot reload via `dotnet watch`) et le front à chaud (Vite, 5173, proxy vers 5180), arrêtés ensemble ; prérequis : Node.js |
| `node publish.mjs [--no-front]` | release : construit le front (dépendances installées par `npm ci` si elles manquent) puis publie le binaire autonome qui l'embarque, toujours à jour ; `--no-front` : publie sans front (pas de npm) ; les autres arguments passent à `dotnet publish` (`-r <rid>`…) |
| `cd frontend/react && npm run dev` | développement du front seul : serveur Vite sur `http://localhost:5173`, rechargement à chaud, proxy `/ws` vers le runtime de dev, à lancer avec `--front-port 5173` (`VITE_WS_URL` pour une autre URL) ; prérequis : Node.js |
| `dotnet test engine` | tests du moteur |
| `dotnet publish engine/src -c Release` | binaire autonome `pp-canvas` sans SDK : single file, self-contained, compressé, symboles embarqués (~52 Mo sur win-x64 ; non signé : sous Windows, le premier lancement attend l'analyse antivirus, ~15 s, puis ~2 s ; sans compression, 112 Mo et ~30 s), dans `engine/src/bin/Release/net10.0/<rid>/publish/` (RID de la machine, `-r <rid>` pour une autre cible) ; mêmes commandes : `pp-canvas test <app>`. Embarque le `dist` existant (`-p:IncludeFrontend=false` pour l'exclure) ; `node publish.mjs` le garantit à jour. Trimming désactivé : la réflexion de Power Fx, YamlDotNet et Publicizer l'interdit (le rouvrir, ciblé, reste à tenter) |
| `npm test` (dans `frontend/react`) | tests du front ([détail](docs/fr/frontend/testing.md)) |

## Architecture

```
  sources de l'app                      données
  Src/*.pa.yaml, .msapr, libraries    mémoire, Dataverse/Dataworld, connecteurs
                │                               │
                ▼                               ▼
    ┌──────────────────────────────────────────────────────────┐
    │            moteur pp-canvas : charger → typer → évaluer  │
    └───────────┬───────────────────────────┬──────────────────┘
                `test`                      `dev`
                │                           │
                ▼                           ▼
   tests Test Studio de l'app :   l'app dans un navigateur
   résultats en console           (front React, via WebSocket)
   (+ rapport JUnit pour la CI)
```

| Dossier | Rôle |
|---|---|
| `engine/` | moteur C# (.NET 10) et CLI `pp-canvas` : `Model`, `Loading`, `Typing`, `Execution`, `Data`, `Testing` |
| `reference/` | catalogue des contrôles (types et défauts des propriétés), extrait de Studio par pp-toolkit, embarqué dans le moteur ([origine](docs/fr/engine/reference.md)) |
| `frontend/` | front React (Vite, Fluent UI v9), construit à part, branché sur le runtime de dev ([protocole](docs/fr/protocol.md)) |
| `docs/` | documentation : `fr/` (référence), `en/` (traduction) |

Principes : valeurs des propriétés gardées en cache avec leurs dépendances, invalidées par les écritures (dépendances suivies par le runtime, pas par `RecalcEngine`), envoyées à l'UI qui écoute, types déduits de toutes les formules (Studio n'en déclare aucun), fonctions canvas déclarées au typage et exécutées par le runtime, sources de lignes interchangeables (`ITableStore`). Détail : [docs/fr/engine.md](docs/fr/engine.md).

## Documentation

| Page | Contenu |
|---|---|
| [docs/fr/tests.md](docs/fr/tests.md) | écrire les tests d'une app, lancer, mode direct, JUnit |
| [docs/fr/support.md](docs/fr/support.md) | ce qui est reproduit et rendu, limites par thème |
| [docs/fr/engine.md](docs/fr/engine.md) | architecture du moteur, un fichier par module |
| [docs/fr/frontend.md](docs/fr/frontend.md) | architecture du front, un fichier par module |
| [docs/fr/protocol.md](docs/fr/protocol.md) | messages entre le runtime de dev et le front |
| [docs/fr/dependencies.md](docs/fr/dependencies.md) | dépendances du moteur : paquets, pp-toolkit, Dataworld, services Microsoft, front |
| [docs/fr/references.md](docs/fr/references.md) | sources externes : Power Fx chez Microsoft, player observé, Fluent UI, pp-toolkit |
| [docs/fr/fluent-theme-calcul.md](docs/fr/fluent-theme-calcul.md) | le calcul de thème Fluent porté par le moteur, confronté au player |
| [ROADMAP.md](ROADMAP.md) | suite du projet |

## Limites principales

- Une app s'ouvre dépaquetée, en `.msapp` direct, en dossier d'export ou dans son `.zip` ; l'archive ne porte ni `tests/` ni `libraries/` (données de test et bibliothèques doivent venir à côté, `--libraries`).
- Rendu partiel : une trentaine de contrôles classiques (conteneurs, galeries, formulaires et tables de données compris) et les contrôles modernes (Fluent v9), avec le thème de l'app ; un type sans vue garde son emprise, en pointillés. Contrôles rendus et écarts avec le player : [docs/fr/support.md](docs/fr/support.md) ; reste à rendre : [ROADMAP](ROADMAP.md#frontend-à-rendre).
- Opérations de connecteur à corps binaire : non prises en charge.
- Composants de bibliothèque : définitions lues dans leurs sources, pas dans la copie publiée du `.msapr` ; bibliothèque introuvable : instance opaque.
- Le moteur Power Fx 1.8.1 diffère de Studio sur quelques cas (ex. `Patch` d'une ligne introuvable réussit sans rien écrire).
- En direct, les données ne sont pas remises à zéro entre les cas ; en CI, un utilisateur d'application n'a pas de connexion OAuth pour les connecteurs d'action.

Liste complète, par thème : [docs/fr/support.md](docs/fr/support.md).

## Origine

Fork du runtime de tests de pp-toolkit ([provenance et couplages](docs/fr/dependencies.md#pp-toolkit)) ; les deux projets évoluent séparément.
