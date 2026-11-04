# DataWorld : base de données locale type Dataverse (conception, rien de codé)

Nom de travail : **DataWorld**. Une base locale dont la surface est celle qu'une canvas app attend de Dataverse (tables typées, choix, lookups, relations, écritures, requêtes OData), sur du SQL ouvert, sans service Microsoft dans la chaîne. Usage : mettre une base locale à la place des tables Dataverse d'une app, pour le dev, les tests, la CI, le hors ligne.

Il se branche sur le [runtime canvas](../../canvas/README.md) par la source de lignes des tables Dataverse (`Data/ITableStore` du moteur) : les tables en mémoire d'aujourd'hui, Dataverse en direct ([ROADMAP](../../canvas/ROADMAP.md), étape 1) et DataWorld en sont trois implémentations, sous la même sémantique Dataverse du runtime, et partagent la même délégation.

## Ce que DataWorld n'est pas

- **Pas un rehosting de Dataverse** : ni son code, ni le service managé, ni les solutions et l'ALM.
- **Pas une base CRM** : ni logique métier, ni processus, ni modules Dynamics.
- **Pas un PaaS** : DataWorld tourne chez le client, sur un SQL qu'il possède.
- **Pas un contournement de licence** : quand la donnée est dans DataWorld, aucun service Microsoft n'est appelé. C'est une conséquence du design, pas un argument commercial (ROADMAP, « Et autour »).

Implémenter une interface OData est un droit (standard ouvert) ; ré-héberger un service Microsoft ne l'est pas. Cette frontière guide chaque décision.

## Le contrat d'une canvas app sur une source type Dataverse

| Brique | Usage dans l'app | Dans DataWorld | Dans le runtime aujourd'hui (en mémoire) |
|---|---|---|---|
| Table typée | `Orders`, colonnes typées | schéma → DDL par dialecte | typée d'après le `.msapr` (`Loading/Msapr`, `Typing/Types`) |
| Types | texte, nombre, décimal, date, booléen, choix, lookup | correspondance par dialecte SQL | oui |
| Choix | libellé affiché, entier stocké | table de correspondance valeur ↔ libellé | libellés (`Choice`, `Choices`) |
| Clé GUID | `Patch`, `LookUp`, `Remove` par clé | `uuid` / `BLOB(16)`, générée à l'ajout | générée à l'ajout, jamais modifiée |
| Lookup (N-1) | `ThisItem.Client.Nom` | clé étrangère, record imbriqué | lu dans l'état courant de la table liée |
| Relation 1-N | `ligne.'Tâches'`, `Relate` / `Unrelate` | requête inverse sur la clé étrangère | oui |
| Relation N-N | `Relate` / `Unrelate` sur une relation N-N | table d'intersection | non |
| Contraintes | `Validate`, `DataSourceInfo`, rejet à l'écriture | d'après le schéma | d'après le `.msapr` |
| Audit | tri par `modifiedon` | `createdon` / `modifiedon`, UTC | non |
| Propriétaire | `Filter(T, Owner = …)` | `ownerid`, utilisateur injecté | non |
| Concurrence | ligne modifiée entre lecture et écriture | `rowversion` / etag par ligne | non |
| Colonnes calculées | `calculated`, `rollup` | évaluées par le moteur Power Fx du runtime | non |

## Délégation

Elle est commune à toutes les sources : le runtime réécrit les formules (`Filter`, `LookUp`, `Search`, `Sort`, `SortByColumns`, `FirstN`, `First`, `CountRows`, `CountIf`, `Sum`, `Average`, `Min`, `Max`) en une requête neutre (`Data/TableQuery`, `Execution/Runtime.Delegation`), que chaque source exécute : `$filter` et `$apply` pour Dataverse, SQL pour DataWorld, en mémoire pour les tables simulées.

Règle : **une requête déléguée sélectionne les mêmes lignes que sur Dataverse**, et ce qui n'est pas délégable est plafonné partout comme sur Dataverse. C'est ce qui évite « ça marche en local, ça casse en prod ». La sémantique de Dataverse est relevée en direct par les tests du runtime (mêmes conditions sur Dataverse et sur la table en mémoire) : textes sans casse ni accents, colonne vide différente de toute valeur, ni inférieure ni supérieure, triée avant les valeurs. DataWorld doit passer les mêmes tests (collation insensible à la casse et aux accents, `<>` vrai sur une colonne vide, `NULL` en tête du tri croissant).

Niveaux, du plus simple au plus dur :

```
0 : rien de délégué, lignes lues puis évaluées par le moteur (plafond de lignes)
1 : Filter (comparaisons, et / ou), Sort, First / FirstN → WHERE, ORDER BY, LIMIT
2 : LookUp, CountRows, Search, agrégats → sous-requête, COUNT, LIKE, GROUP BY
3 : fonctions dans les prédicats (Year(Date), Left(Texte, n)…) → fonction par fonction, sinon non délégué
```

## Identité, concurrence, dates

À poser dès le départ, une migration coûterait cher ensuite :

