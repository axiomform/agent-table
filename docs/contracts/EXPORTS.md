# Workspace settings and generated files

In [GameConfig](../../examples/GameConfig), `Stage` uses the same
`ItemStack` for a cost, a reward and a drop. The server needs each
stack's weight. The client needs the stage icon. Both exports read the
same XML and workbooks. XML determines which fields reach each target,
and YAML determines where the files go.

## Workspace settings

[WorkspaceYaml](../../src/AgentTable.IO/WorkspaceYaml.cs) reads only
`agent-table.yaml` at the root given to `-w`. The file is optional and
must be a regular file when present. Recursive schema discovery works
independently. These are the [example settings](../../examples/GameConfig/agent-table.yaml).

```yaml
package: game.config
options:
  csharp_namespace: GameSDK.Config
localization:
  locales:
    zh-Hans: {enabled: true}
targets:
  client:
    protoOut: ../artifacts/client/Protocol
    jsonOut: ../artifacts/client/Data
    localization: all
  server:
    protoOut: ../artifacts/server/Protocol
    jsonOut: ../artifacts/server/Live Data
    localization: source
```

Use one mapping with literal scalar values and nested mappings. Reject
unknown properties, duplicate keys including case variants, sequences,
tags, anchors, aliases and multiple documents. An absent file or `{}`
selects package `config`, empty `options` and `targets`, and no explicit
locale policy. `workspace show` returns the effective package, options,
targets with absolute paths and any localization settings. It reads no
schemas or workbooks and creates no directories.

