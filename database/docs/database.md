# DataWorld : documentation

Présentation et démarrage rapide : [README](../README.md).

| Page | Contenu |
|---|---|
| [schema](schema.md) | `.msapr`, métadonnées, types de colonnes, fusion entre apps |
| [storage](storage.md) | base SQLite, stockage des valeurs, comparaisons de Dataverse |
| [odata](odata.md) | `$filter`, lectures, pages, agrégats |
| [api](api.md) | routes, écritures, colonnes système, erreurs |
| [seed](seed.md) | données initiales (`--data`) |

## Rôle

Un service qui répond comme la Web API Dataverse (`/api/data/v9.2/`), sur SQLite. Usage : faire tourner une app sur une base locale (dev, preview, CI, hors ligne).

```
app.msapr ──┬──> pp-canvas (typage, formules) ──HTTP Web API──┐
            └──> dataworld (schéma, SQLite) <─────────────────┘
data/*.yaml|csv ──> dataworld (si base vide)  ·  pp-toolkit ──HTTP──> dataworld (à venir)
```

- **Canvas = client, DataWorld = service**, comme dans Power Platform : Dataverse existe indépendamment des apps, une app l'appelle par la Web API. Aucune référence de code entre les deux, seulement le protocole.
- **Le `.msapr` suffit** : le runtime en tire les types des formules, DataWorld le schéma des tables.
- **pp-toolkit en complément** : DataWorld se pilote comme un environnement (`pp data push/pull`, à venir).

## Avec le runtime canvas

`pp-canvas test <app> --dataverse http://localhost:5555` : les tables Dataverse de l'app sont lues et écrites dans DataWorld par le client Dataverse du runtime (`Data/DataverseStore`), sans jeton sur une adresse locale. Tables des connecteurs tabulaires et connecteurs restent simulés.

Les données persistent d'un cas de test à l'autre, comme dans un environnement. Les tests isolés (données remises à zéro à chaque cas) restent ceux du runtime en mémoire (`tests/data`).

## Avec pp-toolkit (à venir)

- `pp data push --env http://localhost:5555` : amorcer et retoucher les données ;
- `pp data pull` depuis un vrai environnement, puis `push` vers DataWorld : données réalistes, désignées par leur clé ;
- plus tard, si besoin : `pp tables push` (`POST EntityDefinitions`) pour étendre le schéma au-delà du `.msapr`.

## Principe : la sémantique de Dataverse

**Une requête sélectionne les mêmes lignes que sur Dataverse**, sinon « ça marche en local, ça casse en prod ». La sémantique est relevée en direct par les tests du runtime (`DataverseTests`) ; ils passent à l'identique contre DataWorld, `DelegationMatchesMemory` compris (mêmes résultats que la table en mémoire du runtime). Détail : [storage](storage.md#comparaisons), [odata](odata.md), [api](api.md#écritures).

## Ce que DataWorld n'est pas

- **Pas un rehosting de Dataverse** : ni son code, ni le service managé, ni les solutions et l'ALM. Implémenter une interface OData est un droit (standard ouvert), ré-héberger un service Microsoft ne l'est pas.
- **Pas une base CRM** : ni logique métier, processus, plug-ins, workflows, sécurité par ligne ni rôles. Une app qui dépend d'un traitement côté serveur ne s'y comporte pas pareil : attendu.
- **Pas un contournement de licence** : quand la donnée est dans DataWorld, aucun service Microsoft n'est appelé ; conséquence du design, pas argument commercial ([ROADMAP du runtime](../../canvas/ROADMAP.md), « Et autour »).

Non pris en charge : tables des connecteurs tabulaires, vues comme sources (`CdsView`), actions et API personnalisées, colonnes calculées et cumuls (lues vides ; à évaluer plus tard par Power Fx), images et fichiers, authentification.

## Tests

`dotnet test database/DataWorld.slnx` : `tests/WebApiTests.cs`, serveur de test (`Microsoft.AspNetCore.TestHost`) sur une base en mémoire, schéma et données de `tests/fixtures` (`Donnees.msapr`, copie de la fixture du runtime ; `data/`).

Contre le runtime : `dataworld serve tests/fixtures/Donnees.msapr --db :memory: --data tests/fixtures/data`, puis `PP_CANVAS_ENV=http://localhost:5555` pour les tests `DataverseTests` de `canvas/engine/tests` (ligne `DATA-001` et tâches liées fournies par `data/`).

## À faire

- **`pp data push/pull`** : `EntityDefinitions` (colonnes, options, clés, navigation, d'après les métadonnées gardées) et relations N-N (table d'intersection, `POST <set>(<id>)/<relation>/$ref`) ; `ManyToMany` des données initiales.
- **Plus tard** : Postgres (base partagée) et SQL Server, DDL par dialecte ; model-driven simplifié (UI CRUD sur le schéma, vues et formulaires du `.msapr`).

## À vérifier

- **Clés alternatives** : absentes des `.msapr` relevés (`Keys` vide) ; à confirmer sur une table qui en a.
- **Nom** : DataWorld est un nom de travail, à vérifier côté marques avant toute vitrine.
