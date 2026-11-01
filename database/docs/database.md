# DataWorld — moteur de données local type-Dataverse (plan — idée, rien de codé)

> Nom de travail : **DataWorld**. Note de conception, à lire comme une **exploration**. Rien ici n'est codé, et rien n'est un clone : DataWorld n'est pas une copie de Dataverse, c'est **un moteur de données local dont la surface ressemble à celle qu'une canvas app attend** (tables typées, relations, écritures, une API OData-like) — bâti sur du SQL ouvert, sans service Microsoft dans la chaîne.
>
> Il s'articule avec le [runtime canvas](../../canvas/README.md) (le moteur d'exécution) et son [frontend](../../canvas/frontend/README.md) (la projection visuelle) : Runtime = le cerveau, Frontend = les yeux, **DataWorld = la mémoire persistante**. Les trois docs sont des pistes, pas un programme.

## Ce que DataWorld n'est PAS

À poser avant tout, parce que c'est là que le projet reste propre et dans le périmètre :

- **pas un rehosting de Dataverse** : pas le code, pas le service managé, pas les solutions/ALM, pas le Common Data Model « complet ».
- **pas une base CRM/Dynamics** : pas la logique métier, pas les processus, pas les modules (ventes, service…).
- **pas un PaaS** : DataWorld tourne **chez le client**, sur un SQL que le client possède.
- **pas un substitut de licence** : si la donnée est dans DataWorld, il n'y a pas de service Microsoft à « multiplexer » — la clause de licence Microsoft n'a plus rien à couvrir (voir la [roadmap canvas](../../canvas/ROADMAP.md) « Et autour »). C'est une conséquence du design, pas un argument commercial.

Le concept légitime retenu : **une surface de données compatible avec ce qu'une canvas attend, construite de zéro sur des briques ouvertes.** Ré-implémenter une interface OData est un droit (c'est un standard ouvert) ; ré-héberger un service Microsoft ne l'est pas. DataWorld est du premier côté.

## Le contrat minimal d'une canvas app sur une source type-Dataverse

Ce qu'une app Power Fx exige vraiment. Rien ci-dessous n'est propriétaire : c'est du relationnel nommé.

| Brique | Usage dans l'app | Réalisation DataWorld | Déjà chez pp-toolkit ? |
|---|---|---|---|
| Table = entité typée | `Orders`, colonnes typées | méta YAML → DDL SQL | **oui** (`tables/*.yaml`) |
| Types Dataverse | text/number/decimal/date/datetime/bool/choice/lookup | mappage par dialecte SQL | **oui** (catalogue + `engine/fx` `Types.cs`) |
| Option set (choice) | affiche le label, envoie l'entier | mapping valeur↔label dans le méta | oui (les YAML portent les choices) |
| PK GUID | `Patch`/`LookUp`/`ThisItem`/`Refresh` par id | `id` BLOB(16)/`uuid`, généré à l'insert, renvoyé | non |
| Relations N:1 (lookup) | `ThisItem.Customer.Name`, `LookUp(Clients,…)` | FK + jointure exposée en record imbriqué | typage déjà fait dans le YAML |
| **Relations N:N** | `Gallery1.Selected.<related>`, `AddRelatedRecords`/`RemoveRelatedRecords` | **table d'intersection** (les deux FK + un id) | non |
| Audit | tri par défaut `modifiedon`, `SortByDescending` | `createdon`/`modifiedon`, UTC systématique | non |
| Propriétaire (`owner`) | `Filter(Orders, Owner = User().Email)` | colonne `ownerid` + **contexte utilisateur injecté** au runtime | non |
| Écritures | `Patch`, `Remove`, `Collect`/`ClearCollect` | insert/update par id, delete | non |
| Concurrence | détecter qu'une ligne a bougé entre lecture et écriture | **`rowversion` / etag** par ligne | non |
| Pagination / plafond | `FirstN`, `CountRows`, limites | `LIMIT` + règle documentée | non |
| Colonnes calculées | `calculated`, `rollup` | **évaluées par `engine/fx`** lui-même | partiel (les `Formula` YAML sont typées) |

## Les vrais sujets (dans l'ordre de dureté)

### 1. La délégation — oui, on code la translation en SQL

