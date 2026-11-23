# Schema

Dataverse tables read from the apps' `.msapr`, kept in the Web API format. [Back](database.md)

## Files

| File | Role |
|---|---|
| `Schema/Msapr.cs` | `.msapr` → `EntityMetadata` of each table |
| `Schema/Metadata.cs` | `EntityMetadata` → `Table`; merge across apps |
| `Schema/Table.cs` | model: `Table`, `Attribute`, `Relationship`, `ManyToMany`, `Option`, `Kind` |
| `Schema/Annotation.cs` | built-in `annotation` table (notes, attachments): fixed schema, `objectid` lookups to known tables ([api](api.md#notes-annotation)) |

## Reading the `.msapr`

`References/DataSources.json`, `NativeCDSDataSourceInfo` sources: `TableDefinition.EntityMetadata` (JSON encoded in a string) is the Web API response for the table, with **all** its columns and relationships, not only the app's. The choice options are separate, in `TableDefinition` (`PicklistOptionSetAttribute`, `MultiSelectPicklistOptionSetAttribute`, `BooleanOptionSetAttribute`, `StateOptionSetAttribute`, `StatusOptionSetAttribute`): stored in each column's `OptionSet`, as `EntityDefinitions` returns them with typed attributes.

Studio saves only part of the table's properties: `SchemaName` is derived from the primary key's, without `Id` (`pptst_PpProjetId` → `pptst_PpProjet`); `Keys` is absent (no alternate key).

A folder given to `serve`: all its `.msapr` files.

## Columns

| `AttributeType` | `Kind` |
|---|---|
| `String`, `Memo`, `EntityName` | `Text` |
| `Integer`, `BigInt` | `Integer` |
| `Decimal`, `Double`, `Money` | `Decimal` |
| `Boolean` | `Boolean` |
| `DateTime` (`DateTimeBehavior` `DateOnly`) | `Date` |
| `DateTime` (others) | `DateTime` |
| `Uniqueidentifier` | `Guid` |
| `Lookup`, `Customer`, `Owner` | `Lookup` |
| `Picklist`, `State`, `Status` | `Choice` |
| `Virtual` (`MultiSelectPicklistType`) | `Choices` |

Absent: unreadable columns (`IsValidForRead` false), technical ones (`AttributeOf` set: `xxxname`, `xxxyominame`, `xxx_base`…), images, files, other virtual ones. Of an image, only its version (`<image>_timestamp`) is kept, as calculated (read empty: no image stored), so that a client asking for it in `$select` reads "no image".

Kept per column: `IsValidForCreate`, `IsValidForUpdate`; `Computed` (`SourceType` 1, 2, 3: calculated, rollup, formula); `MaxLength` (text); `MinValue`, `MaxValue` (numbers); `Precision` (decimal); options (value, label, `State` of a status, `DefaultStatus` of a state; boolean: `TrueOption` 1, `FalseOption` 0); `DefaultValue` of a boolean.

Name in the Web API: logical name, `_<name>_value` for a lookup.

## Relationships

- **N-1 (lookups)**: the table's `ManyToOneRelationships`, detailed below.
- **1-N**: navigation property of the target table (`ReferencedEntityNavigationPropertyName`), to read the linked rows.
- **N-N**: `ManyToManyRelationships` of either table ([details below](#n-n-relationships)).

## Lookups

The table's `ManyToOneRelationships`: column (`ReferencingAttribute`), target table (`ReferencedEntity`), navigation property (`ReferencingEntityNavigationPropertyName`, for `@odata.bind` and `$ref`), behavior when the target row is deleted (`CascadeConfiguration.Delete`). A polymorphic lookup (customer, owner) has one relationship per target table.

## N-N relationships

Link between two tables through an intersect table, declared in the `ManyToManyRelationships` of either table. Kept (navigable) when **both** tables are known: an app carries links between its own tables and to tables outside the app; the latter remain in `EntityDefinitions` but are not navigable. Shape observed on a real `.msapr` (`fixtures/Dataverse.msapr`, link `pptst_ppessai ↔ contact`):

| Property | Content |
|---|---|
| `SchemaName` | relationship name (`pptst_ppessai_contact`) |
| `IntersectEntityName` | intersect table. A custom relationship: the relationship name (`pptst_ppessai_contact`); a system relationship: its own, distinct name (`subscriptionmanuallytrackedobject`) |
| `Entity1LogicalName`, `Entity2LogicalName` | the two tables |
| `Entity1IntersectAttribute`, `Entity2IntersectAttribute` | each table's column in the intersect — usually its primary key (`pptst_ppessaiid`, `contactid`), sometimes another column (`objectid` on the `subscription` side) |
| `Entity1NavigationPropertyName`, `Entity2NavigationPropertyName` | navigation property on each side (reading and writing the link). A custom relationship often carries the same name on both sides, equal to `SchemaName` |

A table can relate to itself (each side has its own intersect column and navigation, distinct); two tables can be linked by several relationships (as many links, distinct navigations).

## Merge across apps

Each `.msapr` adds to the database (`Storage/Database.Import`):

- unknown table: added;
- known table: missing properties added, new columns added (`ALTER TABLE … ADD COLUMN`), new options of a choice added, new relationships added (by `SchemaName`);
- known column with another type (`AttributeType`, or date only turned date and time and the reverse): between two apps of the same launch, refused (error at startup); against the schema kept by a previous launch (`--db`), recreated empty with the new type (the app's schema has changed).

Nothing is removed: a column absent from an app remains in the database.
