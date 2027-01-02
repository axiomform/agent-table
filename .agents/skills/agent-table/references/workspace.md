# Start in a project

## Select the CLI

Check project instructions, build scripts and tool manifests for the command
and version the project uses. Run from the same working directory as the
project command. An AgentTable source checkout is optional.

For a local .NET tool, look for `dotnet-tools.json` or
`.config/dotnet-tools.json` in the project or its ancestors. Run
`dotnet tool list --local` from the project directory. If the pinned tool
needs restoration, follow the project's procedure for its trusted manifest
(typically `dotnet tool restore`). Check the local build even if a different
build is on PATH.

```powershell
dotnet tool run agent-table -- --version
dotnet tool run agent-table -- --help
```

For an installed command, check `Get-Command agent-table`,
`agent-table --version` and `agent-table --help`. For a project wrapper or
a supplied DLL, use its actual invocation throughout. Check subcommand help
on that same build. Version and help are plain text.

If no command is available, use the project's documented setup. Report
any missing tool or runtime. Avoid silently installing a global tool or
changing a pinned version.

## Locate the root

1. Start with the workspace named by the user or project. Look for existing
   `-w` or `--workspace` arguments in build and CI scripts. Resolve them from
   the directory where the command runs. Check parent directories of the
   requested table for `agent-table.yaml`. Only the file directly under
   the chosen root applies. It is optional.
2. Check the layout of sibling tables and shared `*.struct.xml`, `*.enum.xml`
   and `*.rules.xml` files. Discovery recurses under the root, skipping
   `.git`, `.agent-table`, `Generated` and links. A nested YAML file does
   not stop discovery. Keep independent workspaces separate.
3. Inspect candidate roots with the two reads below. Check `data.targets`,
   package, table paths and workbook existence against the project. Default
   settings and an empty list can both succeed. If multiple roots remain
   plausible, clarify which one owns the change before publishing.

These reads assume a local tool and a workspace at `./Config`.

```powershell
$work = './Config'
dotnet tool run agent-table -- -w $work --json workspace show
dotnet tool run agent-table -- -w $work --json schema list
```

For example, if `Config/Orders` references `Config/Items` and the build uses
`-w ./Config`, keep that root even to edit one item. Use `validate --table Item`
for a scoped check and `validate --all-errors` at the same root for incoming
references and workspace rules.

| Path | Relative to |
| --- | --- |
| `-w`, `--file`, `--proto-out`, `--json-out`, review `--out` | CLI process directory |
| YAML `protoOut` and `jsonOut` | Workspace root |
| `--dir` for a declaration | Workspace root, must stay inside it |

## Preserve literals

- Prefer a fresh UTF-8 JSON file outside the workspace and generated outputs.
  Use `--file` with its actual path for both preview and apply. Check that
  its bytes still match the reviewed batch. A workbook revision does not
  cover the payload. For `--stdin`, first verify the shell sends UTF-8.
  Windows PowerShell 5.1 can silently replace non-ASCII text with `?`.
- Decode CLI output as UTF-8. In `pwsh` 7.5+ use
  `ConvertFrom-Json -DateKind String` so timestamp-shaped keys and text
  retain their spelling. In other environments inspect the original JSON
  or use a parser that preserves strings. Keep the original batch for reuse.
- Check the preview against the requested literals, including non-ASCII
  characters, whitespace, leading zeros and template parameters. Stop on
  unexpected substitutions even if `success` is true.

## Create a table

For a preview request, describe the proposed paths and fields only.
Both creation commands write immediately and refuse to overwrite their own
file. Run each step separately and stop on failure.

For authorized creation, start with an existing workspace or create the
requested empty directory. No YAML or registry is needed. Check the root
as above. Use `schema list` to distinguish a new table from a missing
workbook. Each `Name.table.xml` pairs with `Name.xlsx` in the same directory.

**New table.** Check both destination paths are free. Create the XML and
inspect it. Include the key explicitly when supplying fields. `--index`
defaults to `id`. Field numbers start at one in declaration order.

```powershell
agent-table -w $work --json schema create Product --dir Items --field id:int --field title:string --field price:long --field 'tags:string[]:3'
agent-table -w $work --json schema show Product
```

**Missing workbook.** After inspecting the new XML or an existing declaration
with `exists=false`, create only the requested workbook and validate.

```powershell
agent-table -w $work --json xlsx create Product
agent-table -w $work --json validate --all-errors
```

Expect `Items/Product.table.xml` and `Items/Product.xlsx` in the new example.
A row count rule may require [adding rows](rows.md#edit-one-workbook).

- Use a required top-level integer or string key with no default. Scalars are
  `bool`, `int`, `uint`, `long`, `ulong`, `float`, `double` and `string`.
  Use exact declared names for structs and enums.
- `tags:string[]:3` allocates three column slots. `tags:string[]:sheet` uses
  a detail worksheet for a top-level array. Apply additional constraints,
  references and defaults through [schema edits](schema-edits.md).