C'est le cœur technique, et la réponse est simple : **on traduit**. Le moteur a déjà la structure pour ça — `engine/fx` parse et type une formule (`Core.Parser`/`Binding`), on a donc l'AST et le typage des colonnes. Traduire `Filter(Orders, Amount > 100 and Customer.Country = "FR")` en `WHERE` relève d'un **abaisseur AST → SQL** ciblé sur un sous-ensemble de fonctions, pas d'un compilateur complet.

La règle de conception : **une formule déléguée doit avoir le même résultat que la même formule évaluée en mémoire.** C'est ça qui évite le faux-positif « ça marche en local, ça casse en prod ». Pour le garantir, une seule discipline : un **tableau des fonctions déléguables**, tenu à jour comme spec, et un chemin de repli explicite (non déléguable → l'app le sait).

Niveaux réaliste, du plus simple au plus dur :

```
niveau 0 : rien délégué — tout fetch + évaluation RecalcEngine en mémoire.
           Correct, plafonné, parfait pour fixtures/tests/dev.
niveau 1 : Filter (comparaisons/logique), Sort/SortByDescending, First/FirstN/Last.
           → WHERE + ORDER BY + LIMIT. C'est là que vivent 80 % des apps.
niveau 2 : LookUp, CountRows, Search, GroupBy + agrégats (Sum/Avg/…)
           → sous-requête, COUNT, LIKE/ILIKE, GROUP BY.
niveau 3 : les fonctions de colonne dans les prédicats (Year(Date), Left(Text,n), …)
           → mapping fonction par fonction vers le dialecte SQL, sinon refus explicite.
```

Niveau 0 est **livrable et défendable** dès le début : une app d'exemple ou un test sur fixtures n'a pas besoin de délégation. L'important n'est pas de l'avoir, c'est d'avoir écrit qu'elle n'y est pas.

### 2. Identité, concurrence, dates — les trois pièges à sceller maintenant

- **PK GUID serveur.** Une canvas s'appuie sur l'id pour `Patch`/`LookUp`/`Remove`. Il doit être généré côté DataWorld et renvoyé à l'app à l'insert. Stocker en BLOB(16)/`uuid`, **jamais en texte** (jointures lentes, `LookUp` fragiles).
- **`rowversion`/etag par ligne.** L'ajout coûte une colonne et un check à l'update. Sans lui, deux écrans qui éditent la même ligne se marchent dessus et l'app ne le sait pas. Après coup, c'est une migration sur toutes les tables.
- **UTC partout**, types dans le YAML, pas dans les contraintes de la base. SQLite est à types mous, Postgres est strict, SQL Server a ses tics : si la vérité des types est dans les schémas, tu génères une DDL par dialecte au lieu de batailler les différences. Pas de `CHECK`/`ENUM` natif (pas portable).

### 3. Les colonnes calculées — le cadeau

Dataverse évalue les colonnes `calculated`/`rollup` dans son serveur. Toi tu as déjà un **moteur Power Fx qui les typer** (`engine/fx` sur `Formula` YAML). Donc DataWorld peut les évaluer **avec son propre moteur** au serveur. C'est une capacité que Microsoft ne donne pas hors de son cloud, gratuit ici, et légitime par construction : tes formules, ton moteur.

## Connexion à Hyperpower Canvas et aux tests

Le point de branchement est une **interface, pas un service** : `Microsoft.PowerFx` expose `Tabular`/`Connectors` comme abstraction de source de données — réimplémenter cette interface est le chemin propre. Un driver DataWorld :

```
formule Power Fx (récupérée par engine/fx typage/délégation)
        ↓ translation AST → SQL (niveaux 0-3)
driver DataWorld (SQLite / Postgres / SQL Server)
        ↓
TableValue → engine/fx (UpdateVariable) ; écritures → PATCH/DELETE/POST
```

Et comme **Runtime et tests passent par le même `EvalAsync`/`/event`**, DataWorld sert les deux sans distinction : `pp apps tests run` lance l'app avec un driver SQLite sur fixtures CSV → `TableValue` (pas de DataWorld serveur requis) ; `pp apps preview` et l'app réelle pointent sur un Postgres/SQLite persistant. Le runner de tests local gagne ainsi **la donnée déterministe** qui manquait à la piste Playwright du play link.

## Substituer les sources Dataverse d'une app (décisions actées)

