# Command line and results

Use `agent-table -w <workspace> [--json] <command>`. The long form of `-w`
is `--workspace`. From a [built checkout](../../DEVELOPMENT.md#build-the-cli),
substitute `dotnet $cli` for `agent-table`. Use `--help` at any command
level to inspect its syntax and `agent-table --version` to identify the
build. Both return plain text.

## Paths and input

| Input | Resolution |
| --- | --- |
| `-w`, `--file`, `--proto-out`, `--json-out` and review `--out` | Relative to the CLI process directory or absolute |
| `--dir` on a declaration | Relative directory inside the workspace |
| `protoOut` and `jsonOut` in [agent-table.yaml](EXPORTS.md#workspace-settings) | Relative to the workspace root or absolute |

The workspace must already exist. Arguments beginning with `@` are
literal. The parser disables response files.
`--set`, `--where` and the `xlsx sync` options `--fill` and `--rename`
split pairs at the first equals sign and require distinct left sides.
For example, `--set name=A=B` assigns `A=B`. Quote array paths in shells
that expand brackets.

Batch commands take exactly one of `--file <path>` and `--stdin`. Supply
one UTF-8 JSON object containing a nonempty `operations` array, or
`repairs` for cell repairs. Duplicate properties and unknown members
are errors. The command determines the shape of each operation.

## Command index

The last column links to the format or behavior that the command exercises.
Reads leave the workspace unchanged. A write with `--dry-run` checks the
candidate without publishing. `xlsx preview` creates a separate file.

| Inspect or check | Inputs and result |
| --- | --- |
| `workspace show` | [Effective settings](EXPORTS.md#workspace-settings) and absolute destinations, even before XML loads |
| `schema list`, `schema show <table>` | [Discovered paths](SCHEMA.md#schema-files) and workbook existence, or fields, local types, rules and expanded columns |
| `schema types`, `schema rules` | [Shared definitions](SCHEMA.md#types-and-scopes) or [workspace rules](VALIDATION.md#workspace-rules) |
| `schema refs <name>` | Optional `--local` and `--field` narrow [bound declarations and physical uses](SCHEMA-EDITS.md) |
| `schema validate` | [Schema checks](VALIDATION.md#validation-scope) without workbook data |
| `xlsx diff` | Supply one table or `--all` to compare [headers and signatures](MIGRATIONS.md#workbook-states) |
| `row get`, `row list`, `row count` | One table and a key for get, optional filters for list and count. See [projection and paging](ROWS.md#row-queries). |
| `row refs <table> --key <value>` | Page [incoming uses and XML defaults](LOCALIZATION.md#reference-queries) |
| `text status`, `text list` | [Review state](LOCALIZATION.md#text-commands) by locale and source key |
| `validate` | Optional `--table <name>` changes [scope](VALIDATION.md#validation-scope). Success returns an array of table summaries. |
| `text validate` | Check [coverage](LOCALIZATION.md#text-commands) by locale, enabled languages or target |

| Create, change or publish | Effect |
| --- | --- |
| `schema create`, `xlsx create` | [Create a table](#create-a-table) in separate steps |
| `row add`, `row update`, `row delete`, `row apply` | [Edit one workbook](ROWS.md#row-edits) by typed key, individually or in a batch |
| `row repair` | [Repair invalid cells](ROWS.md#cell-repairs) by exact diagnostic location and expected literal |
| `xlsx sync` | [Migrate one workbook](MIGRATIONS.md#explicit-operations) against the current XML |
| `schema field`, `schema type`, `schema enum`, `schema rule`, `schema rekey` | [Edit a declaration](SCHEMA-EDITS.md#individual-commands) and its uses |
| `schema apply` | Combine [schema operations](SCHEMA-EDITS.md#json-batch) in one plan |
| `schema restore <id>`, `schema recover` | [Restore a completed group or finish rollback](SCHEMA-EDITS.md#publication-and-recovery) |
| `text apply --locale <tag>` | [Write reviewed translations](LOCALIZATION.md#authoring-and-confirmation) in one workbook |
| `xlsx preview <table>` | Write a [review workbook](LOCALIZATION.md#spreadsheet-review) with `--locale` and `--out` |
| `generate` | Validate all sources and publish [selected targets](EXPORTS.md#cli-selection) |

Use [the appropriate revision](README.md#which-revision-applies) when
applying a preview. Schema plans and `text apply` require `--if-match`
to publish. Row writes and `xlsx sync` also accept unconditional writes.

## Create a table

`schema create <table>` writes XML only and refuses to overwrite it.
`--dir` selects its directory and `--index` names its key (default `id`).
With no `--field` options the table has one `int` key. Otherwise include
the key explicitly. Repeat `--field` in number order, starting at 1.
Accepted forms are `name:type`, `name:type[]:maxItems` and `name:type[]:sheet`.

This example uses the [temporary workspace](../../DEVELOPMENT.md#temporary-workspace),
where `ItemStack` already exists. Inspect the declaration before creating
the workbook.

```powershell
dotnet $cli -w $work --json schema create Chest --dir Loot --field id:int --field 'rewards:ItemStack[]:sheet'
dotnet $cli -w $work --json schema show Chest
dotnet $cli -w $work --json xlsx create Chest
```

`xlsx create <table>` refuses to overwrite a workbook. `xlsx create --all`
skips existing workbooks and keeps earlier creations if a later one fails.
Both forms return an array of created paths. A new template can be empty
even when a [row count rule](VALIDATION.md#table-rules) requires data.

## JSON results

With `--json`, [CliApp](../../src/AgentTable.Cli/CliApp.cs) writes one
object to standard output. Success includes `data` and empty `diagnostics`.
For example, `row get Item --key 1001 --select 'id,sell_price'` returns
these values in the unmodified example.

```json
{
  "success": true,
  "data": { "id": 1001, "sell_price": "10" },
  "diagnostics": []
}
```

CLI rows use XML names and short enum symbols. The corresponding
[generated data](EXPORTS.md#generated-files) uses `rows`, `sellPrice`
and prefixed symbols. Both encode 64-bit integer values as decimal strings.
Counts and migration statistics stay numeric.

Failure omits `data` and supplies at least one diagnostic. For example,
`row get Item --key 2000` returns exit code 3.

```json
{
  "success": false,
  "diagnostics": [{
    "code": "ROW_NOT_FOUND",
    "message": "Table Item has no row with primary key '2000'",
    "file": null, "location": null, "field": null, "actual": null
  }]
}
```

Without `--json`, success prints indented data to standard output and
failure writes each diagnostic to standard error.

## Diagnostics and exit codes

A diagnostic always includes `code` and `message`. The remaining properties
are null when unavailable. `location` can identify an XML line, a worksheet
cell, an original row such as `Data!2:2` or a batch entry such as
`operations[1]`. With a repairable cell, `actual` gives the current literal.
An empty string means blank. A null value cannot guard a repair.

| Exit | Meaning | Examples |
| --- | --- | --- |
| 0 | Success | Includes a successful preview |
| 1 | Unexpected failure | `INTERNAL` |
| 2 | Command syntax or invalid argument combination | `ARGUMENT` |
| 3 | Schema, selection, data, migration or publication error | `XML`, `SELECTION`, `BINDING`, `RANGE`, `REF_IN_USE`, `CONFLICT`, `RECOVERY_REQUIRED` |
| 4 | I/O or access failure | `IO` |

Both `validate` and `text validate` accept `--all-errors`. Add
`--max-errors N` with a positive integer to bound the report. Without
collection they stop at the first error. Any collected `IO` diagnostic
takes precedence over exit 3. See [error collection](VALIDATION.md#collecting-errors)
and [translation diagnostics](LOCALIZATION.md#diagnostics).
