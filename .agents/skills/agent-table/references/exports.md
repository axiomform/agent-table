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

## Check visibility

- Set `target="client"` or `target="client,server"` on a table or field, including
  struct members. Omitting it inherits all enclosing targets, including newly
  added ones. Review unrestricted data before adding an export destination. The
  key must reach every target of its table. Shared types follow visible
  references. Enumerations remain complete.
- Check `schema show` and `schema types` for declared `targets`. A null list means
  inherited visibility. Row queries read complete data. Target-only changes leave
  the workbook layout unchanged. Run `schema validate` and workspace-wide
  `validate --all-errors` before generation.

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
  `Localization.proto` and one JSON file per selected locale. Compile distinct
  protocol paths once and retain every data file.
