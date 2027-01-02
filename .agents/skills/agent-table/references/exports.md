# Workspace settings and generation

Use the [workspace setup](../SKILL.md#establish-the-workspace). Prefix command
fragments with `agent-table -w $work --json`. Inspect the actual targets
and destinations before generating.

## Package and directories

Use the exact names in `workspace show` under `data.targets`. An optional
`agent-table.yaml` at the workspace root declares them. Keep tables and fields in
XML. This example assumes no source catalog.

```yaml
package: game.config
options:
  csharp_namespace: GameSDK.Config
targets:
  client:
    protoOut: ../Client/Protocol
    jsonOut: ../Client/Data
  server:
    protoOut: ../Server/Protocol
    jsonOut: ../Server/Data
```

- The package defaults to `config`. The same package and `options` apply to every
  table and shared protocol across targets. Compile targets independently.
- Use native Protobuf option names and single-line string values in `options`. The
  example sets the C# namespace to `GameSDK.Config` while preserving `game.config`
  in Protobuf. Omit `csharp_namespace` to infer `Game.Config`. Verify option
  support with the consumer toolchain.

## Change export settings

Choose the workflow by the declaration being changed.

- **Field visibility.** Preview, for example,
  `schema field update Item quality --target client --dry-run`. To restore
  inheritance use `--unset target` in place of `--target client`. Check
  `exports` and use the [schema plan](schema-edits.md#review-publish-and-restore)
  and its `planRevision` for an authorized edit.
- **Table visibility and workspace settings.** The CLI reads the table's
  `target` attribute and root YAML but has no plan command for editing them.
  Review a minimal diff against the originals. Preserve unrelated settings,
  field numbers, comments and formatting. For a preview, test the proposed
  files on an isolated copy of the complete workspace. Check `workspace show`,
  `schema validate` and `validate --all-errors` there. Keep generation separate.
  For an authorized edit, recheck the originals for concurrent changes,
  apply only the reviewed diff and repeat the checks at the real root.
  A manual edit has no CLI backup or grouped rollback.

## Check visibility

- Set `target="client"` or `target="client,server"` on a table or field, including
  struct members. Omitting it inherits all enclosing targets, including newly
  added ones. Review unrestricted data before adding an export destination. The
  key must reach every target of its table. Shared types follow visible
  references. Enumerations remain complete.
- Check `schema show` and `schema types` for declared `targets`. A null list means
  inherited visibility. Row queries read complete data. Target-only changes leave
  the workbook layout unchanged. Generation validates every source table,
  including hidden fields, before checking the selected targets.

## Publish selected targets

- For one configured target, run
  `agent-table -w $work --json generate --target client`. To redirect that build,
  supply both `--proto-out` and `--json-out`. Use `generate --all-targets` only
  when all configured destinations are intended. Without configured targets use
  `agent-table -w $work --json generate --proto-out ./Protocol --json-out ./Data`.
- Check the returned target, table and output paths. Each selected directory
  maintains `.agent-table-manifest.json` and retires unmodified managed files that
  leave the export, even when no tables remain. Treat the manifest as build
  metadata. On `CONFLICT` or `MANIFEST`, inspect the named path and preserve
  external edits. Use fresh override directories for an isolated build.
- With a [source catalog](localization.md), set each named target's `localization`
  to `all`, `source` or `none`. The unnamed export uses `all`. Enable translations
  via `localization.locales.<tag>.enabled`. Check target-specific standalone keys
  and visible localized references. A participating target emits one
  `Localization.proto` and one JSON file per selected locale.

## Verify consumer inputs

- For each target, collect the returned `proto` paths **and** every entry in
  `sharedProtocols`. Compile distinct paths once with the consumer toolchain.
  Shared types have no separate data file. Keep each `json` path, including
  every locale sharing `Localization.proto`.
- Check ordinary data under `rows` against the projected schema. CLI queries
  use XML names and short enum symbols. ProtoJSON uses lowerCamelCase
  (`sell_price` becomes `sellPrice`) and prefixed enum symbols (`RARE` in
  `Rarity` becomes `RARITY_RARE`). Both encode `long` and `ulong` as decimal
  strings. Absent optional fields are omitted. Effective defaults, zero
  and false remain present. Compare row counts and representative values.
