# Web API

Routes, écritures et erreurs, sous `/api/data/v9.2/`, sans authentification. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Program.cs` | CLI `serve` : base, import des `.msapr`, données initiales, écoute |
| `Server.cs` | application web (adresse d'écoute ou serveur de test) |
| `Api/WebApi.cs` | routes, `Prefer`, réponses |
| `Api/Writes.cs` | création, modification, suppression, lookups |
| `Api/ODataException.cs` | erreur renvoyée au client |

## Routes

| Méthode | Chemin | Réponse |
|---|---|---|
| `GET` | `` | jeux d'entités |
| `GET` | `WhoAmI` | `UserId`, `BusinessUnitId`, `OrganizationId` |
| `GET` | `RetrieveCurrentOrganization(…)` | `Detail` : `EnvironmentId`, `OrganizationId`, noms |
| `GET` | `<set>` | lignes ([odata](odata.md#lecture)), ou agrégat avec `$apply` |
| `GET` | `<set>(<id>)` | ligne ; absente : 404 |
| `POST` | `<set>` | 204 et `OData-EntityId` ; `Prefer: return=representation` : 201 et la ligne (`$select` respecté) |
| `PATCH` | `<set>(<id>)` | 204 (200 et la ligne avec `return=representation`) |
| `DELETE` | `<set>(<id>)` | 204 |
| `PUT` | `<set>(<id>)/<navigation>/$ref` | lookup posé (`{ "@odata.id": "<set>(<id>)" }`) |
| `DELETE` | `<set>(<id>)/<navigation>/$ref` | lookup vidé |

Options acceptées : `$select`, `$filter`, `$orderby`, `$top`, `$skiptoken`, `$apply` ; toute autre (`$expand`, `$count`…) : 400. Clé : GUID seulement (clé alternative : 400). Jeu d'entités inconnu : 404.

## Écritures

Corps : nom logique → valeur ; `<navigation>@odata.bind` : `/<set>(<id>)` (ou URL complète), ligne visée vérifiée si sa table est connue (sinon gardée telle quelle) ; autres annotations (`@…`) ignorées.

- Propriété inconnue, ou lookup écrit directement : 400 (`Invalid property…`).
- Colonne calculée, ou non modifiable à la création (`IsValidForCreate`) / à la modification (`IsValidForUpdate`) : ignorée. La clé primaire peut être donnée à la création.
- **Création** : clé fournie ou GUID générée ; clé déjà prise : 412. Booléen absent : sa valeur par défaut.
- **Modification** : `If-Match: *` : ligne existante exigée (404 sinon) ; `If-Match: W/"<n>"` : version de la ligne exigée (412 sinon) ; sans `If-Match` : création si la ligne n'existe pas (upsert).
- **Suppression** : ligne absente : 404. Lignes qui la visent, selon la relation : `Cascade` supprimées (récursivement), `RemoveLink` détachées, `Restrict` suppression refusée (400), `NoCascade` laissées. En une transaction.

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

## Erreurs

`{ "error": { "code": "0x…", "message": "…" } }`, codes et messages de Dataverse :

| Cas | Statut | Code |
|---|---|---|
| syntaxe, propriété ou valeur invalide | 400 | `0x80060888` |
| validation (longueur, bornes, options) | 400 | `0x80044331` |
| ligne absente (`<table> With Id = <id> Does Not Exist`) | 404 | `0x80040217` |
| clé déjà prise | 412 | `0x80040237` |
| version différente | 412 | `0x80060882` |
| suppression interdite (`Restrict`) | 400 | `0x80040227` |
| agrégat sur plus de 50 000 lignes | 400 | `0x8004E023` |

Le client Dataverse du runtime rend ces erreurs en erreurs Power Fx (`Errors`), avec le message.
