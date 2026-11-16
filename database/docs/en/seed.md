# Initial data

`serve … --data <folder>`: rows loaded if the database is empty (no row in any table), in the `pp data` format (pp-toolkit's `docs/en/data.md`). Code: `Seed.cs`. [Back](database.md)

## Files

`<folder>/*.yaml`, `*.yml`, `*.csv`, one file per table; those starting with `_` are ignored.

```yaml
Table: pptst_ppprojet          # optional: file name by default
Records:
  - Id: 0f8c…                  # optional: primary key
    Nom: Alpha
    Statut: Actif              # choice: label or value
    Tags: [A, C]               # multiple choice
    DateDebut: 2026-11-01
    Client: Contoso            # lookup: primary name of the target row
    ManyToMany:                # N-N associations, per relationship
      contact: [{ emailaddress1: anne@contoso.fr }]
```

CSV: the maker's import and export format. Table = file name; header = column names; `<table>id`: primary key; separator `,` or `;` (detected on the header); cells quoted or not; UTF-8 with or without BOM; empty cell: column absent, `null`: blank; multiple choice separated by `;`.

## Names

- Table: logical name, schema name (with or without publisher prefix), entity set or display name (case ignored).
- Column: logical name, schema or display name, with or without prefix; a lookup also by its navigation property.

## Values

| Column | Value |
|---|---|
| text, GUID, date, date and time | text (date and time without time zone: UTC; export format accepted) |
| number | number (decimal comma accepted) |
| boolean | `true` / `false`, or the option label |
| choice | label (case ignored) or value |
| multiple choice | YAML list, or `;` in CSV |
| lookup | GUID, primary name of the target row, or `{ column: value }` |

Lookups resolved among the rows of the files, once everything is read (target in another file or further down); target table outside the schema: GUID only, kept as is. Non-editable columns of an export (`createdon`, `versionnumber`…) and calculated columns: ignored. `Key` (identification for `pp data push`): not applicable.

`ManyToMany` (YAML): relationship designated by its schema name (with or without prefix) or by the table on the other side (if there is only one relationship to it); associated rows designated like a lookup, among the data read.

The rows are written like a creation through the Web API ([api](api.md#writes): system columns, state, default booleans), checked the same way (length, bounds, options).

## Errors

All reported before any write, with file and line: unknown table or column, invalid value, unknown choice, lookup or association with no row or ambiguous, unknown or ambiguous N-N relationship, key that is not a GUID. The service does not start (code 2).
