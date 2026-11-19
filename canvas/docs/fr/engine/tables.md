# Tables

Tables typées (Dataverse, connecteurs tabulaires) et collections : valeurs, cache, écritures, contraintes, lookups et relations, erreurs d'écriture. Parties de `Runtime` (`partial`). Les lignes viennent d'un [store](stores.md) ; les lectures déléguées : [delegation](delegation.md). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Execution/Runtime.Data.cs` | table typée : `SourceTable`, lookups, relations, conversions, contraintes, `Validate`, `Defaults`, `Relate` |
| `Execution/Runtime.Attachments.cs` | pièces jointes d'une ligne : lecture (`AttachmentTable`), écriture après la ligne |
| `Execution/Runtime.Tables.cs` | `Remove`, `RemoveIf`, `UpdateIf`, `Update`, `GroupBy`, `Ungroup`, `Collection` |
| `Execution/Runtime.Functions.cs` | `Errors`, `Revert`, `DataSourceInfo`, `RecordInfo` |

## Création

`DataTable(nom, type)` (au `Reset`) : source avec clé primaire → `store = RunContext.Store(source)` ou `MemoryStore` sur les données de test (propriétaire : `EntraObjectId` de `User()`), puis `SourceTable` sur `store.Read(AppData.RowLimit)`. Sans clé : `SourceTable` sans store (cache seul).

Une collection (variable `Collect`) est un `Collection` : `TableValue` en mémoire, dont chaque écriture invalide sa variable ; `Copy(variable)` pour `Set` / `UpdateContext` (`Stored`).

## SourceTable

`TableValue` qui garde ses lignes (`Current`) en cache, comme Power Apps entre deux `Refresh`.

- **Écriture** : dans le store, puis dans le cache. `PatchCoreAsync`, `AppendAsync`, `RemoveAsync`. Le moteur copie la table avant chaque modification et range la copie dans sa variable : la copie garde le store. `Detach(variable)` (`Stored`, utilisé par `Set` / `UpdateContext`) : copie sans store.
- **Réactivité** : chaque table porte l'atome de sa variable (`v:<nom>`) ; toute écriture (`PatchCoreAsync`, `AppendAsync`, `RemoveAsync`, `ReplaceFieldAsync`, `Refresh`) l'invalide, avec les cellules qui l'ont lue ([runtime](runtime.md#réactivité)). Lookups et relations lisent la table liée par `CurrentRows`, qui relève cet atome.
- **Ligne retrouvée** (`IndexOf`) : par clé primaire, sinon par ses champs de valeur simple (la comparaison du moteur échoue sur les colonnes image, fichier, relations).
- **Patch** : clé jamais modifiée. Record de base sans clé (`Patch(T, Defaults(T), …)`) : la ligne est créée avec ses valeurs par défaut et `AppendAsync` (re)vient dans le cache. Ligne avec clé introuvable (supprimée entre-temps, clé inventée) : recréée avec les **seuls changements et la clé** — les autres champs de la base ne sont pas repris (relevé au player : une colonne de choix et une monétaire sans défaut restent vides, une colonne avec défaut prend son défaut, le propriétaire devient l'utilisateur qui écrit — posés par la plateforme, pas par le `PATCH`) — comme le fait Dataverse (upsert). Avec une clé, la source est d'abord interrogée par la clé : ligne présente (hors du cache, requête déléguée) : modifiée, le cache reste tel quel ; absente : `UpdateAsync` reçoit les changements (`Merged`, colonne en lecture seule et vides exclus), la source et le cache ont la même ligne. `Merged` : les changements d'abord ; la base prête ses champs sauf dans la recréation d'une ligne avec clé, où elle ne prête que la clé. Table d'un connecteur tabulaire : pas d'upsert, l'erreur du service est rendue.
- **`Refresh`** : relit le store. **`Clear`, `ClearCollect`** : refusés.
- **Lecture déléguée** : `QueryAsync(TableQuery)` (une `QueryTable`, [delegation](delegation.md)), `PageAsync` (une page), `AggregateAsync(...)` : lignes lues dans le store hors du cache. `All` : toutes les lignes en requête déléguée, celles d'une galerie dont `Items` est la table (relue après un `Refresh`). Aucune valeur : vide, ou division par zéro pour une moyenne.
- Écriture refusée par le store (`RejectedException`) : `ErrorValue` `ErrorKind.Sync` (`Write`).

## Conversions

- `Row(source, ligne, type)` : ligne du store → record du type de la table. `Field` : relation 1-N = lignes de la table liée dont un lookup vise la ligne (`RelatedTable`) ; relation N-N = lignes de l'autre table associées à la ligne (`RelatedManyTable`) ; lookup = `LinkedRecord`.
- Pièces jointes (`Runtime.Attachments`) : colonne `{Attachments}` = `AttachmentTable`, lue dans le store à la première énumération puis gardée par ligne. Écrite à part, après la ligne (`Patch`, `Collect`, `SubmitForm`) : la table voulue est comparée par `Value` aux pièces de la ligne, une pièce absente est retirée (`DetachAsync`), un fichier déposé est joint (`AttachAsync`, nom de `Name`, `DisplayName` ou du dépôt), puis la ligne est relue.
- `Value(column, valeur, type)` : valeur du store → valeur Power Fx. Lookup vers une table absente ou plusieurs (propriétaire) : renseigné, sans champs lus.
- `Raw(source, record)` : record → ligne du store ; colonnes stockées présentes, vide en `null`, nom ou nom d'affichage du champ. Lookup multi-tables : jamais écrit. Record / table (choix, personne) : champs renseignés.
- `LinkedRecord` : ligne visée relue à chaque accès ; sa clé seule si supprimée. `RelatedTable` : lignes de la table liée (`Source`, `Target`, `Lookup`). `RelatedManyTable` : lignes de l'autre table dont les clés sont associées (`Source`, `Target`, `Navigation`) — les clés liées viennent du store (`RelatedKeys` : suivi en mémoire, ou lecture par navigation en direct), non d'un lookup dans le cache. `Lazy` / `RecordView` : conversion au type à la lecture de chaque champ (profondeur bornée par `Types.LinkDepth`, une conversion immédiate suivrait les relations sans fin).

## Contraintes

| Contrôle | Quand | Erreur |
|---|---|---|
| texte > `MaxLength` | écriture | `ConstraintViolated`, `Column` renseignée |
| colonne requise vide | ajout dans une table de connecteur tabulaire (même avec valeur par défaut SQL Server) | `MissingRequired` |
| colonne requise vide, clé | `Update` d'une table Dataverse | `MissingRequired` ; clé renseignée : `GeneratedValue` |

`Validate(T, "colonne", valeur)` et `Validate(T, ligne, changements)` : `Violation` vérifie dans l'ordre `Required` (vide ; `""` est renseigné), `MaxLength`, `MinValue`, `MaxValue`, avec les messages de Studio. Forme record : chaque colonne des changements, dans l'ordre écrit, que le record garde (`GetOriginalFieldsAsync`). Collection : toujours vide.

`Defaults(T)` : record de la forme de `T`, valeurs par défaut du `.msapr`, vide sinon.

## Relations

`Relate(relation, ligne)` / `Unrelate` :

- **1-N** (sur une `RelatedTable`) : le lookup (`ReferencingAttribute`) de la ligne visée dans la table liée est mis à la ligne de la relation, ou vidé (`Unrelate`, seulement s'il vise cette ligne). Introuvable ou hors relation : `NotFound`, rien de changé.
- **N-N** (sur une `RelatedManyTable`) : l'association passe par le store (`RelateAsync` / `UnrelateAsync`), comme au player — voir [stores](stores.md#relations-n-n). La ligne visée est d'abord retrouvée dans le cache de la table liée comme pour `Patch` : introuvable → `NotFound`, rien de changé (règle relevée identique au 1-N). Déjà associée (`Relate`) ou non associée (`Unrelate`) : sans effet ni erreur (relevé au player). L'association écrite, les atomes des deux tables sont invalidés pour la [réactivité](runtime.md#réactivité).

**Limite** : sur les cas où la formule Power Apps pourrait différer de la source (`Relate` d'une association déjà présente, `Unrelate` d'une association absente), le runtime applique la sémantique de la source, mesurée en direct — non relevée au player ([support](../support.md#tables)).

## Modifications

`Runtime.Tables` : conditions et changements évalués sur toutes les lignes avant la première écriture ; les écritures passent par la table.

- `Remove(T, lignes…)`, `Remove(T, table)`, `RemoveFlags.All` (toutes les copies, collections). Ligne supprimée par sa clé, en cache ou non ; absente de la source (`DeleteAsync` : `false`) ou introuvable : `NotFound` (message de Studio, `RemoveNotFound`), la ligne quitte le cache, les précédentes restent retirées. Remplace celui du moteur.
- `RemoveIf(T, c…)` : lignes dont toutes les conditions sont vraies.
- `UpdateIf(T, c, changements, …)` : changements de la première condition vraie, évalués dans la ligne ; chaque ligne écrite même après un échec ; erreurs de toutes les lignes.
- `Update(T, ancienne, nouvelle, RemoveFlags.All?)` : ligne remplacée en entier, colonnes absentes vides.
- `GroupBy(T, c…, g)` : une ligne par valeur distincte (comparées par `Same`), ordre de première apparition ; `Ungroup(T, g)` : une ligne par ligne de `g`, colonnes de `T` prioritaires.
- `Collection` : ligne visée retrouvée par `Same` (colonnes table ignorées : le moteur échoue dessus) ; `Remove` retire la première copie, toutes avec `All` ; ligne introuvable : `NotFound` (« L’enregistrement spécifié est introuvable. », la bannière de Studio). `Patch` d'une ligne introuvable : le moteur ajoute les seuls changements (comme Studio).
- `InRow(argument, ligne)` : évalue un argument `L` ([typing](typing.md#canvaslibrary)) dans la ligne.

## Erreurs d'écriture

- `__Track("T", "Patch", expr)` (réécriture de `Patch`, `Collect`, `Update`, `UpdateIf` sur une table) reçoit l'erreur de l'écriture au lieu de la propager, et la note.
- `Rejection(Column, Record)` attachée à chaque erreur (`_rejections`) ; `Rejected(...)` fabrique l'`ErrorValue`.
- `_sourceErrors[table]` : erreurs gardées par ligne. Un échec remplace celles de sa ligne et ajoute les siennes (une par colonne ou ligne rejetée) ; une écriture réussie efface celles de sa ligne. Collections : aucune erreur de source.
- `Errors(T, record?)` : table `Record`, `Column` (nom Web API), `Message`, `Error`. `Revert` les efface. Le `Remove` d'une ligne introuvable n'y figure pas.
- `DataSourceInfo(T, info, colonne)` : `DisplayName`, `Required`, `MaxLength`, `MinValue`, `MaxValue` d'après le `.msapr` ; permissions toujours vraies ; collections : tout permis. `RecordInfo` : vrai sur une ligne Dataverse, faux sur un record vide, erreur ailleurs.

## Étendre

- Nouvelle contrainte vérifiée à l'écriture : `Runtime.Data` (près de `TooLong`), et `Violation` pour `Validate`.
- Nouveau type de colonne : `Row` / `Value` / `Raw`, et les [stores](stores.md).
- Nouvelle fonction de modification : `Runtime.Tables`, signature dans `CanvasLibrary` (argument `M`), réécriture `__Track` si les erreurs doivent être notées.
