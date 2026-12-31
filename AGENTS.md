# Working on AgentTable

Start with the [development index](README.md). AgentTable is a .NET 10
tool for configuration tables. The workspace and the CLI process's
current directory are independent.

Before editing a file, read the applicable `AGENTS.md` files from the
repository root through its directory. For changes across modules, check
each affected path. Local instructions cover [workbook IO](src/AgentTable.IO/AGENTS.md),
[generation](src/AgentTable.Generator/AGENTS.md) and [tests](tests/AGENTS.md).

## Choose an entry point

| Task | Read |
| --- | --- |
| Decide what an edit should preserve | [Design decisions](docs/design/README.md) and [walkthroughs](docs/design/FLOWS.md) |
| Change a component or trace a write | [Architecture and module boundaries](ARCHITECTURE.md) and the relevant [contract](docs/contracts/README.md) |
| Build the checkout or reproduce a failure | [Development setup](DEVELOPMENT.md) and [testing](TESTING.md) |
| Change arguments or diagnostics | [CLI contract](docs/contracts/CLI.md) and [validation scope](docs/contracts/VALIDATION.md#validation-scope) |
| Work on a configuration workspace | [agent-table skill](.agents/skills/agent-table/SKILL.md) |
| Update documentation | [Page ownership](DEVELOPMENT.md#maintain-the-documentation) and [documentation checks](TESTING.md#documentation-checks) |
| Review, stage or commit changes | [Git conventions](.agents/skills/git/SKILL.md) |

## Language and documentation

- Use `AgentTable` for the product and .NET namespaces. Use `agent-table`
  for the CLI, tool package, workspace skill and file names such as
  `agent-table.yaml`.
- Reply in the user's language unless they request another language.
- Use English for code, identifiers, comments, logs, exceptions, diagnostics
  and Git commit messages. Write all project documentation in English,
  including agent instructions, skills and supporting documents.
- Create only documentation needed to develop, test or maintain the project.
  Leave public-facing overviews, showcases and end-user guides for a separate
  publication task.
- Preserve the original language of third-party code, licenses, generated
  content, external diagnostics and user data.

## Design boundaries

- Follow [module responsibilities](ARCHITECTURE.md#state-ownership).
  Manage dependency versions centrally in [Directory.Packages.props](Directory.Packages.props).
- Do not maintain backward compatibility. When syntax changes, remove
  obsolete syntax and aliases. Do not add or retain code that supports or
  detects them.
- [XML](docs/contracts/SCHEMA.md) is the sole source of schema definitions.
  Discover tables recursively. Pair `Name.table.xml` with `Name.xlsx` in
  the same directory. Do not add a manual registry.
- The optional root `agent-table.yaml` declares global settings and export
  destinations. Resolve YAML paths from the workspace and CLI paths from the
  process directory. Apply [target visibility](docs/contracts/EXPORTS.md#target-visibility)
  to exports only. Validate the full source before generating any target.
- Keep [worksheet data](docs/contracts/WORKBOOKS.md) to headers and literal
  cell values. Preserve source locations. Never guess names or mappings,
  evaluate formulas or silently convert or discard data. Removing rows or
  columns requires an explicit row deletion, field drop or capacity drop.
- Preserve field numbers. Reserve a deleted field's number and name together.
  Specify each migration explicitly and preview it before applying.
  Start [schema edits](docs/contracts/SCHEMA-EDITS.md) from the original XML.
  Bind `planRevision` to the operations and all discovered inputs. Validate
  the combined candidate across workbooks and export targets before grouped
  publication. Keep the backup and pending journal if rollback cannot finish.
- Check for conflicts and save a backup when replacing a workbook. Validation
  and generation must leave source files unchanged. Keep repository
  instructions out of configuration workspaces, including `examples/GameConfig`.
  The CLI must leave workspace owners' instructions untouched.
- The generator accepts only validated tables. Use the embedded Scriban
  template for `.proto` files and write ProtoJSON separately. Never invoke
  protoc or generate C# in production code. Keep MCP, migration expressions
  and XML fields nested directly inside other fields out of scope.

## Verification

- From the repository root, run `dotnet build AgentTable.slnx -c Release`
  and `dotnet test AgentTable.slnx -c Release`.
- For protocol template, generated output, packaging or CLI integration
  changes, also run `pwsh -File ./scripts/verify.ps1`. It runs the
  [independent consumer](TESTING.md#independent-consumer) outside the
  solution. Tests may use protoc.
- For writes or migrations, use [temporary directories](DEVELOPMENT.md#temporary-workspace)
  to check previews, explicit operations, rejected changes and preservation
  of original values. Never run destructive tests on user tables.
- Keep documented commands in sync with the CLI. Exclude build caches,
  backups and test output from commits.
