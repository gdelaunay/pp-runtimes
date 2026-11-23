# Web API

Routes, écritures, métadonnées et erreurs, sous `/api/data/v9.2/`, sans authentification. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Program.cs` | CLI `serve` : base, import des `.msapr`, données initiales, écoute |
| `I18n.cs`, `en.json` | messages de la CLI et du chargement en français ou en anglais (`PP_LANG`, sinon la langue du système) ; `T($"…")`, clé : le texte français |
| `Server.cs` | application web (adresse d'écoute ou serveur de test) |
| `Api/WebApi.cs` | routes, `Prefer`, réponses |
| `Api/Writes.cs` | création, modification, suppression, lookups, associations N-N |
| `Api/Definitions.cs` | `EntityDefinitions` ; mise en forme de collections JSON (`$select`, `$filter`, `$expand`) |
| `Api/Platform.cs` | `WhoAmI`, organisation, langues, solutions |
| `Api/ODataException.cs` | erreur renvoyée au client |

## Routes

| Méthode | Chemin | Réponse |
|---|---|---|
| `GET` | `` | jeux d'entités |
| `GET` | `EntityDefinitions…` | métadonnées ([ci-dessous](#métadonnées)) |
| `GET` | `WhoAmI`, `RetrieveCurrentOrganization(…)`, `RetrieveTotalRecordCount(…)`, `organizations`, `RetrieveProvisionedLanguages()`, `solutions` | plateforme ([ci-dessous](#plateforme)) |
| `GET` | `<set>` | lignes ([odata](odata.md#lecture)), ou agrégat avec `$apply` |
| `GET` | `<set>(<id>)` | ligne ; absente : 404 |
| `POST` | `<set>` | 204 et `OData-EntityId` ; `Prefer: return=representation` : 201 et la ligne (`$select` respecté) |
| `PATCH` | `<set>(<id>)` | 204 (200 et la ligne avec `return=representation`) ; avec l'en-tête `AutoDisassociate: true` (envoyé par le player), un lookup se vide aussi par `"_<lookup>_value": null` |
| `DELETE` | `<set>(<id>)` | 204 |
| `GET` | `<set>(<id>)/<navigation>` | lignes liées : 1-N (propriété de la table visée par le lookup), N-N ; mêmes options qu'une lecture |
| `PUT` | `<set>(<id>)/<navigation>/$ref` | lookup posé (`{ "@odata.id": "<set>(<id>)" }`) |
| `DELETE` | `<set>(<id>)/<navigation>/$ref` | lookup vidé |
| `POST` | `<set>(<id>)/<navigation>/$ref` | association N-N (`{ "@odata.id": "<set>(<id>)" }`) ; déjà présente : 412 |
| `DELETE` | `<set>(<id>)/<navigation>(<id>)/$ref` | association N-N retirée (absente : sans effet) |

Options acceptées : `$select`, `$filter`, `$orderby`, `$top`, `$skiptoken`, `$apply`, `$expand` (lookups) ; toute autre (`$count`…) : 400. Clé : GUID seulement (clé alternative : 400). Jeu d'entités inconnu : 404.

## Écritures

Corps : nom logique → valeur ; `<navigation>@odata.bind` : `/<set>(<id>)` (ou URL complète), ligne visée vérifiée si sa table est connue (sinon gardée telle quelle) ; autres annotations (`@…`) ignorées.

- Propriété inconnue, ou lookup écrit directement : 400 (`Invalid property…`).
- Colonne calculée, ou non modifiable à la création (`IsValidForCreate`) / à la modification (`IsValidForUpdate`) : ignorée. La clé primaire peut être donnée à la création.
- **Création** : clé fournie ou GUID générée ; clé déjà prise : 412. Booléen absent : sa valeur par défaut.
- **Modification** : `If-Match: *` : ligne existante exigée (404 sinon) ; `If-Match: W/"<n>"` : version de la ligne exigée (412 sinon) ; `If-None-Match: *` : création seulement (412 si la ligne existe) ; sans l'un ni l'autre : création si la ligne n'existe pas (upsert).
- **Suppression** : ligne absente : 404. Lignes qui la visent, selon la relation : `Cascade` supprimées (récursivement), `RemoveLink` détachées, `Restrict` suppression refusée (400), `NoCascade` laissées ; associations N-N de la ligne retirées. En une transaction.

Colonnes système renseignées par le service, si la table les a :

| Colonne | Création | Modification |
|---|---|---|
| `createdon`, `modifiedon` | maintenant (UTC) | `modifiedon` |
| `createdby`, `modifiedby` | utilisateur du service | `modifiedby` |
| `ownerid`, `owninguser` | utilisateur du service (sauf `ownerid@odata.bind`) | |
| `versionnumber` | suivant de la table | suivant |
| `statecode` | 0 | posé, ou celui du `statuscode` posé |
| `statuscode` | statut par défaut de l'état | posé ; état seul posé : son statut par défaut |

Utilisateur du service : GUID fixe, celui de `WhoAmI`.

## Notes (annotation)

Table intégrée (`Schema/Annotation.cs`), hors `.msapr` : le jeu `annotations`, comme Dataverse — le runtime canvas y lit et écrit les pièces jointes des lignes (colonne `Attachments`). Lue et écrite comme toute table.

| Colonne | Rôle |
|---|---|
| `annotationid` | clé |
| `subject`, `filename`, `mimetype`, `documentbody` | sujet, nom du fichier, type, contenu (base64) |
| `isdocument` | maintenu par le service : vrai quand `documentbody` est posé |
| `objectid` (`_objectid_value`) | ligne visée, posée par `objectid_<table>@odata.bind` ; `objecttypecode` : nom logique de sa table |
| `createdon`, `modifiedon`, `versionnumber` | colonnes système |

- Regard vers chaque table connue (navigation `objectid_<table>`, `Cascade`) : supprimer une ligne supprime ses notes.
- Documents d'une ligne : `GET annotations?$filter=_objectid_value eq <clé> and isdocument eq true&$orderby=createdon`.
- Retrait d'un document : `PATCH annotations(<id>)` avec `documentbody` et `filename` à `null` — la note reste, `isdocument` faux (le player ne la supprime pas).

## Relations N-N

Forme dans le `.msapr` et retenue par la base : [schema](schema.md#relations-n-n). Contrat pour le client : `<navigation>` est `Entity1NavigationPropertyName` (vu de la table 1) ou `Entity2NavigationPropertyName` (vu de la table 2) ; les lignes liées se lisent des deux côtés. `<autre>` et `<idAutre>` : jeu d'entités et clé d'une ligne de l'autre table.

| Dessein | Requête | Réponse |
|---|---|---|
| lire les lignes liées | `GET <set>(<id>)/<navigation>` | lignes de l'autre table, comme une lecture ([odata](odata.md#lecture)) |
| associer | `POST <set>(<id>)/<navigation>/$ref`, corps `{ "@odata.id": "<autre>(<idAutre>)" }` | 204 ; association déjà présente : **412** `0x80040237` (`Cannot insert duplicate key.`) ; ligne ou cible absente : 404 `0x80040217` ; jeu d'entités de la cible inattendu : 400 |
| dissocier | `DELETE <set>(<id>)/<navigation>(<idAutre>)/$ref` | 204 ; association absente : sans effet (204) |

Supprimer une ligne retire ses associations des deux côtés ([écritures](#écritures)).

Non pris en charge : `$expand` d'une navigation N-N (`$expand` : lookups seuls, [odata](odata.md#lecture)) et les opérateurs lambda d'une navigation N-N (`$filter=<navigation>/any(c:c/<colonne> eq …)`, `all` : non analysés, 400). Le client qui veut filtrer sur un rapport N-N le délègue depuis l'autre côté (`GET <autre>(<idAutre>)/<navigation>`) ou filtre après lecture des associations.

## Métadonnées

`EntityDefinitions` : `EntityMetadata` de chaque table tel que gardé ([schema](schema.md)), en lecture seule (autres méthodes : 405).

| Chemin | Réponse |
|---|---|
| `EntityDefinitions` | tables ; `$filter` sur les propriétés simples (`EntitySetName eq '…'`) |
| `EntityDefinitions(LogicalName='<table>')`, `EntityDefinitions(<MetadataId>)` | une table ; inconnue : 404 |
| `…/Attributes`, `…/ManyToOneRelationships`, `…/OneToManyRelationships`, `…/ManyToManyRelationships`, `…/Keys` | collection de la table |
| `…/Attributes/Microsoft.Dynamics.CRM.<Type>AttributeMetadata` | colonnes de ce type (`Picklist`, `Boolean`, `DateTime`…) |
| `…/Attributes(LogicalName='<colonne>')` | une colonne |

- `$select` : propriétés simples (toutes sans `$select`), `MetadataId` toujours.
- `$expand` : `Attributes`, `Keys`, relations ; `OptionSet`, `GlobalOptionSet` d'une colonne ; options imbriquées `$select`, `$filter`, `$expand` (séparées par `;`).
- Propriétés absentes du `.msapr` : `Keys` (collection vide), et ce que Studio n'enregistre pas.

## Plateforme

Déduite du schéma, pour les clients qui lisent le contexte d'un environnement (pp-toolkit) :

| Chemin | Réponse |
|---|---|
| `WhoAmI` | `UserId` (utilisateur du service), `BusinessUnitId`, `OrganizationId` |
| `RetrieveCurrentOrganization(…)` | `Detail` : `EnvironmentId`, `OrganizationId`, noms |
| `RetrieveTotalRecordCount(EntityNames=[…])` | `EntityRecordCountCollection` : `Keys` (tables connues), `Values` (nombre de lignes, exact : Dataverse rend un décompte en cache) |
| `organizations` | une organisation ; `languagecode` : langue la plus fréquente des libellés |
| `RetrieveProvisionedLanguages()` | langues des libellés |
| `solutions?$filter=uniquename eq '<nom>'` | la solution demandée (Dataworld n'a pas de solutions : toute solution demandée existe) ; `publisherid` (`$expand`) : préfixe le plus fréquent des colonnes personnalisées, préfixe de leurs valeurs de choix |

## Erreurs

`{ "error": { "code": "0x…", "message": "…" } }`, codes et messages de Dataverse :

| Cas | Statut | Code |
|---|---|---|
| syntaxe, propriété ou valeur invalide | 400 | `0x80060888` |
| validation (longueur, bornes, options) | 400 | `0x80044331` |
| ligne absente (`<table> With Id = <id> Does Not Exist`) | 404 | `0x80040217` |
| clé déjà prise, association N-N déjà présente | 412 | `0x80040237` |
| version différente | 412 | `0x80060882` |
| suppression interdite (`Restrict`) | 400 | `0x80040227` |
| agrégat sur plus de 50 000 lignes | 400 | `0x8004E023` |

Le client Dataverse du runtime rend ces erreurs en erreurs Power Fx (`Errors`), avec le message.
