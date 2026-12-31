# Row queries, edits and repairs

Use the table's typed key to address a row. Use logical paths such as
`rewards[1].count` and `drops[0].count` for either [array layout](WORKBOOKS.md#array-worksheets).
Only repair addresses a physical worksheet cell directly. The examples
use the [temporary workspace](../../DEVELOPMENT.md#temporary-workspace).

## Row queries

```powershell
dotnet $cli -w $work --json row count Item --where tradable=true
dotnet $cli -w $work --json row list Item --where tradable=true --select 'id,sell_price' --limit 1
dotnet $cli -w $work --json row get Stage --key 42 --select 'id,rewards[1].count,drops[0].count' --with-source
```

The first two queries match two items. The page starts with item 1001
and a price of `"10"`. In the last query both counts are 1 but only
`rewards[1].count` appears in `defaulted`.

| Command | `data` in the [JSON result](CLI.md#json-results) |
| --- | --- |
| `row get <table> --key <value>` | One row. A missing key gives `ROW_NOT_FOUND`. With source information or display resolution the result also includes `revision`. |
| `row list <table>` | `total`, `offset`, `limit`, `hasMore`, `revision` and `rows` in workbook order |
| `row count <table>` | `count` and `revision` over all matches |

List and count accept repeatable `--where path=value` conditions on scalar
or enum leaves. All must match exactly after parsing. Absent fields or
elements never match. The whole local workbook is checked, even for a
single key or an early page. See [validation scope](VALIDATION.md#validation-scope).

- Start at `--offset 0` with `--limit 100` by default. Offset must be
  nonnegative and limit positive. While `hasMore`, advance by the number
  of returned rows. Pass the first `revision` to `--if-match` on subsequent
  requests. Get, list and count all accept this guard.
- Get and list accept repeated `--select` options with distinct,
  comma-separated paths. Selected paths become literal property names.
  A selected struct or array retains its structure. A valid path to an
  absent value returns null. A full row omits absent optional members.
- `--with-source` wraps each row in `sourceRow` (one-based `Data` row),
  `values` and `defaulted`. The last property lists selected leaf paths
  whose blank cells supplied defaults, including indexed detail members.
  The revision appears once at `data.revision`.
- For `--resolve`, `--locale`, `--if-view-match` and `row refs` see
  [reference queries](LOCALIZATION.md#reference-queries). Filtering still
  uses stored values.

## Row edits

| Single command | Equivalent entry in `row apply <table>` |
| --- | --- |
| `row add Skill --set id=9 --set name=Frost` | `{"op":"add","set":{"id":9,"name":"Frost"}}` |
| `row update Stage --key 42 --set 'drops[0].count=3' --clear next_id` | `{"op":"update","key":42,"set":{"drops[0].count":3},"clear":["next_id"]}` |
| `row delete Item --key 1003` | `{"op":"delete","key":1003}`. [Incoming references](../design/FLOWS.md#can-item-1003-be-removed) block this example. |

A batch addresses **one table**. Resolve all operations against the
original rows. Use each typed key once, including additions. An add
requires its key in `set`. An update cannot assign or clear the key and
requires a nonempty `set`, a nonempty `clear` list or both. Delete takes
only `op` and `key` and removes the owner's detail rows.

### Assignments

Use XML names and exact enum symbols such as `RARE`. A leaf assignment
takes a literal. A struct or array assignment takes JSON. For example,
`--set 'info.bonus_ids[0]=9007199254740993'` updates one element while
`--set 'info.bonus_ids=["9007199254740993"]'` replaces the entire array.

- In JSON, encode `long` and `ulong` as decimal strings at every depth,
  including keys. Use JSON numbers for other numeric types, booleans for
  `bool` and strings for text and enum symbols. Null is invalid. An empty
  JSON string requires a field with `default=""`. Reject
  wrong token types, duplicate or unknown members and overlapping paths.
- A partial update preserves unspecified paths. Replacing a whole object
  blanks omitted members, triggering normal default and required checks.
  Replacing an array clears surplus slots or detail rows for that owner.
  Gaps and out-of-range indices fail.
- Repeat `--clear` to blank optional or defaulted scalar or enum cells.
  A blank either omits the member or restores the XML default. A clear
  cannot create or remove an array element. Omit optional values on add.
  See [field presence](SCHEMA.md#field-presence).
- Source text and drafts use ordinary assignments. Only
  [translation confirmation](LOCALIZATION.md#authoring-and-confirmation)
  can write review evidence.

### Preview and apply

Use [batch input](CLI.md#paths-and-input) to submit one UTF-8 document.
The two changes are validated together and share one backup on publication.

```powershell
$edits = @'
{"operations":[
  {"op":"update","key":1001,"set":{"sell_price":"120","tradable":true}},
  {"op":"update","key":1002,"set":{"sell_price":"240"}}
]}
'@
$preview = $edits | dotnet $cli -w $work --json row apply Item --stdin --dry-run | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$preview.success) { throw ($preview.diagnostics | ConvertTo-Json) }
$preview.data.changes | ConvertTo-Json -Depth 10
```

Inspect the original prices `"10"` and `"50"` and the proposed prices.
To publish on the temporary copy, reuse the same input and preview revision.

```powershell
$saved = $edits | dotnet $cli -w $work --json row apply Item --stdin --if-match $preview.data.revision | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
dotnet $cli -w $work --json validate --all-errors
```

[Row planning](../../src/AgentTable.Core/RowEdits.cs) requires readable
input cells. [Workbook edits](../../src/AgentTable.IO/WorkbookEdits.cs)
append additions in input order. The candidate must satisfy all applicable
rules, so two values under a uniqueness constraint can swap in one batch.
Explicit deletions are cleared before validation and compacted afterward
to preserve original error locations. Individual operation errors can name
`operations[1]` for the second entry. Cell errors retain worksheet addresses.

The batch returns input `revision`, `backup`, `impact` counts (`added`,
`updated`, `deleted`) and one entry per operation in `changes`. Each entry
reports `op`, `key`, `sourceRow`, `targetRow` and effective `before` and
`after` values. Updates show the affected top-level fields. Adds and
deletes show the complete row on the applicable side and null on the
other. Single commands return the row details directly without `op`,
alongside `revision` and `backup`. All row writes support `--dry-run` and
`--if-match` under [workbook replacement](WORKBOOKS.md#workbook-replacement).

## Cell repairs

If invalid cells prevent a normal edit, run `validate --all-errors --json`.
Use the diagnostic's `file` to choose the workbook and copy `location`
and `actual` exactly. For example, if a lower maximum makes quality 3
invalid at `Data!D4`, preview
`row repair Item --location 'Data!D4' --expect 3 --value 2 --dry-run`.

For multiple cells, supply `row repair <table> --file <path>` or `--stdin`.
This [repair test](../../tests/AgentTable.Tests/RepairTests.cs) fills a
blank name and replaces a malformed numeric literal.

```json
{"repairs":[
  {"location":"Data!B2","expect":"","value":"'001"},
  {"location":"Data!C2","expect":" 05 ","value":"5"}
]}
```

All three properties are strings. Preserve spaces, leading zeros, lowercase
boolean literals and the empty string for a blank. Each distinct address
must appear in the current workbook's validation errors. Correct invalid
detail links explicitly. A mismatched literal gives `CONFLICT`. Resolve
formulas, unsupported cell types, lost precision, layout problems and
diagnostics with null `actual` at the source.

A [repair](../../src/AgentTable.IO/WorkbookRepair.cs) cannot empty a physical
row. The entire candidate must pass validation and reload verification in
one operation. Preview `changes` with the literal `before` and `after`,
then conditionally apply the same repairs with the input `revision`.
