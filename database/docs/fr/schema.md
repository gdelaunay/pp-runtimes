# Schéma

Tables Dataverse lues dans le `.msapr` des apps, gardées au format de la Web API. [Retour](database.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Schema/Msapr.cs` | `.msapr` → `EntityMetadata` de chaque table |
| `Schema/Metadata.cs` | `EntityMetadata` → `Table` ; fusion entre apps |
| `Schema/Table.cs` | modèle : `Table`, `Attribute`, `Relationship`, `ManyToMany`, `Option`, `Kind` |
| `Schema/Annotation.cs` | table intégrée `annotation` (notes, pièces jointes) : schéma fixe, regards `objectid` vers les tables connues ([api](api.md#notes-annotation)) |

## Lecture du `.msapr`

`References/DataSources.json`, sources `NativeCDSDataSourceInfo` : `TableDefinition.EntityMetadata` (JSON encodé dans une chaîne) est la réponse de la Web API pour la table, avec **toutes** ses colonnes et relations, pas seulement celles de l'app. Les options des choix sont à part, dans `TableDefinition` (`PicklistOptionSetAttribute`, `MultiSelectPicklistOptionSetAttribute`, `BooleanOptionSetAttribute`, `StateOptionSetAttribute`, `StatusOptionSetAttribute`) : rangées dans `OptionSet` de chaque colonne, comme les renvoie `EntityDefinitions` avec les attributs typés.

Studio n'enregistre qu'une partie des propriétés de la table : `SchemaName` est déduit de celui de la clé primaire, sans `Id` (`pptst_PpProjetId` → `pptst_PpProjet`) ; `Keys` est absent (aucune clé alternative).

Un dossier donné à `serve` : tous ses `.msapr`.

## Colonnes

| `AttributeType` | `Kind` |
|---|---|
| `String`, `Memo`, `EntityName` | `Text` |
| `Integer`, `BigInt` | `Integer` |
| `Decimal`, `Double`, `Money` | `Decimal` |
| `Boolean` | `Boolean` |
| `DateTime` (`DateTimeBehavior` `DateOnly`) | `Date` |
| `DateTime` (autres) | `DateTime` |
| `Uniqueidentifier` | `Guid` |
| `Lookup`, `Customer`, `Owner` | `Lookup` |
| `Picklist`, `State`, `Status` | `Choice` |
| `Virtual` (`MultiSelectPicklistType`) | `Choices` |

Absentes : colonnes non lisibles (`IsValidForRead` faux), techniques (`AttributeOf` renseigné : `xxxname`, `xxxyominame`, `xxx_base`…), images, fichiers, autres virtuelles. D'une image, seule sa version (`<image>_timestamp`) est gardée, calculée (lue vide : aucune image stockée), pour qu'un client qui la demande dans `$select` lise « pas d'image ».

Gardé par colonne : `IsValidForCreate`, `IsValidForUpdate` ; `Computed` (`SourceType` 1, 2, 3 : calculée, cumul, formule) ; `MaxLength` (texte) ; `MinValue`, `MaxValue` (nombres) ; `Precision` (décimal) ; options (valeur, libellé, `State` d'un statut, `DefaultStatus` d'un état ; booléen : `TrueOption` 1, `FalseOption` 0) ; `DefaultValue` d'un booléen.

Nom dans la Web API : nom logique, `_<nom>_value` pour un lookup.

## Relations

- **N-1 (lookups)** : `ManyToOneRelationships` de la table, détaillé ci-dessous.
- **1-N** : propriété de navigation de la table visée (`ReferencedEntityNavigationPropertyName`), pour lire les lignes liées.
- **N-N** : `ManyToManyRelationships` de l'une ou l'autre table ([détail ci-dessous](#relations-n-n)).

## Lookups

`ManyToOneRelationships` de la table : colonne (`ReferencingAttribute`), table visée (`ReferencedEntity`), propriété de navigation (`ReferencingEntityNavigationPropertyName`, pour `@odata.bind` et `$ref`), comportement à la suppression de la ligne visée (`CascadeConfiguration.Delete`). Un lookup polymorphe (client, propriétaire) a une relation par table visée.

## Relations N-N

Rapport entre deux tables par une table d'intersection, déclaré dans `ManyToManyRelationships` de l'une ou l'autre table. Retenu (navigable) quand les **deux** tables sont connues : une app porte des rapports entre ses propres tables et vers des tables hors de l'app ; ces derniers restent dans `EntityDefinitions` mais ne sont pas navigables. Forme relevée sur un `.msapr` réel (`fixtures/Dataverse.msapr`, rapport `pptst_ppessai ↔ contact`) :

| Propriété | Contenu |
|---|---|
| `SchemaName` | nom de la relation (`pptst_ppessai_contact`) |
| `IntersectEntityName` | table d'intersection. Une relation personnalisée : le nom de la relation (`pptst_ppessai_contact`) ; une relation système : son propre nom, distinct (`subscriptionmanuallytrackedobject`) |
| `Entity1LogicalName`, `Entity2LogicalName` | les deux tables |
| `Entity1IntersectAttribute`, `Entity2IntersectAttribute` | la colonne de chaque table dans l'intersection — en général sa clé primaire (`pptst_ppessaiid`, `contactid`), parfois une autre colonne (`objectid` côté `subscription`) |
| `Entity1NavigationPropertyName`, `Entity2NavigationPropertyName` | propriété de navigation de chaque côté (lire et écrire le rapport). Une relation personnalisée porte souvent le même nom des deux côtés, égal à `SchemaName` |

Une table peut se rapporter à elle-même (chaque côté a sa colonne d'intersection et sa navigation, distinctes) ; deux tables peuvent être reliées par plusieurs relations (autant de rapports, navigations distinctes).

## Fusion entre apps

Chaque `.msapr` ajoute à la base (`Storage/Database.Import`) :

- table inconnue : ajoutée ;
- table connue : propriétés absentes ajoutées, colonnes nouvelles ajoutées (`ALTER TABLE … ADD COLUMN`), options nouvelles d'un choix ajoutées, relations nouvelles ajoutées (par `SchemaName`) ;
- colonne connue avec un autre type (`AttributeType`, ou date seule devenue date-heure et l'inverse) : entre deux apps d'un même lancement, refusée (erreur au démarrage) ; face au schéma gardé par un lancement précédent (`--db`), recréée vide avec le nouveau type (le schéma de l'app a changé).

Rien n'est retiré : une colonne absente d'une app reste dans la base.
