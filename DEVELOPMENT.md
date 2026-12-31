# Working from a checkout

Run the examples from the repository root with the .NET 10 SDK and
PowerShell 7.3 or later. The [solution](AgentTable.slnx) builds the CLI,
four libraries, tests and the benchmark harness. The SDK restores packages
on build. [Directory.Build.props](Directory.Build.props) sets the target
framework and treats warnings as errors. Manage versions in
[Directory.Packages.props](Directory.Packages.props).

## Build the CLI

```powershell
dotnet build AgentTable.slnx -c Release
$cli = './src/AgentTable.Cli/bin/Release/net10.0/agent-table.dll'
dotnet $cli --help
```

Use `dotnet $cli` for this checkout. An installed `agent-table` can refer
to a different build. Rebuild after source or embedded template changes.
[Testing](TESTING.md) covers the Release suite, local tool installation
and compilation of the generated protocols in a separate project.

## Temporary workspace

Run the build block above first. Start each independent experiment with a
fresh copy of [GameConfig](examples/GameConfig). The sandbox keeps workbooks,
backups and the example's relative export directories together.

```powershell
$sandbox = [System.IO.Directory]::CreateTempSubdirectory('agent-table-dev-').FullName
$work = Join-Path $sandbox 'GameConfig'
Copy-Item -LiteralPath './examples/GameConfig' -Destination $work -Recurse
dotnet $cli -w $work --json workspace show
dotnet $cli -w $work --json validate --all-errors
```

A fresh copy has five business tables and two catalogs. Check the absolute
destinations in `workspace show` before generating. For example, the
[client data directory](examples/GameConfig/agent-table.yaml) resolves to
`artifacts/client/Data` under `$sandbox`. A CLI argument such as
`--file ./examples/schema-changes.json` still resolves from the checkout.
The [path rules](docs/contracts/CLI.md#paths-and-input) apply even when
the CLI process starts outside the workspace.

For a minimal reproduction, start with an empty directory under `$sandbox`.
This [table](docs/contracts/CLI.md#create-a-table) needs no shared definitions.

```powershell
$empty = New-Item -ItemType Directory -Path (Join-Path $sandbox 'Empty')
dotnet $cli -w $empty.FullName --json schema create Product --field id:int --field price:long
dotnet $cli -w $empty.FullName --json xlsx create Product
dotnet $cli -w $empty.FullName --json validate
```

Keep repository instructions outside all configuration directories.
Discard the temporary copy when finished, after preserving any files
needed to diagnose a failure.

## Trace a change

1. Start with an [observable outcome](docs/design/FLOWS.md). Identify the
   [owner of the state](ARCHITECTURE.md) and read the applicable
   [project instructions](AGENTS.md) before editing.
2. Inspect the [contract](docs/contracts/README.md) alongside the reader,
   writer and a real caller. To investigate a workbook change, compare a
   source cell with `row get --with-source` and a preview. For an export,
   inspect the emitted protocol and the data consumed by the application.
3. Choose [regression checks](TESTING.md#checks-by-change). Include a
   rejected change and check which files stayed untouched.

## Maintain the documentation

Keep the [repository index](README.md) and [agent entry point](AGENTS.md)
short. Put the reason for a decision in [design](docs/design/README.md),
the current implementation in [architecture](ARCHITECTURE.md), the exact
file or command behavior in its [contract](docs/contracts/README.md) and
the evidence to check in [testing](TESTING.md). Link to that explanation
where a reader has to make a choice. Incorporate changes into the owning
topic so the reader can find today's behavior in one place.

Keep the [workspace skill](.agents/skills/agent-table/SKILL.md) usable when
copied out of this checkout. Its links stay inside the skill directory.
When a command changes, check the help, examples, skill and affected tests
together. [Check the documentation](TESTING.md#documentation-checks) from
both entry points.