- **Clé GUID générée par la base**, renvoyée à l'ajout, stockée en `uuid` / `BLOB(16)`, jamais en texte.
- **`rowversion` par ligne**, vérifié à la modification : sans lui, deux écritures concurrentes s'écrasent sans erreur.
- **UTC partout, types dans le schéma** plutôt que dans les contraintes SQL : SQLite est à types souples, Postgres strict, SQL Server a les siens. Une DDL générée par dialecte, pas de `CHECK` ni d'`ENUM` natifs.

## Brancher DataWorld à la place de Dataverse

L'app n'est pas modifiée : son `.msapr` reste tel quel (Studio et la version publiée inchangés). Pour le runtime, une table est un nom et un schéma typé ; il **résout** sa source (données de test en mémoire, Dataverse en direct, DataWorld) d'après la configuration de l'exécution, table par table. Une table sans source déclarée est refusée au démarrage, jamais remplacée en silence.

Deux façons de l'exposer, à trancher :

- **Pilote dans le processus** : implémentation de `ITableStore`, requêtes traduites en SQL. La plus simple, suffisante pour les tests et la CI.
- **Serveur OData compatible avec la Web API Dataverse** : le client Dataverse en direct du runtime (`Data/DataverseStore`) le vise sans changement, et d'autres clients aussi. Plus de travail (sous-ensemble de la Web API, `$metadata`), plus de portée.

Décisions :

1. **Surfaces propres à Dataverse non prises en charge** : vues (`CdsView`), processus d'entreprise, actions et API personnalisées. Une app qui s'en sert voit sa table refusée au démarrage, avec la fonction en cause.
2. **Utilisateur injecté**, sans session ni jeton : celui de l'exécution (`tests/_runtime.yaml` du runtime), pour `User()`, `ownerid` et les filtres sur le propriétaire.
3. **Types sans équivalent SQL** : choix (libellé ↔ entier), lookups (record imbriqué), N-N (table d'intersection). C'est la part DataWorld du contrat.

Schéma, à trancher : `.msapr` de l'app (ce que le runtime lit déjà, mais propre à une app) ou métadonnées des tables Dataverse (partagées entre apps, lues à l'export). Données initiales : le format des données de test du runtime (`tests/data/*.yaml`, `*.csv`, `Testing/TestData`).

## Export depuis Dataverse

Pour tester sur des données réalistes, extraire les données d'un environnement, par solution (périmètre connu : les tables de la solution), par la Web API :

- **clés GUID conservées**, sans quoi lookups, `Patch` et relations d'une app existante cassent ;
- **ordre d'insertion** : tables visées avant celles qui les visent, tables d'intersection reconstruites ;
- **volume** : pagination, sélection de colonnes, export incrémental sur `modifiedon` ;
- **colonnes calculées** non recopiées (DataWorld les réévalue).

C'est un module à part, après le contrat minimal : les tests du runtime tournent déjà sur des données de test.

## Model-driven simplifié (piste)

Une model-driven app est une UI pilotée par des métadonnées : vues (requêtes), formulaires (colonnes groupées), navigation. Sans formules impératives, c'est sous un angle plus simple que le canvas : une UI CRUD générique sur le schéma de DataWorld. Produit distinct, sur les mêmes fondations.

## Hors périmètre

Dynamics, règles métier et workflows côté serveur, plug-ins, sécurité par ligne et rôles, ALM. Une app qui dépend d'un traitement côté serveur Dataverse ne s'y comporte pas pareil : c'est attendu et documenté. Sécurité et rôles pourraient se brancher plus tard comme filtres du pilote, si le besoin est prouvé.

## SQLite et les autres SQL

- **SQLite, le mode natif** : un fichier, aucune infrastructure ; dev, tests, CI, hors ligne.
- **Postgres** pour une base partagée, **SQL Server** chez un client déjà sur une infrastructure Microsoft.
- Portabilité par une DDL et une correspondance de types par dialecte, sur un noyau ANSI, sans fonctions propres au serveur.
- Distribution : SQLite (domaine public) et Postgres (libre) s'embarquent ; SQL Server ne se distribue pas, on s'y connecte.

## Ordre de travail

Après l'étape 1 de la ROADMAP canvas (Dataverse en direct, délégation) :

1. schéma → DDL SQLite : types, clé GUID, `rowversion`, audit, propriétaire ;
2. pilote de niveau 0 (lecture, puis évaluation par le moteur), branché sur les tests du runtime avec les données de test ;
3. écritures (`Patch`, `Remove`, `Collect`) avec la concurrence, puis N-N ;
4. délégation : traduction SQL de la requête neutre, niveau 1 puis suivants ;
5. colonnes calculées par le moteur Power Fx ;
6. Postgres et SQL Server, export depuis Dataverse, serveur OData si le besoin est prouvé.

## À vérifier

- **Licence** : garder visible la frontière entre implémenter OData et ré-héberger un service.
- **N-N** : vérifier ce que le typage attend d'une relation N-N en navigation.
- **Nom** : DataWorld est un nom de travail, à vérifier côté marques avant toute vitrine.