Le remplacement n'est **pas une réécriture du `.msapr`** : l'app garde ses sources telles quelles (sync/pack honnêtes, Studio et la version publiée inchangés). La source n'est pour le runtime qu'**un nom + un schéma typé** ; c'est le runtime qui la **résout** :

```
resolveSource(name) →
   name ∈ tables/*.yaml connu   → driver DataWorld (schéma typé + délégation)
   sinon                        → refus explicite au démarrage
```

La clé de correspondance est le **nom de la table**, déjà déclaré dans les YAML. L'automatisme reste un **opt-in par table** avec **refus clair** — pas un swap silencieux.

Trois décisions tranchées :

1. **Surfaces proprement Dataverse : non supportées, point.** `Owner()`, `CdsView`, `BusinessProcessFlow`, les **actions** (`WadlMetadata` / `CdsActionInfo` — l'item retiré de la ROADMAP ressurgit ici)… Une app qui les utilise voit sa source **refusée au démarrage** avec un message nommant la fonction manquante. Refus clair > échec mystérieux à l'exécution. Ce n'est pas une dette à rembourser : c'est le périmètre.
2. **Utilisateur : on mocke un défaut, sans plus.** Pas de session ni de token en local. Le runtime **injecte un contexte utilisateur** (variable/config de test ou de preview) pour que `User().Email`, `Filter(x, ownerid = …)` et le `ownerid` des écritures se résolvent. Un défaut suffisant ; la fidélité d'identité n'est pas un objectif.
3. **Types qui n'existent pas en SQL pur : on se débrouille.** `Choice` (étiquettes ↔ entiers), **lookups** (jointure exposée en navigation imbriquée, `ThisItem.Customer.Name`), **n:n** (table d'intersection + `AddRelatedRecords`/`RemoveRelatedRecords`). C'est la part DataWorld du contrat minimal, pas un problème de connecteur. Le méta vient des YAML, donc le typage et le `$metadata` en découlent mécaniquement (`engine/fx/Types.cs`).

## Export DataWorld depuis Dataverse (piste « dataflow »)

Pour tester / preview une app sur DataWorld, il faut **extraire les données existantes de Dataverse** — mais **par solution**, pas en vrac : la solution déclare les tables qu'elle possède (`tables/*.yaml`, `pp tables pull`), donc **le périmètre d'extraction est connu**.

```
solution → tables déclarées → extraction par table (Web API / OData)
        → nettoyage : PK conservées, lookups résolus, choices en entiers,
          ownerid/createdon/modifiedon conservés, suppression des colonnes hors périmètre
        → chargement dans DataWorld (DDL depuis les YAML + INSERT)
```

Ce que la piste doit couvrir, et pourquoi c'est un sujet à part :

- **Les clés primaires GUID doivent être conservées** (sinon `LookUp`/`Patch`/relations d'une app existante cassent, et le contrôle de concurrence `rowversion` n'a plus de sens).
- **Les relations** (N:1 puis N:N) : ordre d'insertion imposé (parents avant enfants), tables d'intersection à reconstruire ; une extraction naïve par table casse les FK.
- **Le volume** : une vraie table Dataverse peut être énorme → pagination, sélection de colonnes, filtre `modifiedon` pour un export **incrémental**. Le niveau 0 de délégation (tout en mémoire) ne suffit pas côté export.
- **Les colonnes hors périmètre** : calculées/rollup (à ne **pas** recopier, DataWorld les réévalue via `engine/fx`), et tout ce qui relève du non-supporté.
- **Le cycle** : l'export se marie naturellement avec les pistes existantes de pp-toolkit — `pp data pull` (extractions pour déboguer/inspecter) et `pp data push` (upsert depuis CSV/YAML sur clés alternatives) de la ROADMAP. Une commande type `pp dataworld pull <Solution> [--incremental]` en serait la déclinaison, **sans** inventer de mécanisme neuf.

C'est une dépendance réelle pour la valeur du produit (sans données réalistes, un preview vaut peu) mais pas un prérequis du **runner de tests**, qui tourne déjà sur fixtures CSV niveau 0. À traiter comme un module distinct, après le contrat minimal.

## Model-driven simplifié : l'option B, plus facile qu'il n'y paraît

Un model-driven, fondamentalement, c'est **une UI pilotée par des méta-données** : une liste (vue = requête), un record (formulaire = éditeur de colonnes), une navigation (sitemap). Ça ne demande **aucune fonction impérative** (`Navigate`, `Patch`, `SubmitForm`), juste :

