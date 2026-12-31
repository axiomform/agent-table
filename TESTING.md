# Testing AgentTable

## Release checks

Use the .NET 10 SDK from the repository root. See
[development setup](DEVELOPMENT.md) for the CLI and temporary workspace.

```powershell
dotnet build AgentTable.slnx -c Release
dotnet test AgentTable.slnx -c Release
```

The [solution](AgentTable.slnx) includes [AgentTable.Tests](tests/AgentTable.Tests/AgentTable.Tests.csproj).
The [independent consumer](#independent-consumer) needs generated protocols
and runs separately. For protocol template, generated output, packaging
or CLI integration changes, also run the [installed CLI checks](#installed-cli-checks).

## Checks by change

Choose cases by the behavior that could break. All linked test classes
run in the Release suite. Use the [walkthroughs](docs/design/FLOWS.md)
to follow effects across modules.

### Source interpretation

| Area | Observable result | Tests |
| --- | --- | --- |
| [Discovery and XML](docs/contracts/SCHEMA.md) | Discover nested pairs, reject invalid declarations and report the offending file and location. | [Workspace](tests/AgentTable.Tests/WorkspaceTests.cs), [validation](tests/AgentTable.Tests/ValidationTests.cs) |
| [Types and arrays](docs/contracts/SCHEMA.md#types-and-scopes) | Bind shared and local names, check enum symbols, preserve defaults, signatures and nested values. | [Type schemas](tests/AgentTable.Tests/TypeSchemaTests.cs), [composites](tests/AgentTable.Tests/CompositeTests.cs) |
| [Array worksheets](docs/contracts/WORKBOOKS.md#array-worksheets) | Resolve detail owners and positions. Keep logical order through edits and moves between layouts. | [Details](tests/AgentTable.Tests/DetailTests.cs) |
| [Presence and rules](docs/contracts/VALIDATION.md) | Distinguish absence from zero, handle clears and check patterns, typed tuples, sequences and row limits. | [Presence](tests/AgentTable.Tests/PresenceTests.cs), [constraints](tests/AgentTable.Tests/ConstraintTests.cs) |
| [Related tables](docs/contracts/VALIDATION.md#validation-scope) | Read only the required indexes for scoped validation. Detect incoming uses, stale revisions and global duplicates on writes. | [References](tests/AgentTable.Tests/ReferenceTests.cs) |

### Queries and writes

| Area | Observable result | Tests |
| --- | --- | --- |
| [CLI](docs/contracts/CLI.md) | Preserve argument handling, JSON envelopes, output streams, exit codes, diagnostic order and limits. | [CLI](tests/AgentTable.Tests/CliTests.cs), [validation](tests/AgentTable.Tests/ValidationTests.cs) |
| [Queries](docs/contracts/ROWS.md#row-queries) | Page and count the same matches. Preserve selected paths, defaults and revision scope. | [Queries](tests/AgentTable.Tests/QueryTests.cs) |
| [Row edits](docs/contracts/ROWS.md#row-edits) | Accept file and standard input, validate the final batch, preserve coordinates and use one backup. | [Row edits](tests/AgentTable.Tests/RowEditTests.cs) |
| [Repairs](docs/contracts/ROWS.md#cell-repairs) | Check exact diagnostic locations and literals, including detail links. Reject incomplete repairs. | [Repair](tests/AgentTable.Tests/RepairTests.cs) |
| [Workbook replacement](docs/contracts/WORKBOOKS.md#workbook-replacement) and [migration](docs/contracts/MIGRATIONS.md) | Preserve literals and numbers. Require explicit mappings. Check preview impact, original addresses, locks and stale saves. | [Workspace](tests/AgentTable.Tests/WorkspaceTests.cs), [migration](tests/AgentTable.Tests/MigrationTests.cs), [CLI](tests/AgentTable.Tests/CliTests.cs) |
| [Schema operations](docs/contracts/SCHEMA-EDITS.md#individual-commands) | Rename bound uses, preserve numbers and reservations, address original rule indexes and enforce batch syntax. | [XML edits](tests/AgentTable.Tests/SchemaDocumentTests.cs), [schema CLI](tests/AgentTable.Tests/SchemaCliTests.cs) |
| [Schema planning](docs/contracts/SCHEMA-EDITS.md#planning-and-validation) | Invalidate changed inputs or operations. Check combined workbooks, nested fills, promotions, relayout, rekey, enum retirement and projections. | [Schema changes](tests/AgentTable.Tests/SchemaChangeTests.cs), [workflows](tests/AgentTable.Tests/SchemaWorkflowTests.cs) |
| [Publication and recovery](docs/contracts/SCHEMA-EDITS.md#publication-and-recovery) | Protect external edits and recover interrupted stages. Verify backup integrity, late conflicts, rollback and restore. | [Transactions](tests/AgentTable.Tests/SchemaTransactionTests.cs) |

### Localization and output

| Area | Observable result | Tests |
| --- | --- | --- |
| [Displays](docs/contracts/LOCALIZATION.md#reference-queries) | Bind display fields, track view dependencies and retain detail addresses in review copies. | [Reference views](tests/AgentTable.Tests/ReferenceViewTests.cs) |
| [Catalogs](docs/contracts/LOCALIZATION.md#schema-binding) | Check locales, target policy, shared bounds and reserved names. Recover original literals and defaults on an isolated copy. | [Localization schemas](tests/AgentTable.Tests/LocalizationSchemaTests.cs), [migration](tests/AgentTable.Tests/LocalizationMigrationTests.cs) |
| [Translation review](docs/contracts/LOCALIZATION.md#translation-lifecycle) | Check digest vectors, state transitions, guarded writes and bundle ownership. | [Localization](tests/AgentTable.Tests/LocalizationTests.cs), [pilot](scripts/verify-localization.ps1) |
| [Settings and targets](docs/contracts/EXPORTS.md) | Filter protocol and data consistently. Protect external edits and retire stale files. A staging failure leaves existing outputs intact across targets. | [Settings](tests/AgentTable.Tests/WorkspaceSettingsTests.cs), [target exports](tests/AgentTable.Tests/TargetExportTests.cs) |
| [Protocol and ProtoJSON](docs/contracts/EXPORTS.md#generated-files) | Match the reference schema, order and escape options, parse all eight scalar types and preserve default values. | [Generator](tests/AgentTable.Tests/GeneratorTests.cs), [independent consumer](#independent-consumer) |

Run [performance measurements](tests/AgentTable.Benchmarks/README.md)
separately after functional checks pass.

## Workbook integrity

Use [TestWorkspace](tests/AgentTable.Tests/TestWorkspace.cs) with real XML
and XLSX files. Copy examples before editing and reopen the workspace after
XML changes. Keep all write tests in temporary directories.

- **Preview or rejection.** Compare the file list and original bytes,
  including existing backups. `MigrationTests.RejectMigration` checks both
  preview and apply for invalid candidates.
- **Publication failure.** Test an Excel lock and a same-length change to
  the source bytes. Preview can succeed while publication fails. Check
  the latest source and the absence of new backups or temporary files
  after rejection or completed rollback.
- **Success.** Compare preview and apply impact on identical inputs.
  Check the backup against the original bytes. Reopen the result and check
  layout, signatures, row positions and values. Inspect physical cells
  when a blank and an explicit default would read back identically.
- **Grouped writes.** Compare all source bytes after restore, including
  files created or retired in the forward change. Simulate a failure after
  a replacement and an interrupted rollback. Check that a pending journal
  blocks normal access and recovery protects unfamiliar versions while
  retaining the backup.

## Reference protocol

The test project compiles [Example.proto](tests/AgentTable.Tests/Fixtures/Example.proto)
with Grpc.Tools. `GeneratorTests` compares the rendered schema with that
fixture and parses generated ProtoJSON using the compiled type. Review the
fixture against the [output contract](docs/contracts/EXPORTS.md#generated-files)
independently of the template. Never generate the expected file from the
implementation under test.

## Installed CLI checks

Run the same [script](scripts/verify.ps1) as [Windows CI](.github/workflows/verify.yml)
with PowerShell 7.3 or later.

```powershell
pwsh -File ./scripts/verify.ps1
```

The script builds and tests in Release, packs a fresh publish directory,
installs `agent-table` from a temporary local feed and compares the installed
assembly hash with the build. It checks `generate --help` for the command
name and `agent-table.yaml`. The remaining checks work in temporary copies
and clean up in a `finally` block.

| Phase | Expected evidence |
| --- | --- |
| Baseline | From a separate directory, `workspace show` resolves [GameConfig paths](examples/GameConfig/agent-table.yaml) from the workspace. Each target exports five business tables with 14 total rows. The client gets two languages and the server gets English. |
| Text | Verify nine translations, resolve Stage 42 across both layouts and preview and apply the [translation batch](examples/translation-changes.json) with a matching revision. |
| Rows | Check [Stage rules](examples/GameConfig/Stages/Stage.table.xml) and [workspace uniqueness](examples/GameConfig/Resource.rules.xml). Preview a Skill batch from a file and apply it through standard input. Add a monster and update both layouts while clearing Stage 42's optional reference. |
| Schema | Find six column uses of `ItemStack.count`. Verify that the [schema preview](examples/schema-changes.json) leaves the sources untouched. The added drop brings the Stage fill count to 11. Apply with `planRevision` and inspect the backup manifest. |
| Export | Check both validation scopes, redirect one build relative to the process directory, then build all targets. Compare paths and source hashes before and after, verify no workspace `AGENTS.md` was created and check the 64-bit price in each target. |
| Restore | Run each consumer, preview and apply group restore, then compare the original source hashes. Create a Chest schema, create only its missing workbook and validate again. |
| Localization pilot | [Create a second workspace](scripts/verify-localization.ps1), confirm translations in reverse key order, resolve a reward, write a review workbook, export both targets and verify source hashes. |

## Independent consumer

[ConfigConsumer](tests/ConfigConsumer/ConfigConsumer.csproj) has no production
project references. It stays outside the solution because it compiles the
actual generated protocols. The script supplies the `ProtocolDir` build
property and passes the ProtoJSON directory and target name at runtime.
Build each target in a separate directory to isolate same-named messages.

[The consumer](tests/ConfigConsumer/Program.cs) imports `GameSDK.Config`
while the descriptor keeps `game.config.StageRow`. Google.Protobuf parses,
formats and reparses all 16 business rows, including the two additions.

- Check message equality, defaults, the cleared reference, explicit optional
  false, nested types and both array layouts. Verify `quantity` remains
  number 2 as `int64`, `bonus` gets 6 and `EPIC` gets 4.
- Check descriptors and values for the client-only Stage icon and server-only
  ItemStack weight. The client round-trips two language bundles, checks
  optional descriptions and formats the revised reward using the migrated
  quantity. The server sees only three English stage names.
- Build consumer-side indexes, resolve a monster's level, skill and reward
  and compare a boss reward to the next chapter's entry cost.

With `PilotTarget` set to `client` or `server` the same project compiles
[LocalizationPilot](tests/ConfigConsumer/LocalizationPilot.cs). It verifies
key order and field presence, reformats each bundle and renders a quest with
its NPC, dialogue and pickup count in English and Simplified Chinese. The
server checks its source-only diagnostic keys.

Both test projects use the protoc bundled with the Grpc.Tools version in
[Directory.Packages.props](Directory.Packages.props). No global protoc is
required. Check proto3 optional support and name collisions with the actual
consumer toolchain. Earlier checks found that protoc 3.21.12 rejected
`sell_price` and `sellprice` together while 35.1 accepted them.

## Documentation checks

- Follow the changed task from [README](README.md) and [AGENTS](AGENTS.md).
  Check incoming links, exact path case and section anchors, including
  module instructions and hidden skill directories. Search for retired
  filenames and titles in plain text.
- Check commands against the built CLI's `--help`. Run changed examples
  from their stated working directory in a [fresh copy](DEVELOPMENT.md#temporary-workspace).
  Check the expected values, failure codes and files written.
- Compare examples with their source declarations and current results.
  Keep protocol identifiers, workbook property names and digest prefixes
  exact even when document names change.
