---
name: agent-table
description: Use the AgentTable CLI to create, inspect, validate, edit, repair or migrate configuration tables, review translations and generate proto3 and ProtoJSON. Use for explicit AgentTable requests or projects identified by agent-table.yaml or paired Name.table.xml and Name.xlsx files.
---

# AgentTable

## Establish the workspace

Read and preserve the project's instructions. Keep this skill outside the
configuration directory. On first use, [check the project setup](references/workspace.md).
Prefer the project's pinned tool. For a local .NET tool, replace the
leading `agent-table` in example commands with
`dotnet tool run agent-table --` from the manifest's project.

Set `$work` to the confirmed root. Discovery runs **downward** from `-w`.
A table's own directory can pass validation while hiding incoming references,
shared rules and the parent configuration. Resolve ambiguous roots before
writing or generating.

```powershell
agent-table -w $work --json workspace show
agent-table -w $work --json schema list
```

Use `--json`. Check the exit code, `success` and `diagnostics` before using `data`. Compare
the returned targets and table paths with the project. XML defines fields
and relationships. Inspect `schema show`, `schema types` and `schema rules`
before choosing names or mappings. Use [UTF-8 batches](references/workspace.md#preserve-literals)
for literal text. The PowerShell parsing examples use `pwsh` 7.5 or later.

## Choose the task

| Starting point | Next step |
| --- | --- |
| An empty workspace, new table or missing workbook | [Create a table or its workbook](references/workspace.md#create-a-table) |
| A table, key or filter | [Inspect and page through rows](references/rows.md#inspect-the-data) |
| A requested value change or invalid cell | [Edit one workbook](references/rows.md#edit-one-workbook) or [repair reported cells](references/rows.md#repair-invalid-rows) |
| A key that needs a label or a translation | [Resolve references and review text](references/localization.md) |
| Fields, types, keys or rules to change in the original XML | [Plan the schema changes](references/schema-edits.md) |
| A workbook that differs from the current XML | [Compare and migrate one workbook](references/schema-edits.md#when-the-xml-already-changed) |
| A completed schema group to undo or an interrupted write | [Restore or recover](references/schema-edits.md#review-publish-and-restore) |
| A package, target or generated data set | [Configure and verify exports](references/exports.md) |

## Review and report

- For analysis only, stop at reads and dry runs. `schema create`, `xlsx create`,
  `xlsx preview` and generation write files immediately. Review a diff for
  [YAML and table visibility](references/exports.md#change-export-settings).
  Only remove data when explicitly requested.
- Preview row edits, repairs, `text apply`, `xlsx sync`, schema plans, restore
  and recovery with `--dry-run`. Inspect affected files and values.
  Row writes and sync can publish immediately if this flag is missing.
- To publish an authorized dry run, repeat the operations with `--if-match`.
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
