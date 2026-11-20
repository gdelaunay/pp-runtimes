# Sources de lignes

Fournissent les lignes d'une table typée et reçoivent ses écritures : mémoire, Dataverse, connecteur tabulaire. `Data/` ne dépend que de [model](model.md) ; la sémantique de table (cache, clé, contraintes) est dans le runtime ([tables](tables.md)). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Data/ITableStore.cs` | contrat, `RejectedException` |
| `Data/Associations.cs` | `SeedAssociation` (association d'une donnée de test) ; suivi des associations N-N en mémoire, partagé entre les deux tables d'un rapport |
| `Data/TableQuery.cs` | requête déléguée : `TableQuery`, `Condition`, `Order`, `Aggregate`, `Op` |
| `Data/MemoryStore.cs` | lignes en mémoire (données de test) |
| `Data/Dataverse.cs`, `DataverseStore.cs` | Dataverse, Web API v9.2 |
| `Data/TabularStore.cs` | liste SharePoint, table SQL Server, tableau Excel |
| `Data/Connections.cs` | connexions du service de connecteurs |
| `Data/TokenHandler.cs` | jeton d'accès par requête |

## Contrat `ITableStore`

| Membre | Rôle |
|---|---|
| `Read(limite)` | premières lignes, jusqu'à la limite de lignes de données de l'app (`AppData.RowLimit`) : lecture non déléguée |
| `QueryAsync(TableQuery, taille, jeton?)` | `Page` de la requête, triée : `taille` lignes au plus, la première (jeton nul) ou la suivante (`Page.Next` de la précédente ; nul : dernière page) ; nombre de lignes fixé (`Top`) : toutes d'une page |
| `AggregateAsync(query, aggregate, colonne?)` | `Count`, `Sum`, `Average`, `Min`, `Max` ; aucune valeur : 0 ; colonne vide ignorée ; moyenne d'une colonne entière tronquée ; `MaxAggregateRows` (50 000), sauf le comptage d'une table entière (Dataverse : `RetrieveTotalRecordCount`) |
| `InsertAsync(valeurs)` | ligne telle que la source l'a enregistrée (clé générée) |
| `UpdateAsync(clé, changements)` | `null` vide la colonne ; ligne absente : créée avec sa clé (upsert) |
| `DeleteAsync(clé)` | `false` : la ligne est absente de la source |
| `RelatedKeys(navigation, clé, limite)` | relations N-N : clés des lignes de l'autre table associées (navigation = `Column.Name` d'une colonne `ManyToMany`), jusqu'à la limite de lignes |
| `RelateAsync(navigation, clé, cléLiée)` | associer deux lignes ; déjà associée : `RejectedException` (Dataverse 412) |
| `UnrelateAsync(navigation, clé, cléLiée)` | dissocier ; non associée : sans effet |
| `ImageAsync(clé, colonne, full)` | octets de l'image d'une ligne dont la colonne vaut `SourceImage` (miniature, ou format réel) ; `null` : pas d'image. Dataverse seulement |
| `Attachments(clé)` | pièces jointes d'une ligne (`SourceAttachment` : `Id`, nom, `AbsoluteUri`, `Reference` : adresse du contenu par le connecteur, liste SharePoint), dans l'ordre de la source |
| `AttachAsync(clé, nom, type, octets)` | joindre un fichier à une ligne |
| `DetachAsync(clé, id)` | retirer une pièce jointe d'une ligne |

**Format des lignes** (aussi celui des données de test) : colonne (`Column.Name`) → `string`, `double`, `bool`, `DateTime`, `Guid`, liste de libellés (choix multiple), dictionnaire des champs (colonne record), liste de dictionnaires (colonne table). Choix en libellé, lookup en `Guid` de la ligne visée, colonne absente : vide. Clé : `Guid` (Dataverse), `double` (SharePoint), texte (Excel).

`RejectedException` : écriture ou lecture refusée par la source ; le runtime la rend en erreur Power Fx.

`Condition` : `Comparison(colonne, Op, valeur)` (`Eq`/`Ne` nul : vide ou non), `StartsWith`, `Contains`, `All`, `Any` (vide : aucune ligne), `Not`. `TableQuery(Where, OrderBy, Top)`.

## MemoryStore

Copie des lignes de test. Reproduit la sémantique mesurée en direct :

