# Données de l'hôte

Les sources de lignes et de connecteurs que l'hôte branche sur les ports de la lib : Dataverse (Web API), les connecteurs tabulaires (SharePoint, SQL Server, Excel), les connecteurs d'action en direct, et l'authentification. `Data/` ne dépend que du modèle de la lib. Contrat des ports, sémantique de table et magasin de test en mémoire : [lib `Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/fr/stores.md). [Retour](README.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Data/Dataverse.cs`, `Data/DataverseStore.cs` | tables Dataverse, Web API v9.2 |
| `Data/TabularStore.cs` | liste SharePoint, table SQL Server, tableau Excel |
| `Data/Connections.cs` | connexions de l'environnement, adresses des API |
| `Data/ConnectorClient.cs` | appel en direct d'un connecteur d'action |
| `Data/TokenHandler.cs` | jeton d'accès par requête |

## Brancher les ports

`Apps.LoadAsync(chemin, AppOptions)` est la voie unique — `test`, `dev <app>` et une app ouverte depuis la page ([hosting](hosting.md#http-de-lhôte)). Les options viennent de la ligne de commande et valent pour toute app ouverte par le processus.

| Option | Ce qui est branché |
|---|---|
| aucune | données de test et réponses simulées des `tests/` de l'app (magasin en mémoire de la lib) |
| `--dataverse <url>` | `DataverseStore` pour les tables Dataverse ; les sources tabulaires restent en mémoire |
| `--env <url>` | `TabularStore` pour une source tabulaire, `DataverseStore` pour les tables, `ConnectorClient` pour les connecteurs d'action ; `Connections` construit seulement si l'app a des connecteurs ou des sources tabulaires |

`--env` et `--dataverse` sont exclusifs (code 2). Une adresse locale n'est pas jetonisée : Dataworld répond comme la Web API sans authentification.

## Dataverse

`Dataverse(url, data, credential?)` : `HttpClient` sur `<org>/api/data/v9.2/`, jeton `<org>/.default`. `Store(source)` → `DataverseStore`. `EnvironmentIdAsync()` : identifiant de l'environnement Power Platform (`RetrieveCurrentOrganization`).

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

Choix : libellé ↔ valeur d'après les métadonnées de l'app (Oui/Non : valeur booléenne). Date : `yyyy-MM-dd` ; date-heure : UTC ISO. Erreur serveur : `RejectedException` (message du serveur).

### Relations N-N

| Opération | Web API |
|---|---|
| lignes liées | `GET <set>(<clé>)/<navigation>?$select=<clé visée>` (paresse, bornée à la limite de lignes) |
| associer | `POST <set>(<clé>)/<navigation>/$ref`, corps `{ "@odata.id": "<autre>(<cléLiée>)" }` ; déjà présente : **412**, ignoré (le player n'en fait pas une erreur) ; ligne ou cible absente : 404 |
| dissocier | `DELETE <set>(<clé>)/<navigation>(<cléLiée>)/$ref` ; absente : 204, sans effet |

Contrat relevé sur Dataworld (miroir de Dataverse, [api.md](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld/src/branch/main/docs/fr/api.md)). `$expand` d'une navigation N-N et filtre lambda (`any` / `all`) d'une navigation N-N : non pris en charge par le serveur, sans conséquence — Studio refuse une colonne N-N dans une condition.

### Pièces jointes

Notes (`annotation`) de la ligne qui portent un document, comme le player (relevé) :

| Opération | Web API |
|---|---|
| lire | `GET annotations?$select=annotationid,filename&$filter=_objectid_value eq <clé> and isdocument eq true&$orderby=createdon` ; `AbsoluteUri` : `<org>/api/data/v9.0/annotations%28<id>%29?%24select=documentbody%2Cmimetype` |
| joindre | `POST annotations`, corps `subject` et `filename` (le nom), `mimetype`, `documentbody` (base64), `objectid_<table>@odata.bind` |
| retirer | `PATCH annotations(<id>)`, `documentbody` et `filename` à `null` : la note reste, sans document (le player ne la supprime pas) |

## TabularStore

`TabularStore(connections, source)` : protocole des connecteurs tabulaires, `<connexion><BaseUrl>/datasets/<jeu>/tables/<table>/items[/<clé>]` (jeu encodé deux fois ; clé d'Excel par sa colonne clé). Connexion : `Connections.UrlAsync(api, Tabular.Connection)`.

- Lecture : `$top`, `$filter`, `$orderby` ; page de `$top=<taille>`, suivante par `@odata.nextLink` (le jeton ; SharePoint : `$skiptoken` sur l'`ID` de la dernière ligne), suivie sur l'origine de la page lue seulement ; nombre de lignes fixé et lecture non déléguée : pages suivies jusqu'à l'avoir. Colonnes lues : typées, hors `{…}` (système) ; colonnes écrites : hors `ReadOnly`.
- Agrégat : `$apply=filter(…)/aggregate(col with fonction as v)` ; aucune valeur : 0.
- OData v3 (SharePoint, `BaseUrl` = `/`) : `substringof`, `datetime'…'`. OData v4 (SQL Server, Excel, `/v2`) : `contains`, littéral ISO ; date-heure sans fuseau : telle quelle.
- Record (choix, personne) en objet, table en tableau (lecture et écriture) ; date illisible : son texte, que le moteur lit en erreur.
- Écritures : `POST`, `PATCH`, `DELETE` de la ligne. Corps de taille connue (le service refuse un flux). Pas d'upsert : le `PATCH` d'une ligne absente rend l'erreur du service ; `DELETE` d'une ligne absente (404) : `false`.
- Réponse en erreur : `RejectedException` (`<table> : <message du service>`).
- Relations N-N : non prises en charge (aucune relation sur un connecteur tabulaire) ; une source tabulaire ne porte pas de colonne N-N, `RelatedKeys` / `RelateAsync` / `UnrelateAsync` lèvent une erreur explicite.
- Pièces jointes (liste SharePoint, colonne `{Attachments}`) : `GET …/items/<id>/attachments`, `POST …/attachments?displayName=<nom>` (fichier brut, à son type), `DELETE …/attachments/<Id encodé>` ; `Reference` = `…/attachments/<Id encodé>/$value`.
- Valeurs d'une colonne de choix (`ValuesAsync` du port `IChoiceValues`, lues par `__Choices`) : `GET …/tables/<table>/entities/<id>`, `value[].Value`.

## Connecteurs d'action en direct

`ConnectorClient(connections)` (mode `--env`) : connexion = `Connections.UrlAsync(connector.Api)`. Chemin sans `/{connectionId}`, paramètres de chemin / requête (échappés) / en-tête, champs du corps en JSON (corps de taille connue : le service refuse un flux). Défaut des paramètres obligatoires absents (en-tête `Content-Type`). Réponse en erreur : `RejectedException` (message du service). Image : data URI.

`Connections(environnement, credential)` : `Http` (jeton `apihub.azure.com`) pour appeler les connecteurs ; `UrlAsync(api, connexion?)` : adresse de l'API (`primaryRuntimeUrl` de l'API Power Apps, jeton `service.powerapps.com`) + connexion : celle de l'app si elle est `Connected` dans l'environnement, sinon la première `Connected`. Aucune : `RejectedException`. Résolution mise en cache. `Message(texte)` : message d'une réponse en erreur (`error.message`, `message`, `Message`).

## TokenHandler

`DelegatingHandler` : ajoute `Authorization: Bearer` à chaque requête, jeton gardé jusqu'à 5 minutes avant son expiration. Credential : `DefaultAzureCredential` (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` en CI, session `az` en dev).

## Étendre

- Nouvelle source : une classe `ITableStore` dans `Data/`, branchée par `RunContext.Store` dans `Apps.LoadAsync` ; rien dans le moteur.
- Nouvelle condition : traduction dans `DataverseStore.Filter` et `TabularStore.Filter`, avec celle de `MemoryStore` dans la lib — les trois doivent rester équivalentes (tests en direct, [testing](testing.md#tests-de-lhôte)).
- Nouveau type de colonne : conversion lecture / écriture dans chaque store.
- Autre transport de connecteur : une implémentation d'`IConnectorService` fournie par `RunContext.Connectors`.
