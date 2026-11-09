# Runtime canvas

Exécution locale des canvas apps Power Apps, hors cloud Microsoft, sur l'interpréteur Power Fx open source (MIT).

Le runtime charge une app exportée (`Src/*.pa.yaml`, `*.msapr`), type ses formules comme Studio, et joue ses **tests Test Studio** dans un terminal ou une CI, avec des données de test en mémoire ou celles d'un environnement réel. Le runtime de dev sert l'état de l'app par WebSocket à un front React qui la rend dans un navigateur ; suite : [ROADMAP](ROADMAP.md).

## Ce que ça fait

- Saisie, listes de choix, galeries (imbriquées), formulaires, composants locaux et de bibliothèque, timers, navigation, formules nommées.
- Tables Dataverse et connecteurs tabulaires (SharePoint, SQL Server, Excel) : cache, écritures, contraintes, lookups, relations, délégation.
- Connecteurs d'action (Office 365, personnalisés), simulés ou en direct.
- Fonctions canvas à effets (`Patch`, `Collect`, `SubmitForm`, `Navigate`, `Errors`, `Validate`…).
- Réactivité : valeurs des propriétés en cache avec leurs dépendances, `OnUpdate` pour une UI à l'écoute ([détail](docs/engine/runtime.md#réactivité)).
- Rapport JUnit pour la CI.
- Rendu dans un navigateur (runtime de dev + front React) : écran courant, six contrôles classiques, clic et saisie, sous-fenêtre de l'app à l'échelle (Fixe) ou à sa taille (Réactif).

Chaque comportement est celui de Power Apps, relevé dans la doc Microsoft ou vérifié dans Studio : [détail et limites](docs/support.md).

## Quickstart

`MonApp` est le chemin (depuis `canvas/`, ou absolu) d'une app **dépaquetée** : `Src/*.pa.yaml`, produit par `pac unpack` sur le `.msapp` exporté de Studio ([format](#lapp)).

Faire tourner une app dans un navigateur (prérequis : SDK .NET 10, Node.js) :

```
dotnet run --project engine/src -- dev MonApp
cd frontend/react && npm install && npm run dev
```

L'app est sur `http://localhost:5173`.

**Démo sans configuration — la fixture `Maquette`** : une app déjà dépaquetée dans le dépôt, layout **Réactif**, **aucune donnée ni connecteur**, qui rassemble les contrôles **modernes** (bouton, texte, champ, case à cocher, bascule → Fluent v9, [ROADMAP 4.5](ROADMAP.md)) et classiques pour la comparaison, posés en colonnes alignées dont les largeurs suivent `App.Width`. Le clic et la saisie se voient (echo réactif).

```
dotnet run --project engine/src -- dev engine/tests/fixtures/apps/Maquette
cd frontend/react && npm install && npm run dev
```

Jouer ses tests Test Studio :

```
dotnet run --project engine/src -- test MonApp
```

## L'app

Une app est un dossier dépaqueté (`pac unpack monapp.msapp`) avec ses sources et ses tests :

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

Code de sortie : 0 tout réussi, 1 un cas échoue, 2 chargement impossible. Format des tests, données, réponses simulées, mode direct, CI : [docs/tests.md](docs/tests.md).

## Commandes

Prérequis : SDK .NET 10 (sauf pour le binaire publié). `…` = `dotnet run --project engine/src` (ou le binaire `pp-canvas`).

| Commande | Effet |
|---|---|
| `… -- test <app> --junit rapport.xml` | + rapport JUnit |
| `… -- test <app> --env https://<org>.crm.dynamics.com` | tables, listes et connecteurs en direct |
| `… -- test <app> --dataverse <url>` | tables Dataverse seules (environnement ou DataWorld local) |
| `… -- test <app> --libraries <dossier>` | composants de bibliothèque lus dans ce dossier |
| `… -- dev <app> [--port 5180]` | runtime de dev : une UI par WebSocket sur `/ws`, les médias de l'app sur `GET /media/<nom>` (`--env`, `--dataverse`, `--libraries` comme pour `test`) |
| `cd frontend/react && npm install && npm run dev` | front sur `http://localhost:5173`, branché sur le runtime de dev (`VITE_WS_URL` pour un autre) ; prérequis : Node.js |
| `dotnet test engine` | tests du moteur |
| `dotnet publish engine/src -c Release` | binaire autonome `pp-canvas` sans SDK : single file, self-contained, compressé, symboles embarqués (~52 Mo sur win-x64), dans `engine/src/bin/Release/net10.0/<rid>/publish/` (RID de la machine, `-r <rid>` pour une autre cible) ; mêmes commandes : `pp-canvas test <app>`. Trimming désactivé : la réflexion de Power Fx, YamlDotNet et Publicizer l'interdit (le rouvrir, ciblé, reste à tenter) |
| `npm test` (dans `frontend/react`) | tests du front ([détail](docs/frontend/testing.md)) |

## Architecture

```
  sources de l'app                      données
  Src/*.pa.yaml, .msapr, libraries    mémoire, Dataverse/DataWorld, connecteurs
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
| `reference/` | catalogue des contrôles (types et défauts des propriétés), extrait de Studio par pp-toolkit, embarqué dans le moteur ([origine](docs/engine/reference.md)) |
| `frontend/` | front React (Vite, Fluent UI v9), branché sur le runtime de dev ([protocole](docs/protocol.md)) |
| `docs/` | documentation |

Principes : valeurs des propriétés gardées en cache avec leurs dépendances, invalidées par les écritures (dépendances suivies par le runtime, pas par `RecalcEngine`), envoyées à l'UI qui écoute, types déduits de toutes les formules (Studio n'en déclare aucun), fonctions canvas déclarées au typage et exécutées par le runtime, sources de lignes interchangeables (`ITableStore`). Détail : [docs/engine.md](docs/engine.md).

## Documentation

| Page | Contenu |
|---|---|
| [docs/tests.md](docs/tests.md) | écrire les tests d'une app, lancer, mode direct, JUnit |
| [docs/support.md](docs/support.md) | ce qui est reproduit et rendu, limites par thème |
| [docs/engine.md](docs/engine.md) | architecture du moteur, un fichier par module |
| [docs/frontend.md](docs/frontend.md) | architecture du front, un fichier par module |
| [docs/protocol.md](docs/protocol.md) | messages entre le runtime de dev et le front |
| [ROADMAP.md](ROADMAP.md) | suite du projet |

## Limites principales

- Rendu à ses débuts : six contrôles (écran, label, bouton, saisie, rectangle, icône) et la sous-fenêtre de l'app (échelle en Fixe, taille rapportée en Réactif) ; galeries, formulaires, listes et contrôles modernes ne sont pas rendus. Le thème de l'app arrive bien dans les valeurs publiées (moteur), mais le front monte son `FluentProvider` avec la rampe du chrome : rien ne relie encore les deux.
- Opérations de connecteur à corps binaire : non prises en charge.
- Composants de bibliothèque : définitions lues dans leurs sources, pas dans la copie publiée du `.msapr` ; bibliothèque introuvable : instance opaque.
- Le moteur Power Fx 1.8.1 diffère de Studio sur quelques cas (ex. `Patch` d'une ligne introuvable réussit sans rien écrire).
- En direct, les données ne sont pas remises à zéro entre les cas ; en CI, un utilisateur d'application n'a pas de connexion OAuth pour les connecteurs d'action.

Liste complète, par thème : [docs/support.md](docs/support.md).

## Origine

Le code du moteur vient du runtime de tests de pp-toolkit (jusqu'au commit `8534f58`, novembre 2026) ; les deux projets évoluent séparément.