- lecture plafonnée à la limite, pages d'une requête repérées par leur position (jeton), agrégat refusé au-delà de `MaxAggregateRows` (`AggregateQueryRecordLimit exceeded`) ;
- textes comparés sans tenir compte de la casse ; Dataverse : ni des accents (`IgnoreNonSpace`) ; connecteurs tabulaires : accents significatifs ;
- colonne vide : différente de toute valeur, ni inférieure ni supérieure, triée avant les valeurs (après en décroissant) ; choix Dataverse trié sur la valeur de l'option (`OptionValues`), pas le libellé ;
- clé générée à l'ajout (Dataverse : `Guid` ; liste : numéro suivant ; Excel texte : `Guid` en `N`), jamais modifiée ; modification d'une ligne absente : créée avec sa clé (upsert, comme Dataverse), propriétaire compris, refusée pour un connecteur tabulaire (`RejectedException`, comme le service) ; suppression d'une ligne absente : `false` ;
- propriétaire (`ownerid`, table Dataverse qui l'a) : l'utilisateur courant, pour les lignes qui n'en ont pas et à l'ajout.
- pièces jointes : par ligne, dans l'ordre d'ajout ; `AbsoluteUri` : `memory:<id>`.

**Relations N-N** : `MemoryStore` ne stocke pas les associations (elles portent sur deux tables) ; il les lit et écrit dans un `Associations` partagé entre les `MemoryStore` d'une app (créé au `Reset` de `Runtime`, peuplé des `SeedAssociation` des données de test). La paire est rangée sous sa forme canonique (clé Entity1, clé Entity2) par table d'intersection, lue des deux côtés. Sémantique du player : `RelateAsync` d'une association déjà présente et `UnrelateAsync` d'une association absente ne font rien.

## Dataverse

`Dataverse(url, data, credential?)` : `HttpClient` sur `<org>/api/data/v9.2/`, jeton `<org>/.default` (adresse locale : aucun jeton, service compatible de `database/`). `Store(source)` → `DataverseStore`. `EnvironmentIdAsync()` : identifiant de l'environnement Power Platform (`RetrieveCurrentOrganization`).

`DataverseStore` : colonnes lues = types `Text`, `Number`, `Boolean`, `Guid`, `Date`, `DateTime`, `Choice`, `Choices`, `Lookup` (attribut `_x_value` pour un lookup), `Image` (sa version `<colonne>_timestamp` seule, en `SourceImage` ; vide sans image).

| Opération | Web API |
|---|---|
| lecture | `$select`, pages de `Prefer: odata.maxpagesize` (5000 au plus) suivies jusqu'à la limite |
| requête | `$filter`, `$orderby` ; page de `Prefer: odata.maxpagesize=<taille>`, suivante par `@odata.nextLink` (le jeton ; lien absolu de Dataverse ou relatif à la racine du service de Dataworld, suivi sur l'hôte de l'environnement seulement) ; nombre de lignes fixé : `$top`, sans pagination |
| agrégat | `$apply=filter(…)/aggregate(… , $count as n)` ; moyenne = somme / nombre (tronquée si entière) ; colonne vide écartée par un filtre |
| ajout | `POST`, `Prefer: return=representation` |
| modification | `PATCH <entité>(<clé>)` sans `If-Match`, `Prefer: return=representation` (upsert : une ligne absente est créée avec sa clé — forme relevée sur le réseau du player, qui ajoute `odata.include-annotations=*`, sans usage ici) ; seules les colonnes qui diffèrent de la ligne connue ; lookup : `@odata.bind` ; lookup vidé : `"_<lookup>_value": null` dans le même `PATCH`, avec l'en-tête `AutoDisassociate: true` (relevé au player) |
| suppression | `DELETE` (404 : `false`, sans erreur) |
| image | `GET <set>(<clé>)/<colonne>/$value` (miniature), `?size=full` (format réel ; 204 si la colonne ne le garde pas : pas d'image) |

Choix : libellé ↔ valeur d'après `AppData.OptionValues` (Oui/Non : valeur booléenne). Date : `yyyy-MM-dd` ; date-heure : UTC ISO. Erreur serveur : `RejectedException` (message du serveur).

### Relations N-N

| Opération | Web API |
|---|---|
| lignes liées | `GET <set>(<clé>)/<navigation>?$select=<clé visée>` (paresse, bornée à la limite de lignes) |
| associer | `POST <set>(<clé>)/<navigation>/$ref`, corps `{ "@odata.id": "<autre>(<cléLiée>)" }` ; déjà présente : **412**, ignoré (le player n'en fait pas une erreur) ; ligne ou cible absente : 404 |
| dissocier | `DELETE <set>(<clé>)/<navigation>(<cléLiée>)/$ref` ; absente : 204, sans effet |

Contrat relevé sur Dataworld (miroir de Dataverse, [database/docs/fr/api.md](../../../../database/docs/fr/api.md)). `$expand` d'une navigation N-N et filtre lambda (`any` / `all`) d'une navigation N-N : non pris en charge par le serveur, sans conséquence : Studio refuse une colonne N-N dans une condition ([delegation](delegation.md)).

### Pièces jointes

Notes (`annotation`) de la ligne qui portent un document, comme le player (relevé) :

| Opération | Web API |
|---|---|
| lire | `GET annotations?$select=annotationid,filename&$filter=_objectid_value eq <clé> and isdocument eq true&$orderby=createdon` ; `AbsoluteUri` : `<org>/api/data/v9.0/annotations%28<id>%29?%24select=documentbody%2Cmimetype` |
| joindre | `POST annotations`, corps `subject` et `filename` (le nom), `mimetype`, `documentbody` (base64), `objectid_<table>@odata.bind` |
| retirer | `PATCH annotations(<id>)`, `documentbody` et `filename` à `null` : la note reste, sans document (le player ne la supprime pas) |

## TabularStore

`TabularStore(connections, source)` : protocole des connecteurs tabulaires, `<connexion><BaseUrl>/datasets/<jeu>/tables/<table>/items[/<clé>]` (`Tabular.Encode` : jeu encodé deux fois ; `KeyQuery` : colonne clé d'Excel). Connexion : `Connections.UrlAsync(api, Tabular.Connection)`.

- Lecture : `$top`, `$filter`, `$orderby` ; page de `$top=<taille>`, suivante par `@odata.nextLink` (le jeton ; SharePoint : `$skiptoken` sur l'`ID` de la dernière ligne), suivie sur l'origine de la page lue seulement ; nombre de lignes fixé et lecture non déléguée : pages suivies jusqu'à l'avoir. Colonnes lues : typées, hors `{…}` (système) ; colonnes écrites : hors `ReadOnly`.
- Agrégat : `$apply=filter(…)/aggregate(col with fonction as v)` ; aucune valeur : 0.
- OData v3 (SharePoint, `BaseUrl` = `/`) : `substringof`, `datetime'…'`. OData v4 (SQL Server, Excel, `/v2`) : `contains`, littéral ISO ; date-heure sans fuseau (`Unzoned`) : telle quelle.
- Record (choix, personne) en objet, table en tableau (lecture et écriture) ; date illisible : son texte, que le runtime lit en erreur.
- Écritures : `POST`, `PATCH`, `DELETE` de la ligne. Corps de taille connue (le service refuse un flux). Pas d'upsert : le `PATCH` d'une ligne absente rend l'erreur du service ; `DELETE` d'une ligne absente (404) : `false`.
- Réponse en erreur : `RejectedException` (`<table> : <message du service>`).
- Relations N-N : non prises en charge (aucune relation sur un connecteur tabulaire) ; une source tabulaire ne porte pas de colonne N-N, `RelatedKeys` / `RelateAsync` / `UnrelateAsync` lèvent une erreur explicite.
- Pièces jointes (liste SharePoint, colonne `{Attachments}`) : `GET …/items/<id>/attachments`, `POST …/attachments?displayName=<nom>` (fichier brut, à son type), `DELETE …/attachments/<Id encodé>` ; `Reference` = `…/attachments/<Id encodé>/$value`.
- Choix d'une colonne de liste (`ValuesAsync`, `Column.Values`) : `GET …/tables/<table>/entities/<id>/values`, `value[].Value`.

## Connections

`Connections(environnement, credential)` : `Http` (jeton `apihub.azure.com`) pour appeler les connecteurs ; `UrlAsync(api, connexion?)` : adresse de l'API (`primaryRuntimeUrl` de l'API Power Apps, jeton `service.powerapps.com`) + connexion : celle de l'app si elle est `Connected` dans l'environnement, sinon la première `Connected`. Aucune : `RejectedException`. Résolution mise en cache. `Message(texte)` : message d'une réponse en erreur (`error.message`, `message`, `Message`).

## TokenHandler

`DelegatingHandler` : ajoute `Authorization: Bearer` à chaque requête, jeton gardé jusqu'à 5 minutes avant son expiration. Credential : `DefaultAzureCredential` (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` en CI, session `az` en dev).

## Étendre

- Nouvelle source : classe `ITableStore` dans `Data/`, branchée dans `Program` (`RunContext.Store`).
- Nouvelle condition : `Condition` + traduction dans `MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter` (les trois restent équivalentes : tests `…Matches…` en direct, voir [testing](testing.md#tests-du-moteur)).
- Nouveau type de colonne : conversion lecture / écriture dans chaque store.
