# AgentTable architecture

The CLI coordinates two paths through the [solution](AgentTable.slnx).
One reads and edits source workspaces. The other publishes data that
has already passed validation. They share the types and rules in Core.

```text
AgentTable.Cli
├── AgentTable.Application
│   └── AgentTable.IO
│       └── AgentTable.Core
└── AgentTable.Generator
    └── AgentTable.Core
```

## State ownership

| State or decision | Owner | Boundary |
| --- | --- | --- |
| Arguments, input streams, JSON envelopes and exit status | [CLI](src/AgentTable.Cli/CliApp.cs) | Parses commands and batches. Calls Application and passes validated exports to Generator. |
| Workspace settings, discovered sources, operation scope and dependencies | [Application](src/AgentTable.Application/Workspace.cs) | Chooses which files and relations to inspect, which workbooks to change and which targets to load. |
| YAML, XML documents, Excel cells, source snapshots, backups and journals | [IO](src/AgentTable.IO) | Translates files into domain inputs, preserves physical locations, verifies candidate bytes and replaces source files. |
| Types, typed values, rules, layouts, migration plans and target projection | [Core](src/AgentTable.Core) | Computes meaning from declarations and values. Has no project or package dependencies. |
| Protocols, ProtoJSON, staged files and output manifests | [Generator](src/AgentTable.Generator/ConfigGenerator.cs) | Receives an [ExportBatch](src/AgentTable.Core/Exports.cs) and owns publication in the selected output directories. |

## From files to rows

1. [Workspace](src/AgentTable.Application/Workspace.cs) reads settings,
   checks for pending schema recovery and discovers [declarations](docs/contracts/SCHEMA.md#schema-files).
   [SchemaXml](src/AgentTable.IO/SchemaXml.cs) registers shared types and
   loads tables. References bind after registration so cycles between
   tables work independently of file order. Reopen the workspace after
   external XML or YAML changes. Each CLI invocation reads fresh inputs.
2. The [layout compiler](src/AgentTable.Core/Layout.cs) expands a table into
   scalar and enum columns. [WorkbookFormat](src/AgentTable.IO/WorkbookFormat.cs)
   checks headers and signatures when a workbook opens. XML order and
   physical addresses can differ.
3. [Workbook](src/AgentTable.IO/Workbook.cs) supplies literal cells to
   [ValueAssembler](src/AgentTable.Core/ValueAssembler.cs). IO joins
   [detail rows](src/AgentTable.IO/DetailRows.cs) by owner and position.
   The resulting rows retain their source row numbers. A query can also
   request the paths that inherited defaults.
4. [Relations](src/AgentTable.Core/Relations.cs) builds indexes during
   reads and checks them once the necessary rows are available.
   `Workspace.Validate` collects summaries and diagnostics. A scoped check,
   an ordinary query and a complete export require [different inputs](docs/contracts/VALIDATION.md#validation-scope).

For display lookups and translation review, [ReadView](src/AgentTable.Application/ReadView.cs)
captures the query and dependencies before paging, reuses opened workbooks
and verifies the inputs. [ReferenceViews](src/AgentTable.Application/ReferenceViews.cs)
keeps labels separate from stored keys. [TextCatalog](src/AgentTable.Application/TextCatalog.cs)
uses the [translation rules](src/AgentTable.Core/Translation.cs) to report
review state. See [read consistency](docs/contracts/LOCALIZATION.md#read-consistency).

## Publication boundaries

### One workbook

[RelatedWorkbooks](src/AgentTable.Application/RelatedWorkbooks.cs) identifies
the direct dependencies shared by queries and writes. The workbook editor
checks a candidate in memory, serializes it and reopens it for comparison.
Only apply reaches [SafeFiles](src/AgentTable.IO/SafeFiles.cs), which checks
for conflicting changes and replaces the file with a backup. See
[workbook replacement](docs/contracts/WORKBOOKS.md#workbook-replacement).

### A group of source files

[SchemaChanges](src/AgentTable.Application/SchemaChanges.cs) captures
[inputs](src/AgentTable.Application/SchemaInputs.cs), patches the original
[XML documents](src/AgentTable.IO/SchemaDocuments.cs) and opens the
proposed declarations as a workspace. It prepares the affected workbooks
and checks relations against the combined candidate before
[SchemaTransaction](src/AgentTable.IO/SchemaTransaction.cs) publishes any
file. An interrupted rollback can leave a journal for
[recovery](docs/contracts/SCHEMA-EDITS.md#publication-and-recovery).
This publisher's lock does not serialize ordinary workbook writes.

### Generated files

`Workspace.LoadExports` selects destinations and loads the complete validated
data set into memory once. [LanguageExports](src/AgentTable.Application/LanguageExports.cs)
prepares the required bundles per target. The batch carries business
tables and target plans across the boundary to `ConfigGenerator.Generate`.

The generator uses the same [projection](src/AgentTable.Core/Exports.cs)
for [protocol rendering](src/AgentTable.Generator/ProtoSchema.cs) and
[ProtoJSON](src/AgentTable.Generator/ProtoJson.cs). It stages every selected
directory and checks [output ownership](docs/contracts/EXPORTS.md#output-ownership)
before publishing. A failure during publication can leave some new files
in place. Source recovery and output regeneration are separate operations.

[Consumer tests](TESTING.md#independent-consumer) compile the published
protocols outside the solution. Consumers compile the protocols, build
runtime indexes, look up rows and substitute parameters in localized text.
