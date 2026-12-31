---
name: agent-table
description: Use the AgentTable CLI to inspect, validate, edit, repair or migrate XML and XLSX configuration tables, manage fields, shared types and validation rules, restore schema backups, configure agent-table.yaml and generate target-specific proto3 and ProtoJSON. Use for AgentTable workspaces with paired Name.table.xml and Name.xlsx files or an explicit AgentTable request.
---

# AgentTable

Identify the user's workspace and preserve its instructions. Keep this
skill outside configuration directories. Use the installed `agent-table`
command or, from a source checkout, build `dotnet build AgentTable.slnx -c Release`
and substitute `dotnet src/AgentTable.Cli/bin/Release/net10.0/agent-table.dll`.
Check `--help` on the chosen build. Help and version output are plain text.

## Choose the task

| Starting point | Next step |
| --- | --- |
| A table, key or filter | [Inspect and page through rows](references/rows.md#inspect-the-data) |
| A requested value change or invalid cell | [Edit one workbook](references/rows.md#edit-one-workbook) or [repair reported cells](references/rows.md#repair-invalid-rows) |
| A key that needs a label or a translation | [Resolve references and review text](references/localization.md) |
| Fields, types, keys or rules to change in the original XML | [Plan the schema changes](references/schema-edits.md) |
| A workbook that differs from the current XML | [Compare and migrate one workbook](references/schema-edits.md#when-the-xml-already-changed) |
| A completed schema group to undo or an interrupted write | [Restore or recover](references/schema-edits.md#review-publish-and-restore) |
| A package, target or generated data set | [Configure and verify exports](references/exports.md) |

## Establish the workspace

The examples use PowerShell. Set `$work` to the existing configuration
directory. Resolve CLI file and output paths from the process directory,
YAML paths from the workspace root and `--dir` inside the workspace.

```powershell
$work = './Config'
agent-table -w $work --json workspace show
agent-table -w $work --json schema list
```

Use `--json`. Check the exit code, `success` and `diagnostics` before
using `data`. XML defines fields and relationships. Check `schema show`,
`schema types` and `schema rules` before assuming a name, type or mapping.
Keep each `Name.table.xml` beside `Name.xlsx`. For a new table use
`schema create` with explicit fields, then `xlsx create`. These two
commands create files immediately.

## Review and report

- For edits to existing data or declarations, preview with `--dry-run`
  and inspect the affected files and values. Stop at the preview for
  analysis-only requests. Only remove data when the user has requested
  that operation.
- For authorized writes, apply the same operations with `--if-match`.
  Use `data.revision` for one workbook and `data.planRevision` for a
  schema plan, restore or recovery. Use `viewRevision` only to repeat
  a read with `--if-view-match`.
- Save the backup path or group ID. Run `validate --all-errors` for a
  workspace check, including incoming references and global rules.
  Report the change, its verification and any unresolved diagnostics.
  Generate outputs only when requested.
- On `CONFLICT` inspect the changed sources and repeat the preview.
  On `RECOVERY_REQUIRED` preserve the journal and backup. Follow the
  [recovery steps](references/schema-edits.md#review-publish-and-restore).
  Never edit XLSX or rewrite XML to bypass a failed check.
