# Migrating one workbook

Start with the XML on disk. If it still describes the original workbook,
use a [schema edit](SCHEMA-EDITS.md) to change both together. If the XML
already describes the destination, use `xlsx diff` to compare layouts and
`xlsx sync` to migrate **one workbook**. Sync leaves the XML untouched.

## Workbook states

`xlsx diff <table>` and `xlsx diff --all` return an array of `{name, diff}`
entries. The [comparison](../../src/AgentTable.Core/Migration.cs) uses
[headers and recorded signatures](WORKBOOKS.md). Run
[validation](VALIDATION.md#validation-scope) separately to check values.

| Starting state | Diff result | Next step |
| --- | --- | --- |
| No XLSX | `XLSX_MISSING` | Create a template with `xlsx create <table>`. |
| Matching headers, no signatures | `tracked=false`, `needsSync=false` | Valid data can be read and exported. Adopt before changing the XML. |
| Different headers, no signatures | `tracked=false`, `needsSync=true` | Restore a matching pair from known originals before adoption. |
| Incomplete or inconsistent signatures, or changed headers in a tracked file | Inspection fails | Restore the original headers, signatures and data. |
| Matching tracked layout | `needsSync=false` | Check data against current rules. Use `--refresh` for revised Excel hints. |
| Only column order changed | `orderDiffers=true`, `needsSync=false` | Keep the order or use `--reorder`. |
| Added, removed or renamed paths, changed type or primary key | `needsSync=true` | Specify every operation in one migration before validation or generation. |
| Existing member renumbered | `needsSync=true` | Restore the original number. Sync rejects renumbering. |

`beforeOrder` and `beforeKey` describe the workbook. `afterOrder` and
`afterKey` describe the XML. `orderDiffers` compares the two name lists.
`needsSync` is true when any of the following collections has entries.

| Collection | Meaning |
| --- | --- |
| `missing` | XML columns absent from the workbook, including `hasDefault`. |
| `extra` | Workbook paths absent from XML, with their previous signature, `reserved` for a matching name and number reservation, and `removedSlot` for reduced array capacity. |
| `changed` | Same name with different `before` and `after` signatures. Compare `no`, `numberPath`, `type`, `typePath` and `isKey`. |

A rename appears as separate missing and extra entries. The tool never
infers a mapping. For an untracked file the previous key, signatures and
removal checks are null. `xlsx sync <table> --adopt` records the matching
layout after validation. It cannot reconstruct a past type or replace
existing signatures.

## Explicit operations

Use `xlsx sync <table>` with one or more operations. Repeat field options
as needed. The source of a rename and each drop use the old physical
path. Additions, fills, conversions and rename destinations use XML paths.
Quote paths with brackets in PowerShell.

| Option | Effect |
| --- | --- |
| `--add quality` | Append a blank column. In populated rows a required value needs a default or fill. |
| `--fill quality=1` | Write one literal to a specific new column. Preserve spaces and parse using the target type. A new member in a retained array slot is filled only where that element exists. |
| `--rename price=sell_price` | Preserve the number path, data and relative position. |
| `--convert sell_price` | Confirm a change of type path or promotion. Apply the [conversion checks](#conversion-and-data-loss) before saving. |
| `--drop old_name` | Remove the column and its data. A deleted declaration requires one `reserved` entry pairing its original number and name in the owning type. |
| `--rekey` | Confirm a change of primary key. Recheck presence and uniqueness and remap detail owners by their original `Data` row, even when keys swap. |
| `--reorder` | Place columns in XML order. Otherwise keep retained columns in relative order and append additions within each sheet. |
| `--refresh` | Rebuild managed formatting, comments and validation hints. Every migration refreshes these and can overwrite custom formatting. |
| `--adopt` | Record signatures for an untracked workbook under its matching XML. |
| `--relayout rewards` | [Move an existing array](#moving-an-existing-array) between columns and a sheet. |

The sets of additions, drops and conversions must match the differences
exactly. For `price:int` becoming `sell_price:long` with the same number,
supply both `--rename price=sell_price` and `--convert sell_price`.
A parent path groups outstanding additions, drops or conversions.
Renaming a parent retains each descendant suffix. Renaming a shared member
requires a mapping at **every occurrence** in the affected workbook.

- For a column array, explicitly add or drop trailing slots, for example
  `--drop 'rewards[2]'`. The array field and number remain active.
- To promote `price` to a two-slot column array, use
  `--rename 'price=price[0]' --convert 'price[0]' --add 'price[1]'`.
  Coordinate cardinality changes with consumers.
- Add, rename or drop a detail sheet by its field name. Address its
  members with paths such as `--rename 'drops[].count=drops[].amount'`.
  Dropping the sheet requires the array's own reservation.
- Catalog keys are fixed. Direct migration of translation evidence by
  rename, drop, fill or conversion fails with `TRANSLATION_EVIDENCE`.
  See [catalog rules](LOCALIZATION.md#schema-binding).

## Conversion and data loss

[Conversion checks](../../src/AgentTable.Core/Scalars.cs) reject invalid
literals, overflow, integer rounding, loss of precision from `double` to
`float` and changes in spelling such as `"00042"` becoming `42`.
Apply [numeric cell limits](SCHEMA.md#scalar-values) when **either** side is `long` or
`ulong`. With the target XML already in place, sync can recover an exact
integer literal stored as Excel text. A
[schema plan](SCHEMA-EDITS.md#planning-and-validation) also checks the
original typed value. Neither path evaluates expressions.

Even discarded cells must be free of formulas, dates, time spans and Excel
errors. Emptying a populated `Data` row fails with `EMPTY_ROW`. Removing
the last populated cell of a retained column element fails with
`EMPTY_ELEMENT`. A default cannot establish element presence. Existing
cell errors retain their original paths and addresses. For a new field,
check the target name and original row, for example `Data!2:2`.

## Moving an existing array

In a fresh [temporary workspace](../../DEVELOPMENT.md#temporary-workspace),
add `layout="sheet"` to the `rewards` field in the copy of
[Stage.table.xml](../../examples/GameConfig/Stages/Stage.table.xml).
Keep `maxItems="3"`, the key, types, names and numbers unchanged.

```powershell
dotnet $cli -w $work --json xlsx diff Stage
$preview = dotnet $cli -w $work --json xlsx sync Stage --relayout rewards --dry-run | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$preview.success) { throw ($preview.diagnostics | ConvertTo-Json) }
$preview.data.impact.relocatedElements
```

Expect four elements across all owners. After reviewing the plan, apply
the same operation to that copy.

```powershell
dotnet $cli -w $work --json xlsx sync Stage --relayout rewards --if-match $preview.data.revision
if ($LASTEXITCODE -ne 0) { throw 'Relayout failed' }
dotnet $cli -w $work --json validate --all-errors
```

For the reverse move, remove `layout="sheet"` and retain a positive
`maxItems` that fits every owner. Repeat the preview with the updated XML.
Specify `--relayout` once per moved top-level array. Keep field and key
changes separate. The [planner](../../src/AgentTable.Core/ArrayRelayout.cs)
checks the full original layout against tracked signatures.
[Workbook IO](../../src/AgentTable.IO/ArrayRelayout.cs) copies the cells,
including blanks, in logical order and compares the resulting values and
source rows. Insufficient capacity, holes or all-blank detail elements
that would disappear in columns block the move.

## Migration impact

`--dry-run` verifies the candidate in memory and returns `plan`,
`impact`, `revision` and a null `backup`. Apply with the same operations
and `--if-match <revision>`. This token covers the
[workbook inputs](WORKBOOKS.md#workbook-replacement) only. A changed
input reports `CONFLICT`. A successful write returns the backup path.
The CLI accepts unconditional syncs, so keep `--if-match` on the apply
command to protect the previewed inputs.

`plan` gives the final order, source paths by target and operations.
The [migration](../../src/AgentTable.IO/WorkbookMigration.cs) reports
the following physical effects in `impact`.

| Property | Meaning |
| --- | --- |
| `rowCount`, `detailRowCounts` | Original nonempty `Data` rows and counts by original detail sheet, excluding headers and gaps. |
| `beforeOrder`, `afterOrder` | Actual workbook paths before and after the migration. The final order can differ from the XML. |
| `addedColumns`, `droppedColumns` | Additions in final order and removals in source order. Exclude renames and layout moves. |
| `nonEmptyValuesRemoved` | Populated cells in dropped columns. Zero, false and whitespace count. |
| `convertedCells`, `filledCells` | Populated cells converted, including remapped owner keys, and nonempty fills written. |
| `defaultedCells` | Blank cells supplying XML defaults across the candidate, counting array members only in present elements. |
| `relocatedElements` | Number of moved elements by field for a relayout, otherwise null. |
