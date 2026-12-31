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
- For authorized translations, supply one UTF-8 batch to
  `text apply --locale zh-Hans --file ./translations.json --dry-run`. Each
  operation needs `op`, `key` and the reviewed `sourceRevision`. An `add` needs
  new `text`, an `update` needs exact `expect` and new `text`, and a `confirm`
  needs only the reviewed `expect` in addition to the common properties. Review
  changes and apply the identical payload with `--if-match` set to the preview's
  `revision`. Keep the backup path.

## Check coverage

Check `text status` and `text validate --target client --all-errors`. Use
`--enabled` or `--locale <tag>` for every source key including drafts. Use
`xlsx preview Stage --locale zh-Hans --out ./review` for an inspection copy
outside the workspace and generated directories.

Use [target settings](exports.md) to check which keys and languages reach
each export. An unused draft can fail the broader enabled-locale check
while the selected target builds.
