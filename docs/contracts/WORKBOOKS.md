# Workbook layout and replacement

Each [table](SCHEMA.md#schema-files) owns one `Name.xlsx` beside its
`Name.table.xml`. Every workbook has a `Data` worksheet. Each top-level
array with `layout="sheet"` adds a worksheet named after the field.
No auxiliary worksheet is needed to record the schema. A
[review copy](LOCALIZATION.md#spreadsheet-review) is a separate artifact.

## Headers and cells

The first row contains contiguous, distinct text headers from A1 through
the last used column. Values begin in row 2. Skip empty rows and retain
the original row numbers across gaps. Every populated `Data` row needs
its primary key. IO matches whole columns by name, so moving a column
with its header preserves the mapping.

[WorkbookFormat](../../src/AgentTable.IO/WorkbookFormat.cs) checks the
exact `Data` name, sheet membership, header paths and recorded bindings.
It rejects merged cells, unexpected sheets, duplicate or empty headers
and header formulas. Opening a workbook through a file link is invalid.
A missing or extra column requires [layout inspection](MIGRATIONS.md#workbook-states).

- Cells hold numbers, booleans or literal text. Reject formulas before
  reading their results. Dates, time spans and Excel errors are invalid
  even in a column marked for deletion.
- Preserve leading apostrophes, zeros, spaces and text beginning with `=`.
  See [scalar values](SCHEMA.md#scalar-values) for numeric precision and
  [presence](SCHEMA.md#field-presence) for the effect of an empty cell.
- Creation freezes row 1 and adds filters, key highlighting, widths,
  comments, dropdowns and range hints where applicable. A migration
  refreshes managed formatting. The XML supplies the validation rules
  even when the spreadsheet cannot express them.

## Array worksheets

[Stage](../../examples/GameConfig/Stages/Stage.table.xml) stores guaranteed
rewards in columns and variable drops on a detail sheet. Inspect
`schema show Stage` to see the physical paths and number paths under
`columns`. Compare these with a [logical query](ROWS.md#row-queries).

| Path for one row | Sheet | Header | Binding path | Number path |
| --- | --- | --- | --- | --- |
| `info.chapter` | `Data` | `info.chapter` | `info.chapter` | `5.3` |
| `rewards[1].count` | `Data` | `rewards[1].count` | `rewards[1].count` | `4[1].2` |
| `drops[0].count` | `drops` | `count` | `drops[].count` | `7[].2` |
| `tags[0]` | `tags` | `value` | `tags[]` | `8[]` |

**Columns.** A single struct expands into member paths. An array in
columns allocates indexed slots up to `maxItems`. The
[assembler](../../src/AgentTable.Core/ValueAssembler.cs) finds the last
populated slot before applying any defaults. Internal holes produce
`ARRAY_GAP`. An all-blank suffix contributes no elements. This is why
an empty third reward slot can stay empty even when a member has a default.

**Detail sheets.** Columns A and B are always `owner_key` and `position`.
The other headers are member paths for a struct or `value` for a scalar or
enum. The two link names are reserved as headers. A sheet field name
cannot exceed 31 characters or be `data` or `history`. See the
[array limits](SCHEMA.md#arrays) for capacity.

For example, these two illustrative rows belong to one owner. The blanks
in `count` and `weight` use [ItemStack](../../examples/GameConfig/Types/ItemStack.struct.xml)
defaults.

| owner_key | position | item_id | count | rarity | weight |
| ---: | ---: | ---: | ---: | --- | ---: |
| 42 | 1 | 1001 | | COMMON | |
| 42 | 0 | 1002 | 7 | RARE | |

[DetailRows](../../src/AgentTable.IO/DetailRows.cs) parses `owner_key`
with the table key's type and requires a matching `Data` row. Positions
are unique and contiguous from zero **per owner**. The first logical
element above is item 1002. Sorting the sheet cannot change that order.
A diagnostic can name `drops[].count` and still point to the exact
worksheet cell. The link columns stay inside Excel.

## Signatures

A tracked workbook stores its last confirmed layout in custom document
properties. The prefixes below are literal parts of the file format.

| Property | Meaning |
| --- | --- |
| `AgentTable.v1.<path>` | One [column binding](../../src/AgentTable.Core/ColumnBinding.cs) per data leaf. The value records its number path, type path and key flag. |
| `AgentTable.enum.<type-token>` | Comma-separated `number=symbol` entries for a used enum. A previous pair must remain active or be reserved together while the enum is bound. |

For example, `AgentTable.v1.rewards[1].count` in Stage records
`4[1].2:+ItemStack.int:False`. The [compiler](../../src/AgentTable.Core/Layout.cs)
prefixes shared types with `+` and local types with `@`. The fixed detail
links have no independent field numbers. Signatures omit row values,
comments, constraints, target visibility and defaults.

Inspection checks that every data header has a binding, number paths are
unique, repeated type uses agree and exactly one column is a valid primary
key. A tracked detail sheet can still be recognized by its old bindings
during a rename or drop. Invalid or incomplete signatures fail inspection.
With no bindings the prior layout is unknown. See
[adoption and workbook states](MIGRATIONS.md#workbook-states) before editing
an untracked pair.

## Workbook replacement

[Row edits and repairs](ROWS.md), [translation writes](LOCALIZATION.md#authoring-and-confirmation)
and [workbook migrations](MIGRATIONS.md) replace one XLSX. Preview and
apply share the same in-memory candidate checks.

1. Read the original bytes. The input `revision` covers this workbook,
   its XML, incoming and outgoing direct neighbors, peers in applicable
   workspace rules, their workbooks and schemas, transitive shared
   definitions and the applicable rules files. See
   [dependency selection](../../src/AgentTable.Application/RelatedWorkbooks.cs)
   and [snapshots](../../src/AgentTable.IO/SchemaSnapshot.cs).
2. Apply the operations in memory. Validate the [final candidate](VALIDATION.md#write-checks).
   [Serialize and reopen](../../src/AgentTable.IO/Workbook.cs) the XLSX.
   Compare headers, signatures, physical row numbers, effective values,
   array order and detail links. A mismatch reports `ROUNDTRIP`.
3. A preview stops here with a null `backup`. Review the result and apply
   the same operations with `--if-match <revision>`. The revision excludes
   both the payload and YAML. A preview reserves no files.
4. On apply, [SafeFiles](../../src/AgentTable.IO/SafeFiles.cs) writes a
   temporary file beside the workbook. Check the Excel `~$` lock, compare
   the original and current bytes even at equal length and recheck
   dependencies. Replace the file and preserve the original under
   `.agent-table/backups`. Remove the temporary file on failure.

On `BUSY` close the workbook in Excel. On `CONFLICT` preserve intervening
changes and preview again. A rejected candidate or stale save leaves the
current workbook intact. Avoid concurrent writers, including grouped
schema publication. Workspace owners decide backup retention.

For a single-workbook restore, close Excel, preserve the current file,
verify the backup and corresponding XML version, restore that XLSX and
validate the workspace. Use [group restore or recovery](SCHEMA-EDITS.md#publication-and-recovery)
for changes published as a schema group.