| Setting | Contract |
| --- | --- |
| `package` | Each dot-separated segment matches `[A-Za-z][A-Za-z0-9_]*`. Changing it changes every fully qualified Protobuf name. |
| `options` | Map native Protobuf option names matching `[A-Za-z][A-Za-z0-9_]*` to nonblank, single-line strings without control characters. |
| `targets` | Names match `[A-Za-z][A-Za-z0-9_-]*`. Use exact spelling. Each requires both `protoOut` and `jsonOut`. |
| `localization` | With a source catalog, configure translation locales here and a mode on each named target. See [publication settings](LOCALIZATION.md#publication-settings). |

The package and file options apply to **every** protocol across targets.
Option names retain their spelling and sort in ordinal order. The renderer
quotes each value and escapes backslashes and double quotes. Use string
options such as `java_package` or `go_package`. Boolean, numeric and enum
options need unquoted literals. The consumer compiler checks support and
types. An empty mapping emits no options.

For example, `option csharp_namespace = "GameSDK.Config";` selects the
[C# namespace](https://protobuf.dev/reference/csharp/csharp-generated/#file-structure)
while preserving `game.config.StageRow` and the ProtoJSON
keys. Without that option the C# tooling infers `Game.Config`.

## CLI selection

Resolve YAML paths from the **workspace root**. Resolve `-w`, `--proto-out`
and `--json-out` independently from the **process directory**. Absolute
paths also work. One target can share a directory between formats. Across
targets, normalized absolute directories must differ even ignoring case
and even for overrides. Output directories cannot traverse files or links.

| Workspace | Options for `generate` |
| --- | --- |
| No named targets | `--proto-out <dir> --json-out <dir>` for the unnamed export |
| One or more targets | `--target <name>` with optional paired directory overrides |
| One or more targets | `--all-targets` with the configured directories only |

Run from the checkout root with the [temporary workspace](../../DEVELOPMENT.md#temporary-workspace).
The first build uses the copy's YAML. The second redirects just the
client, keeping its projection and language policy.

```powershell
dotnet $cli -w $work --json workspace show
dotnet $cli -w $work --json generate --all-targets
dotnet $cli -w $work --json generate --target client --proto-out "$sandbox/Protocol" --json-out "$sandbox/Data"
```

[Workspace.LoadExports](../../src/AgentTable.Application/Workspace.cs)
resolves the selection, validates and loads **all** source tables once,
then checks the selected [language bundles](LOCALIZATION.md#language-bundles).
Even an error in a hidden field blocks the build. Only a validated batch
reaches [ConfigGenerator](../../src/AgentTable.Generator/ConfigGenerator.cs).

## Target visibility

For ordinary schemas, only `table` and `field` accept `target`, including
fields in local and shared structs. Use a comma-separated list such as
`target="client,server"`. Trim each name and reject empty, unknown or
duplicate entries. Explicit lists require configured targets. Omitting
the attribute inherits visibility and admits future targets where the
enclosing declaration allows them.

- Table scope bounds top-level fields and local members. The primary key
  must reach every target of its table. Shared members can name any
  configured target. Follow visibility along the entire field path.
- For each named target, [ExportProjection](../../src/AgentTable.Core/Exports.cs)
  follows visible fields through structs and both array layouts. Keep
  reachable local types and reject a reachable struct with no fields.
  The unnamed export retains all local declarations. Enums remain complete.
- Preserve numbers and existing reservations. Filtering creates no new
  reservations. The protocol and data writers use the same projection.

| Example declaration | Client | Server |
| --- | --- | --- |
| [Stage.icon](../../examples/GameConfig/Stages/Stage.table.xml), number 9 | Included | Omitted |
| [ItemStack.weight](../../examples/GameConfig/Types/ItemStack.struct.xml), number 5 | Omitted everywhere | Included everywhere |
| `ItemStack` reservation for `old_count`, number 4 | Both reserved | Both reserved |
| [Item.name_key and description_key](../../examples/GameConfig/Items/Item.table.xml) | Included | Omitted |

`schema list`, `schema show` and `schema types` expose declared `targets`
as arrays or null for inheritance. Schema loading checks visibility for
every configured target. See [validation scope](VALIDATION.md#validation-scope)
for scoped reads. Workbook signatures, row queries and source validation
use the full schema. Visibility changes alone need no workbook migration.

Repeat previews after XML changes. The [workbook revision](WORKBOOKS.md#workbook-replacement)
excludes YAML. A [schema plan](SCHEMA-EDITS.md#result-contract) includes
YAML in `planRevision`, checks all projected contracts and reports
declaration changes in `exports`.
Publishing a plan leaves generated files and manifests untouched.

## Generated files

Each visible ordinary table produces `Name.proto` and a
[ProtoJSON](https://protobuf.dev/programming-guides/json/) file named `Name.json`.
The [embedded template](../../src/AgentTable.Generator/Templates/Table.proto.sbn)
declares `syntax = "proto3"`, a `NameRow` message containing local types
and fields, and a `NameTable` wrapper with `repeated NameRow rows = 1`.
Emit each reachable shared type once per target in its own `Name.proto`.
Each protocol imports its direct shared dependencies in ordinal name order.
Shared definitions have no data files. For each reservation, emit separate
statements for the number and name. Check [generated symbols](../../src/AgentTable.Core/ExportContract.cs)
independently for each target.

| XML or workbook value | Protocol | [ProtoJSON writer](../../src/AgentTable.Generator/ProtoJson.cs) |
| --- | --- | --- |
| [Single scalar](SCHEMA.md#scalar-values) or enum | `optional`, even for required XML fields | Omit absent fields. Include explicit zero, false and effective defaults, including an empty string. |
| `Item.sell_price` with value 50 | `optional int64 sell_price = 6` | `"sellPrice": "50"` |
| `Rarity` value `RARE` | `RARITY_RARE = 2` | `"RARITY_RARE"` |
| Single struct | Message field | Object with projected members |
| Array in columns or a detail sheet | `repeated` element type | Array in logical element order, including `[]` when empty |

Use lowerCamelCase field names and decimal strings for all 64-bit integers
at every depth. Prefix enum values and reserved enum names with the
uppercase snake case type name. For example, the client sees this first
drop in `Stage.json` at `rows[0].drops[0]`. The corresponding field is
`repeated ItemStack drops = 7`.

```json
{ "itemId": 1002, "count": 1, "rarity": "RARITY_RARE" }
```

Use workbook row order and XML declaration order. An empty table emits
`{"rows":[]}`. Write UTF-8 without a BOM, LF line endings, no timestamps
and no absolute paths. Coordinate field renames with consumers because
the JSON key changes even when the number stays fixed.

The [CLI](CLI.md) returns one result per visible table in target declaration
order, then table discovery order. Each includes `target` (null for the
unnamed export), `table`, absolute `proto` and `json` paths, `rows` count and
`sharedProtocols` including transitive dependencies. Bundles follow each
target's tables. Compile each target separately and deduplicate protocol
paths within it. Different targets can give the same message different
fields. Production leaves compilation to consumers. See the
[independent consumer](../../TESTING.md#independent-consumer) for the round trip.

## Output ownership

Each selected directory has one `.agent-table-manifest.json` with `target`
and a `files` map of generated names to SHA-256 hashes. A shared directory
covers both formats. Treat the manifest as build metadata. An empty target
still updates its manifests even when it returns no result entries.

1. [OutputDirectory](../../src/AgentTable.Generator/OutputDirectory.cs)
   stages files beside their destinations. Check all selected directories,
   manifest owners, safe filenames and hashes before publishing any target.
2. Regenerate missing managed files. Accept an existing requested file
   matching the staged bytes, even if unmanaged. Otherwise replace only a
   file matching its previous managed hash.
3. Recheck for concurrent changes, publish files, remove obsolete managed
   files that still match their hashes and publish each manifest last.
   This also retires unused shared protocols and language bundles.
   Leave unrelated files and unselected directories alone, including old
   locations after a target moves or disappears.
4. Clean up temporary files on failure. Validation, staging and preflight
   failures preserve existing outputs. Publication uses individual file
   operations. A late lock or conflict can leave earlier files published.
   Preserve external edits, resolve the cause and rerun with consistent
   inputs. Avoid concurrent builds into the same directories.

| Diagnostic | Check |
| --- | --- |
| `YAML`, `PACKAGE`, `PROTO_OPTION`, `OUTPUT` | Configuration, package, file option or destination |
| `TARGET`, `SELECTION`, `ARGUMENT` | Visibility, selected targets or incomplete output pair |
| `PROTO_NAME` | Generated symbols or bundle names colliding within a target |
| `MANIFEST` | Malformed metadata, unsafe entry or different target owner |
| `CONFLICT` | External edit or unmanaged file with different contents |

See [target export tests](../../tests/AgentTable.Tests/TargetExportTests.cs)
for projection, partial failures, retirement and ownership checks.
