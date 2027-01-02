# Inspect, edit and repair table rows

Use the [workspace setup](../SKILL.md#establish-the-workspace). Prefix
command fragments with `agent-table -w $work --json` using the project's
CLI. For a display or translation use [reference queries](localization.md).

## Inspect the data

Substitute the actual directory, table, key and field paths.

```powershell
agent-table -w $work --json schema show Item
agent-table -w $work --json schema types
agent-table -w $work --json schema rules
agent-table -w $work --json row get Item --key 1001 --with-source
$page = agent-table -w $work --json row list Item --where tradable=true --select 'id,sell_price' --limit 50 | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$page.success) { throw ($page.diagnostics | ConvertTo-Json) }
$page.data
```

- XML defines the key, constraints, defaults and type names. Inspect `schema show`
  for declared `ref` targets and table rules, `schema types` for shared members
  and `schema rules` for workspace uniqueness. Only declared relationships are
  checked by the tool. Do not infer foreign keys from names.
- Use `row count` for totals. Repeated `--where path=value` filters are exact and
  conjunctive. A list returns `data.rows`, `total`, `offset`, `limit`, `hasMore`
  and `revision`. While `hasMore`, advance the offset by the number of rows
  received and pass the first revision to `--if-match`. Restart from fresh data on
  `CONFLICT`.
- `--select` returns literal path keys. Quote paths such as `'drops[0].count'`.
  Full rows omit absent optional fields. A selected missing field or array element
  projects to null. `--with-source` wraps each row in `sourceRow`, `values` and
  `defaulted`. For a single key, `row get --with-source` also supplies
  `data.revision` for `--if-match`. Leave inherited defaults blank unless the user
  wants an explicit value.

## Edit one workbook

For one key, preview `row add` or `row update` with `--dry-run`. Prefer precise
leaf assignments such as `--set 'drops[0].count=3'`. A whole object blanks
omitted members and a whole array clears surplus slots. Compute requested
values before invoking the CLI. An update preview shows only affected
top-level fields. Use `row get Item --key 1001 --with-source` to verify
other literals and inherited defaults.

Before an explicitly requested deletion, inspect `row refs Item --key 1003`
at the project workspace root. Page with `--if-view-match` and the first
`viewRevision`. Check XML defaults and any external callers.
Preview with `row delete Item --key 1003 --dry-run`.
On `REF_IN_USE`, report the referring file and location. Do not cascade.

To blank an optional or defaulted scalar or enum use
`row update Stage --key 42 --clear next_id --dry-run` or the update member
`"clear":["next_id"]`. Combine with `set` only on disjoint paths. Missing optional
values skip value constraints. Explicit zero and false are present. Clearing a
defaulted cell restores its XML default. JSON null is invalid.

For multiple edits, build one [UTF-8 JSON batch](workspace.md#preserve-literals)
per table. Use XML names, short enum symbols, decimal strings for every
`long` and `ulong` (including keys) and JSON numbers for other numeric types.
Use each typed key once. Include the key in an add's `set`. An update cannot
change the key. A delete takes only `op` and `key` and removes owned detail rows.

For example, save these edits as `./edits.json` and use the Item page above.

```json
{"operations":[
  {"op":"update","key":1001,"set":{"sell_price":"120"}},
  {"op":"update","key":1002,"set":{"sell_price":"240"}}
]}
```

```powershell
$editHash = (Get-FileHash -LiteralPath ./edits.json).Hash
$preview = agent-table -w $work --json row apply Item --file ./edits.json --dry-run --if-match $page.data.revision | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$preview.success) { throw ($preview.diagnostics | ConvertTo-Json) }
$preview.data.changes | ConvertTo-Json -Depth 30
```

When starting from another read, supply its workbook revision. Review
affected keys, before and after values and deletions. For preview-only requests,
stop here. For authorized writes apply the same payload with the preview's input
revision. A revision covers source bytes, directly related workbooks and
applicable XML, including global rules. It does not bind the payload.

```powershell
if ((Get-FileHash -LiteralPath ./edits.json).Hash -ne $editHash) { throw 'Batch changed. Preview again.' }
$saved = agent-table -w $work --json row apply Item --file ./edits.json --if-match $preview.data.revision | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
agent-table -w $work --json validate --all-errors
```

The full check includes incoming references and global rules.
`validate --table Item --all-errors` checks the selected table and its direct
reference indexes. Preserve the backup path. On a lock or conflict, inspect
the current file and re-evaluate the change before retrying.

## Repair invalid rows

Run `validate --table Item --all-errors`. Normal queries and edits require
readable cells. Check the diagnostic file before choosing the table to repair.
For a reported invalid cell, copy its exact `location` and
`actual` to `row repair Item --location 'Data!D4' --expect 3 --value 2 --dry-run`.
Check the intended value against the schema and user request. A null `actual`
requires resolving the source problem separately. Never evaluate a formula or
infer missing precision.

Resolve all errors in the workbook together. For multiple reported cells,
save a UTF-8 file such as `./repairs.json`. All three properties are strings.
Preserve spaces, leading zeros and empty strings.

```json
{"repairs":[
  {"location":"Data!D3","expect":"2","value":"1"},
  {"location":"Data!D4","expect":"3","value":"1"}
]}
```

```powershell
$repairHash = (Get-FileHash -LiteralPath ./repairs.json).Hash
$repair = agent-table -w $work --json row repair Item --file ./repairs.json --dry-run | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$repair.success) { throw ($repair.diagnostics | ConvertTo-Json) }
$repair.data.changes | ConvertTo-Json -Depth 10
```

Stop here for a preview. For an authorized repair, review every replacement
and apply the unchanged batch with this repair's revision.

```powershell
if ((Get-FileHash -LiteralPath ./repairs.json).Hash -ne $repairHash) { throw 'Repairs changed. Preview again.' }
$saved = agent-table -w $work --json row repair Item --file ./repairs.json --if-match $repair.data.revision | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
agent-table -w $work --json validate --all-errors
```
