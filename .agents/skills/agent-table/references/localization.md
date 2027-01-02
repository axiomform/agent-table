# Resolve references and review translations

Use the [workspace setup](../SKILL.md#establish-the-workspace). Prefix command
examples with `agent-table -w $work --json`. Substitute the actual tables,
keys, paths and locales.

## Inspect stored keys and displays

- Inspect `schema show` for `display`, `kind`, `locale`, `ref` and
  `sourceMaxLength`. A business reference to the source catalog stores the key.
  Keep that key stable across wording changes. An ordinary table can declare a
  literal string display without a catalog.
- Use
  `row get Stage --key 42 --select 'rewards[0].item_id' --with-source --resolve --locale zh-Hans`.
  Read stored values in `values` and displays in `resolved`. Repeat `--locale` for
  additional languages. A draft retains its state and a missing translation has
  null text. Check `row refs Language --key item.medium_potion.name` for direct
  physical uses and XML defaults. Check external callers separately before
  deleting keys.
- Page through resolved queries, reverse uses and
  `text list --locale zh-Hans --status Missing,Invalid,Changed,Unconfirmed` with
  `--if-view-match` set to the first `viewRevision`. Recheck that view before
  deriving edits. Use the separate workbook `revision` for writes. On conflict
  refresh the affected inputs.

## Review and confirm a translation

- Review each key, context, template parameters, current text and
  `sourceRevision`. Preserve escaped braces and parameter names. Use
  [ordinary row edits](rows.md#edit-one-workbook) for source wording or drafts.
  Never assign `source_revision` or `confirmation` directly. Only confirm a
  translation that has been reviewed.
- Read `text list --locale zh-Hans` without a status filter to include
  current translations. For one locale, save a [UTF-8 batch](workspace.md#preserve-literals)
  such as `./translations.json`. Use each key once. Replace each placeholder
  with that key's reviewed `sourceRevision` from `data.rows`. All operation
  values are strings.

```json
{"operations":[
  {"op":"add","key":"ui.play","sourceRevision":"<play revision>","text":"开始游戏"},
  {"op":"update","key":"ui.reward.received","sourceRevision":"<reward revision>","expect":"获得{item} ×{count}","text":"已获得 {count} 个{item}"},
  {"op":"confirm","key":"ui.quit","sourceRevision":"<quit revision>","expect":"退出游戏"}
]}
```

Use `add` only for a missing translation. Both `update` and `confirm` must
match the exact stored text in `expect`. Only `update` replaces it.

```powershell
$textHash = (Get-FileHash -LiteralPath ./translations.json).Hash
$preview = agent-table -w $work --json text apply --locale zh-Hans --file ./translations.json --dry-run | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$preview.success) { throw ($preview.diagnostics | ConvertTo-Json) }
$preview.data.changes | ConvertTo-Json -Depth 10
```

Check the exact text and `Current` status of each result. Stop for preview
requests. For authorized confirmation use this preview's workbook revision.

```powershell
if ((Get-FileHash -LiteralPath ./translations.json).Hash -ne $textHash) { throw 'Translations changed. Preview again.' }
$saved = agent-table -w $work --json text apply --locale zh-Hans --file ./translations.json --if-match $preview.data.revision | ConvertFrom-Json -DateKind String
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
agent-table -w $work --json validate --all-errors
```

## Check coverage

Check `text status` and `text validate --target client --all-errors` for
a configured client, or `text validate --all-errors` for the unnamed export.
Use `--enabled` or `--locale <tag>` instead of a target to check every source
key including drafts. If a review copy is requested,
`xlsx preview Stage --locale zh-Hans --out ./review` writes a new file
outside the workspace and generated directories.

Use [target settings](exports.md) to check which keys and languages reach
each export. An unused draft can fail the broader enabled-locale check
while the selected target builds.
