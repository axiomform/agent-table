# AgentTable development

AgentTable pairs XML declarations with Excel workbooks and produces
proto3 schemas and ProtoJSON for each selected target. This index is for
maintainers working on the .NET 10 solution.

| Task | Start here |
| --- | --- |
| Build the checkout and reproduce a report safely | [Development setup](DEVELOPMENT.md) and a [temporary workspace](DEVELOPMENT.md#temporary-workspace) |
| Decide what must survive a change | [Design decisions](docs/design/README.md) and [worked examples](docs/design/FLOWS.md) |
| Find the code that reads, validates or writes a file | [Architecture and state ownership](ARCHITECTURE.md) |
| Check XML, XLSX, command results or generated data | [Format and behavior contracts](docs/contracts/README.md) and the [command index](docs/contracts/CLI.md) |
| Select regression cases or check a packaged build | [Testing](TESTING.md) and [performance measurements](tests/AgentTable.Benchmarks/README.md) |
| Change the repository or maintain the workspace skill | [Project instructions](AGENTS.md) and the [agent-table skill](.agents/skills/agent-table/SKILL.md) |

For a change that crosses modules, start with [Stage 42](docs/design/FLOWS.md#which-counts-would-change).
Three counts read as 1. Only two would change if the
[shared default](examples/GameConfig/Types/ItemStack.struct.xml) changed.
Follow those counts through the [two array layouts](docs/contracts/WORKBOOKS.md#array-worksheets)
and the [consumer checks](TESTING.md#independent-consumer).