```
tables/*.yaml  →  vues (filtre + colonnes affichées)  →  requête SQL
             →  formulaires (layout de groupes de colonnes)  →  formulaire CRUD générique
```

C'est donc, sous un angle, **moins dur que le canvas** : pas de runtime de formules, pas de délégation de formules complexes, une UI CRUD générique. La vraie difficulté est l'expressivité (view personnaliser, forms conditionnels) — et ça se pilote par la même chose : **le méta YAML**. Un model-driven simplifié DataWorld est donc cohérent comme produit propre, et légalement aussi propre : il ne consomme que ton méta et ta base, rien d'un service Microsoft.

À décider comme produit distinct, pas comme extension du canvas : mêmes fondations, autre surface.

## Périmètre assumé (et pourquoi ce ne sont pas des obstacles)

Hors v1, **explicitement** : Dynamics/CRM, workflows/règles métier côté serveur, modèles de sécurité / RLS, plugins, ALM/solutions, API web personnalisées. Une app qui s'appuie sur un **trigger serveur Dataverse** ne marchera pas dans DataWorld — et c'est **attendu et documenté**, pas un bug. La RLS et les rôles (que pp-toolkit a en pistes) se brancheraient comme filtres du driver, le jour où le besoin est prouvé.

## Interop SQLite ↔ autres SQL

- **SQLite = le mode natif du projet** : un fichier, zéro infra, parfait pour dev / test / CI / offline / edge. C'est même ce qui rend le runner de tests déterministe.
- **Postgres** = le mode partagé (équipe, serveur). **SQL Server** = là où le client est déjà Microsoft-infra.
- La portabilité se joue sur un **dialecte de DDL + de types** au-dessus d'un noyau ANSI, **pas** sur des features serveur : les types viennent du YAML, les contraintes SQL restent minimales.
- ⚠️ Nuance de distribution : surveiller le SQL que tu **distribues** (binaires SQL Server), pas celui auquel tu te connectes. SQLite = domaine public, Postgres = ouvert → ça colle à l'angle DataWorld.

## Ordre de travail sensé (cohérent avec la roadmap canvas)

1. **méta YAML → DDL SQLite** + types, PK GUID, `rowversion`, audit, `owner`.
2. **driver niveau 0** (fetch + `TableValue`, aucune délégation) → branché sur le **runner de tests** avec fixtures CSV.
3. **tableau des fonctions déléguables** tenu comme spec, puis **abaisseur AST→SQL niveau 1** (`WHERE`/`ORDER BY`/`LIMIT`).
4. **écritures** (`Patch`/`Remove`/`Collect`) avec la concurrence ; puis n:n (`AddRelatedRecords`).
5. **colonnes calculées via `engine/fx`**.
6. niveaux de délégation suivants, Postgres/SQL Server, et — si le besoin est prouvé — le **model-driven simplifié**.

Le fil reste le même que pour les deux autres pistes : **la valeur est dans le hors-managé** (dev, test, CI, offline, air-gapped, edge), pas dans la baston frontale avec le service de Microsoft. DataWorld n'a pas besoin de gagner contre Dataverse ; il a besoin d'être **la base locale et déterministe** que Dataverse n'est pas, et que le runtime peut tester sans réseau.

## À vérifier avant d'en faire un argument

- *Licence* : ré-implémenter OData / un modèle de données ressemblant est un droit ; ré-héberger le service Microsoft ne l'est pas — **garder cette frontière visible** dans chaque décision de design.
- *Délégation fidélité* : le critère « même résultat que l'évaluation mémoire » doit être testé (une table de formules évaluées deux ways), pas juré.
- *N:n* : supportable (table d'intersection + deux fonctions), mais vérifier les cas où l'app attend une *collection typée* en navigation, côté typage `engine/fx`.
- *Le nom* : **DataWorld** est un nom de travail, à confirmer (et à vérifier côté marques déposées avant d'en faire une vitrine).

Code de référence : `engine/fx` (types + délégation), `tables/*.yaml` (le méta), [runtime canvas](../../canvas/README.md) (le moteur), [frontend](../../canvas/frontend/README.md) (la projection), `docs/tables.md` (pp-toolkit) (les schémas YAML actuels).
