# Dataworld : documentation

Présentation et démarrage rapide : [README](../../README.md).

| Page | Contenu |
|---|---|
| [schema](schema.md) | `.msapr`, métadonnées, types de colonnes, fusion entre apps |
| [storage](storage.md) | base SQLite, stockage des valeurs, comparaisons de Dataverse |
| [odata](odata.md) | `$filter`, lectures, pages, agrégats |
| [api](api.md) | routes, écritures, colonnes système, métadonnées, solutions, erreurs |
| [seed](seed.md) | données initiales (`--data`) |

## Rôle

Un service qui répond comme la Web API Dataverse (`/api/data/v9.2/`), sur SQLite. Usage : faire tourner une app sur une base locale (dev, preview, CI, hors ligne).

```
app.msapr ──┬──> pp-canvas-runtime (typage, formules) ──HTTP Web API───────┐
            └──> dataworld (schéma, SQLite) <──────────────────────────────┘
data/*.yaml|csv ──> dataworld (si base vide)  ·  pp-toolkit (pp data) ──HTTP──> dataworld
```

- **Canvas = client, Dataworld = service**, comme dans Power Platform : Dataverse existe indépendamment des apps, une app l'appelle par la Web API. Aucune référence de code entre les deux, seulement le protocole.
- **Le `.msapr` suffit** : le runtime en tire les types des formules, Dataworld le schéma des tables.
- **pp-toolkit en complément** : Dataworld se pilote comme un environnement (`pp data`).

## Avec le runtime canvas

`pp-canvas-runtime test <app> --dataverse http://localhost:5555` : les tables Dataverse de l'app sont lues et écrites dans Dataworld par le client Dataverse du runtime (`Data/DataverseStore`), sans jeton sur une adresse locale. Tables des connecteurs tabulaires et connecteurs restent simulés.

Les données persistent d'un cas de test à l'autre, comme dans un environnement. Les tests isolés (données remises à zéro à chaque cas) restent ceux du runtime en mémoire (`tests/data`).

## Avec pp-toolkit

Dataworld est un environnement pour `pp data` : adresse `http://localhost:5555` dans `environments` de `pp.config.json`.

- `pp data push` (plan, `--destructive`) : amorcer et retoucher les données, relations N-N comprises ;
- `pp data pull`, `pp data query` : relire les données ;
- `pp data pull` depuis un vrai environnement, puis `push` vers Dataworld : données réalistes, désignées par leur clé.

Ce qu'il lit : `EntityDefinitions` ([api](api.md#métadonnées)), contexte de la solution (`solutions`, `organizations`, `RetrieveProvisionedLanguages` : [api](api.md#plateforme)), lignes avec `$expand` des lookups et valeurs mises en forme ([odata](odata.md#lecture)). Vérifié avec pp-toolkit : plan, push, replan sans écart, push destructif (cascade), pull YAML et CSV, query.

Limites :

- schéma en lecture seule : pas de `pp tables push` ; il vient des `.msapr` ;
- `pp data pull` d'une table dont un lookup vise une table absente de Dataworld (`account`…) : colonne écartée par pp-toolkit, avec un avertissement.

## Principe : la sémantique de Dataverse

**Une requête sélectionne les mêmes lignes que sur Dataverse**, sinon « ça marche en local, ça casse en prod ». La sémantique est relevée en direct par les tests du runtime (`DataverseTests`) ; ils passent à l'identique contre Dataworld, `DelegationMatchesMemory` compris (mêmes résultats que la table en mémoire du runtime). Détail : [storage](storage.md#comparaisons), [odata](odata.md), [api](api.md#écritures).

## Ce que Dataworld n'est pas

- **Pas un rehosting de Dataverse** : ni son code, ni le service managé, ni les solutions et l'ALM. Implémenter une interface OData est un droit (standard ouvert), ré-héberger un service Microsoft ne l'est pas.
- **Pas une base CRM** : ni logique métier, processus, plug-ins, workflows, sécurité par ligne ni rôles. Une app qui dépend d'un traitement côté serveur ne s'y comporte pas pareil : attendu.
- **Pas un contournement de licence** : quand la donnée est dans Dataworld, aucun service Microsoft n'est appelé ; conséquence du design, pas argument commercial ([ROADMAP du runtime](../../../canvas/ROADMAP.md), « Et autour »).

Non pris en charge : tables des connecteurs tabulaires, vues comme sources (`CdsView`), actions et API personnalisées, colonnes calculées et cumuls (lues vides ; à évaluer plus tard par Power Fx), images, modification du schéma, authentification.

## Tests

`dotnet test database/Dataworld.slnx` : serveur de test (`Microsoft.AspNetCore.TestHost`) sur une base en mémoire, schéma et données de `tests/fixtures`.

- `tests/WebApiTests.cs` : app `Donnees.msapr` (copie de la fixture du runtime) et données `data/` ; les requêtes de pp-toolkit y sont reprises telles quelles.
- `tests/ManyToManyTests.cs` : relations N-N sur un schéma réel, `Dataverse.msapr` (copie de la fixture `Dataverse` du runtime) — seule app du dépôt dont deux tables sont reliées par un rapport N-N (`pptst_ppessai ↔ contact`) ; données `dataverse/` avec une clé `ManyToMany`. Les formes que cette app ne porte pas (relation d'une table vers elle-même, plusieurs relations entre les mêmes deux tables, navigation distincte de l'intersection) sont ajoutées à son schéma dans les tests concernés.

Contre le runtime (`PP_CANVAS_ENV=http://localhost:5555`, une instance par suite — [testing](../../../canvas/docs/fr/testing.md#tests-de-lhôte)) :

- `DataverseTests` : `dataworld serve tests/fixtures/Donnees.msapr --db :memory: --data tests/fixtures/data` (ligne `DATA-001` et tâches liées fournies par `data/`).
- `DataverseN2NTests` : `dataworld serve tests/fixtures/Dataverse.msapr --db :memory: --data tests/fixtures/dataverse` (même app et mêmes données que la fixture `N2N` du runtime).

Les deux `.msapr` sont des copies de fixtures du runtime, qui font foi : `Donnees.msapr` de `apps/Donnees/`, `Dataverse.msapr` de l'export `apps/Dataverse/pptst_testcomposants_533cd_DocumentUri.msapr` (dont `apps/N2N/N2N.msapr` est aussi une copie).

## Pistes

- **Schéma modifiable par `pp tables push`** (lointain) : écritures de métadonnées (`POST`/`PUT` `EntityDefinitions` et `…/Attributes`, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`, `…/Keys`, actions `InsertOptionValue`/`UpdateOptionValue`/`DeleteOptionValue`, `PublishXml`), table SQLite mise à jour en conséquence. Aujourd'hui le schéma vient seulement des `.msapr`.
- **Postgres** (base partagée) et **SQL Server** : DDL par dialecte.
- **Model-driven simplifié** : UI CRUD sur le schéma (vues et formulaires du `.msapr`).

## À vérifier

- **Clés alternatives** : absentes des `.msapr` relevés (`Keys` vide) ; à confirmer sur une table qui en a.
- **Nom** : Dataworld est un nom de travail, à vérifier côté marques avant toute vitrine.
