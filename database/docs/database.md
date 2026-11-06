# DataWorld : service local compatible Dataverse (conception, rien de codé)

Nom de travail : **DataWorld**. Un service qui répond comme la Web API Dataverse (`/api/data/v9.2/`), sur SQLite, sans service Microsoft dans la chaîne. Usage : faire tourner une app sur une base locale (dev, preview, CI, hors ligne).

## Rôle des modules

```
app.msapr ──┬──> pp-canvas (typage, formules) ──HTTP Web API──┐
            └──> dataworld (schéma, SQLite) <─────────────────┘
data/*.yaml|csv ──> dataworld (si base vide)  ·  pp-toolkit ──HTTP──> dataworld (optionnel)
```

- **Canvas = client, DataWorld = service**, comme dans Power Platform : Dataverse existe indépendamment des apps, une app l'appelle par la Web API. Aucune référence de code entre les deux, seulement le protocole.
- Le runtime vise DataWorld comme un environnement : `pp-canvas test --env http://localhost:5555`, par son client Dataverse (`Data/DataverseStore`), sans jeton en local.
- Les tests du runtime gardent leurs données en mémoire (`tests/data`, `MemoryStore`), remises à zéro à chaque cas. DataWorld, lui, persiste.
- Tables Dataverse seulement : celles des connecteurs tabulaires (SharePoint, SQL Server, Excel) restent simulées ou en direct.

## Schéma : le `.msapr`

Déposer le `.msapr` d'une app suffit : `dataworld serve app.msapr`. Le `.msapr` porte, pour chaque table de l'app, l'`EntityMetadata` complet au format de la Web API (toutes les colonnes, choix, relations 1-N et N-N, vues, formulaires), pas seulement les colonnes utilisées.

- **Métadonnées gardées au format Dataverse** (JSON de l'`EntityMetadata`, stocké dans la base) ; la DDL SQLite en est dérivée. DataWorld sert ainsi `EntityDefinitions` en renvoyant ce qu'il a reçu.
- **Schéma additif** : chaque `.msapr` déposé ajoute ses tables et colonnes (union par nom logique). Une colonne connue avec un autre type est refusée, jamais écrasée.
- **Table visée par un lookup mais absente** de toutes les apps : clé GUID gardée, sans table cible.

## Données

- `--data data/` : fichiers au format de `pp data` (YAML ou CSV, celui de l'export du maker), chargés si la base est vide. Le runtime lit déjà ce format (`Testing/TestData`) : duplication acceptée tant que les deux projets restent indépendants.
- Sans fichier : tables vides.

## Complémentarité avec pp-toolkit (optionnelle)

DataWorld se pilote comme un environnement :

- `pp data push --env http://localhost:5555` : amorcer et retoucher les données (pp-toolkit lit `EntityDefinitions`) ;
- `pp data pull` depuis un vrai environnement, puis `push` vers DataWorld : export de données réalistes, sans module dédié (enregistrements désignés par leur clé, pas par GUID) ;
- plus tard, si besoin : `pp tables push` (`POST EntityDefinitions`) pour étendre le schéma au-delà du `.msapr`.

## Périmètre de la Web API

D'abord ce qu'émet le client Dataverse du runtime :

- `GET <set>` avec `$select`, `$filter`, `$orderby`, `$top` ;
- `GET <set>?$apply=filter(…)/aggregate(…)` : comptage, somme, moyenne, minimum, maximum ;
- `POST <set>` (`Prefer: return=representation`), `PATCH <set>(<id>)` (`If-Match: *` : jamais de création), `DELETE <set>(<id>)`, `DELETE <set>(<id>)/<navigation>/$ref` ;
- lookups : `<navigation>@odata.bind` en écriture, `_<colonne>_value` en lecture ;
- `RetrieveCurrentOrganization` (identifiant d'environnement).

Ensuite ce qu'utilise `pp data` : `EntityDefinitions` (colonnes, options, clés, navigation), relations N-N (`POST <set>(<id>)/<relation>/$ref`).

Pile : ASP.NET Core et SQLite (`Microsoft.Data.Sqlite`), en C# comme le runtime.

## Sémantique

**Une requête sélectionne les mêmes lignes que sur Dataverse**, sinon « ça marche en local, ça casse en prod ». Relevée en direct par les tests du runtime (`DataverseTests`), que DataWorld doit passer à l'identique : textes sans casse ni accents (collation et fonctions enregistrées dans SQLite), colonne vide différente de toute valeur, ni inférieure ni supérieure, triée avant les valeurs ; plafonds de lignes (lecture, agrégat) comme Dataverse.

À poser dès le départ, une migration coûterait cher ensuite :

- **clé GUID générée par la base**, renvoyée à l'ajout, stockée en `BLOB(16)` ;
- **`versionnumber` par ligne**, vérifié à la modification quand le client envoie un etag ;
- **UTC partout** ; `createdon`, `modifiedon`, `ownerid` (utilisateur fixe, sans session) ;
- **choix** stockés en entier, libellés d'après les métadonnées ; **N-N** en table d'intersection.

## Ce que DataWorld n'est pas

- **Pas un rehosting de Dataverse** : ni son code, ni le service managé, ni les solutions et l'ALM. Implémenter une interface OData est un droit (standard ouvert), ré-héberger un service Microsoft ne l'est pas.
- **Pas une base CRM** : ni logique métier, processus, plug-ins, workflows, sécurité par ligne ni rôles. Une app qui dépend d'un traitement côté serveur ne s'y comporte pas pareil : attendu et documenté.
- **Pas un contournement de licence** : quand la donnée est dans DataWorld, aucun service Microsoft n'est appelé ; conséquence du design, pas argument commercial (ROADMAP du runtime, « Et autour »).

Surfaces propres à Dataverse non prises en charge : vues comme sources (`CdsView`), actions et API personnalisées, colonnes calculées et cumuls (à réévaluer plus tard par Power Fx).

## Ordre de travail

1. Import du `.msapr` : métadonnées stockées, DDL SQLite (types, clé GUID, version, audit, propriétaire, choix) ; `dataworld serve`.
2. Lecture : `GET` avec `$select`, `$top`, puis `$filter` et `$orderby` (traduits en SQL), `$apply`.
3. Écritures : `POST`, `PATCH`, `DELETE`, lookups.
4. Runtime branché : `--env http://localhost…` sans jeton ; `DataverseTests` rejoués contre DataWorld.
5. Données initiales (`--data`).
6. `EntityDefinitions` et N-N : `pp data push/pull`.

## Plus tard

- **Postgres** pour une base partagée, **SQL Server** chez un client déjà sur une infrastructure Microsoft : DDL par dialecte, sur un noyau ANSI.
- **Model-driven simplifié** : UI CRUD générique sur le schéma (vues, formulaires du `.msapr`), produit distinct sur les mêmes fondations.

## À vérifier

- **Clés alternatives** : absentes des `.msapr` relevés (`Keys` vide) ; à confirmer sur une table qui en a.
- **Nom** : DataWorld est un nom de travail, à vérifier côté marques avant toute vitrine.
