# Dataworld

[English](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/database/README.en.md)

Service local qui répond comme la **Web API Dataverse** (`/api/data/v9.2/`), sur **SQLite**. On lui donne le `.msapr` d'une canvas app : il en déduit les tables (colonnes, choix, relations) et les sert, sans aucun service Microsoft. Pour le dev, la preview, la CI ou le hors ligne.

Nom de travail. Projet indépendant, non affilié à Microsoft ni approuvé par Microsoft ; comportements relevés par observation, pour l'interopérabilité ([README racine](../README.md)).

## Démarrage rapide

Prérequis : SDK .NET 10.

```
# servir les tables Dataverse d'une app, avec des données initiales
dotnet run --project database/src -- serve chemin/app.msapr --data chemin/data

# jouer les tests de l'app contre Dataworld (runtime canvas)
dotnet run --project canvas/engine/src -- test chemin/app --dataverse http://localhost:5555

# gérer les données avec pp-toolkit (environnement http://localhost:5555 dans pp.config.json)
pp data push
pp data pull <table>
```

```
curl "http://localhost:5555/api/data/v9.2/pptst_ppprojets?\$select=pptst_nom&\$filter=startswith(pptst_nom,'al')"
```

| Option de `serve` | Rôle |
|---|---|
| `<app.msapr \| dossier>…` | schéma : tables Dataverse des apps (dossier : ses `.msapr`) ; plusieurs apps s'additionnent |
| `--db <fichier>` | base SQLite, gardée d'une exécution à l'autre (défaut `dataworld.db` ; `:memory:` : non conservée) |
| `--data <dossier>` | données initiales au format de `pp data` (YAML, CSV de l'export du maker), chargées si la base est vide |
| `--port <n>` | défaut 5555 |

`dataworld --version` affiche la version. Messages de la CLI et du chargement en français ou en anglais : `PP_LANG` (`fr`, `en`), sinon la langue du système ; les erreurs de la Web API restent en anglais, comme celles de Dataverse.

## Architecture

```
app.msapr ──┬──> pp-canvas-runtime (typage, formules) ──HTTP Web API───────┐
            └──> dataworld (schéma, SQLite) <──────────────────────────────┘
data/*.yaml|csv ──> dataworld (si base vide)  ·  pp-toolkit (pp data) ──HTTP──> dataworld
```

- **Un service, pas une bibliothèque** : comme dans Power Platform, la base existe indépendamment des apps. Le runtime canvas l'appelle par son client Dataverse habituel ; aucune référence de code entre les deux, seulement le protocole.
- **Schéma tiré du `.msapr`** : il contient les métadonnées complètes de chaque table (format `EntityMetadata` de la Web API), gardées telles quelles dans la base.
- **Sémantique de Dataverse** : mêmes lignes sélectionnées, mêmes tris, mêmes refus. Vérifiée par les tests en direct du runtime, qui passent à l'identique contre Dataworld.

| Module (`src/`) | Rôle |
|---|---|
| `Schema/` | lecture du `.msapr`, métadonnées → schéma, fusion entre apps |
| `Storage/` | base SQLite, conversions de valeurs |
| `OData/` | `$filter`, lectures, agrégats → SQL |
| `Api/` | routes de la Web API, écritures, métadonnées (`EntityDefinitions`), solutions et langues, erreurs |
| `Seed.cs` | données initiales |

## Limites

- **Tables Dataverse seulement** : listes SharePoint, SQL Server, Excel et connecteurs restent simulés par le runtime.
- **Schéma figé par les `.msapr`** : métadonnées en lecture seule (pas de `pp tables push`) ; tables visées par un lookup mais absentes des apps (`account`, `systemuser`…) inconnues : leurs GUID sont gardés tels quels, et `pp data pull` écarte les lookups qui les visent.
- Non pris en charge : `$count`, `$expand` hors lookups, clés alternatives, vues, actions et API personnalisées, colonnes calculées (lues vides), images.
- Aucune authentification, aucune sécurité par ligne ni rôle : un utilisateur fixe, propriétaire de tout.
- Aucune logique côté serveur (plug-ins, workflows, règles métier) : une app qui en dépend se comporte autrement.
- Une requête à la fois : pensé pour un poste ou une CI, pas pour la charge.

Dataworld implémente une interface OData (standard ouvert) ; il ne ré-héberge ni le code ni le service Dataverse.

## Développement

```
dotnet test database/Dataworld.slnx
```

Contre le runtime : servir `database/tests/fixtures` (`Donnees.msapr`, `data/`), puis `PP_CANVAS_ENV=http://localhost:5555 dotnet test canvas/engine/tests --filter DataverseTests`.

Documentation complète : [docs/fr/database.md](docs/fr/database.md).
