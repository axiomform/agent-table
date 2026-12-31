# AgentTable contracts

Start with the boundary that changed. Each page describes the current
behavior for a file format or operation. [Design decisions](../design/README.md)
explain the trade-offs and [testing](../../TESTING.md) points to regression cases.

| Question | Contract |
| --- | --- |
| Which commands exist and how does a caller detect failure? | [CLI arguments, JSON and exit codes](CLI.md) |
| What defines a table, a type or a missing value? | [XML schemas, scalars and presence](SCHEMA.md) |
| Where is a logical value stored? What survives a save? | [Workbooks, signatures and replacement](WORKBOOKS.md) |
| Which rules and related tables participate in a check? | [Validation scope and diagnostics](VALIDATION.md) |
| How do I select paths, change several rows or correct invalid cells? | [Row queries, batches and repairs](ROWS.md) |
| Which files change together when editing a declaration? | [Schema plans, restore and recovery](SCHEMA-EDITS.md) |
| How do I align an existing workbook with XML already on disk? | [Workbook diff and explicit migration](MIGRATIONS.md) |
| What can a display resolve, and which translations are publishable? | [Reference queries, review and language bundles](LOCALIZATION.md) |
| What reaches each consumer and who owns old outputs? | [YAML, target visibility, proto3, ProtoJSON and manifests](EXPORTS.md) |

## Which revision applies?

Use the token returned by the operation whose inputs need to stay stable.
On `CONFLICT`, re-read those inputs and review the intended change again.

| Returned value | Where to send it | What it protects |
| --- | --- | --- |
| [`revision`](WORKBOOKS.md#workbook-replacement) | `--if-match` for ordinary row reads or a single-workbook write | Workbook and related sources. Keep the write payload unchanged yourself. |
| [`viewRevision`](LOCALIZATION.md#read-consistency) | `--if-view-match` on resolved reads, reverse references and translation queries | Query, policy and dependencies across pages. Grants no write authority. |
| [`sourceRevision`](LOCALIZATION.md#translation-lifecycle) | Each operation in `text apply` | Wording and context of one reviewed source key. The workbook revision still guards publication. |
| [`planRevision`](SCHEMA-EDITS.md#planning-and-validation) | `--if-match` on the corresponding schema edit, restore or recovery | The particular plan and its inputs. Restore and recovery each need their own preview. |

The [temporary workspace](../../DEVELOPMENT.md#temporary-workspace)
defines `$cli`, `$sandbox` and `$work` for the PowerShell examples.
For a change that spans several contracts, trace a
[worked example](../design/FLOWS.md) through the [implementation](../../ARCHITECTURE.md).
