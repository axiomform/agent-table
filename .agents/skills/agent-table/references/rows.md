# Inspect, edit and repair table rows

Use the [workspace setup](../SKILL.md#establish-the-workspace). Start with
the read that matches the task. For a display or translation use
[reference queries](localization.md).

## Inspect the data

The examples use PowerShell. Substitute the actual directory, table, key and field paths.

```powershell
agent-table -w $work --json schema show Item
agent-table -w $work --json schema types
agent-table -w $work --json schema rules
agent-table -w $work --json row get Item --key 1001 --with-source
$page = agent-table -w $work --json row list Item --where tradable=true --select 'id,sell_price' --limit 50 | ConvertFrom-Json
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

Use `row add`, `row update` or an explicitly requested `row delete` for a single
key. Prefer precise leaf assignments such as `--set 'drops[0].count=3'`. A whole
object replaces omitted members with blanks and a whole array clears surplus
slots. Treat input as literals. Compute requested values before invoking the CLI.

To blank an optional or defaulted scalar or enum use
`row update Stage --key 42 --clear next_id --dry-run` or the update member
`"clear":["next_id"]`. Combine with `set` only on disjoint paths. Missing optional
values skip value constraints. Explicit zero and false are present. Clearing a
defaulted cell restores its XML default. JSON null is invalid.

For multiple edits, build one UTF-8 JSON batch per table. Use the XML names, short
enum symbols, decimal strings for every `long` and `ulong` (including keys) and
native JSON numbers for other numeric types. Use each typed key once. Include the
key in an add's `set`. An update cannot change the key. A delete takes only `op`
and `key` and removes owned detail rows.

```powershell
$edits = '{"operations":[{"op":"update","key":1001,"set":{"sell_price":"120"}},{"op":"update","key":1002,"set":{"sell_price":"240"}}]}'
$preview = $edits | agent-table -w $work --json row apply Item --stdin --dry-run --if-match $page.data.revision | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$preview.success) { throw ($preview.diagnostics | ConvertTo-Json) }
$preview.data.changes
```

Use `--file ./edits.json` for a saved batch. The example reuses the Item page
above. When starting from another read, supply its workbook revision. Review
affected keys, before and after values and deletions. For preview-only requests,
stop here. For authorized writes apply the same payload with the preview's input
revision. A revision covers source bytes, directly related workbooks and
applicable XML, including global rules. It does not bind the payload.

```powershell
$saved = $edits | agent-table -w $work --json row apply Item --stdin --if-match $preview.data.revision | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
agent-table -w $work --json validate --table Item --all-errors
```

Run workspace-wide `validate --all-errors` for incoming references and global
rules. A scoped validation checks the selected table and its direct reference
indexes. On `REF_IN_USE`, inspect the reported source and avoid cascading edits.
Check the write result before reporting success. Preserve the backup path. On a
lock or conflict, inspect the current file and re-evaluate the change before
retrying. Avoid writing the XLSX directly.

## Repair invalid rows

Run `validate --table Item --all-errors --json` with the workspace option. Normal
queries and edits require readable cells. Check the diagnostic file before choosing
the table to repair. For a reported invalid cell, copy its exact `location` and
`actual` to `row repair Item --location 'Data!D4' --expect 3 --value 2 --dry-run`.
Check the intended value against the schema and user request. A null `actual`
requires resolving the source problem separately. Never evaluate a formula or
infer missing precision.

All errors must be resolved together. For multiple cells, pass
`{"repairs":[{"location":"Data!D4","expect":"3","value":"2"}]}` to
`row repair Item --stdin`. All three properties are strings. Preserve spaces,
leading zeros and empty strings. Preview and conditionally apply as above.
