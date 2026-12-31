# Schema edits and grouped recovery

Use the original [XML definitions](SCHEMA.md) to plan a change across
tables, shared types, rules and their workbooks. One declaration edit can
affect several files. The plan shows the combined result before publishing
any source. [Generation](EXPORTS.md) remains a separate operation.

| Starting point | Operation |
| --- | --- |
| New table | [`schema create`](CLI.md#create-a-table) creates an XML file in one step. |
| Original XML, with or without workbooks | Preview an [individual command](#individual-commands) or a [batch](#json-batch). |
| Destination XML already on disk | [Compare and sync one workbook](MIGRATIONS.md). |
| Completed edit to undo or interrupted publication | [Restore a backup or recover the pending group](#publication-and-recovery). |

## Preview a shared change

Start from the repository root with a fresh
[temporary workspace](../../DEVELOPMENT.md#temporary-workspace).
Inspect the [six uses of the shared member](SCHEMA.md) before previewing.
The [example batch](../../examples/schema-changes.json) renames
[`ItemStack.count`](../../examples/GameConfig/Types/ItemStack.struct.xml)
to `quantity`, converts it to `long` and adds a `bonus` member filled
with `9`. It also adds an enum symbol and a row count rule.

```powershell
$batch = './examples/schema-changes.json'
$plan = dotnet $cli -w $work --json schema apply --file $batch --dry-run | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$plan.success) { throw ($plan.diagnostics | ConvertTo-Json) }
$plan.data | ConvertTo-Json -Depth 20
```

Only Monster and Stage need workbook migrations. The rule on Skill
changes only its XML. Compare `tables[].impact` with `tables[].values`.
In Monster, one populated cell needs conversion. The other two counts
remain blank and inherit the same default. The CLI JSON for their
effective values changes from the number `1` to the decimal string `"1"`.
See how the [rename reaches consumers](../design/FLOWS.md#how-far-does-a-rename-travel).

After reviewing the [result](#result-contract), publish to the same copy
and retain the backup ID for [restore](#publication-and-recovery).

```powershell
$saved = dotnet $cli -w $work --json schema apply --file $batch --if-match $plan.data.planRevision | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$saved.success) { throw ($saved.diagnostics | ConvertTo-Json) }
$saved.data.backup
dotnet $cli -w $work --json validate --all-errors
```

## Declarations and references

`schema refs <name> [--local <type>] [--field <member>]` reads declarations
without opening XLSX files. The result includes `owner`, `member`, direct
XML `references` (file, line, owner, attribute and original value) and
expanded `uses` (table, path, sheet and columns). For example,
`schema refs Stage --local Info --field kind` selects `Stage.Info.kind`.
Query an enum symbol to find bound defaults. Preview checks actual cell
values. For incoming uses of a **row key**, see [`row refs`](LOCALIZATION.md#reference-queries).

Address existing declarations by their original, exact names. A field
command selects one of three scopes.

| Field owner | CLI owner and options | JSON scope |
| --- | --- | --- |
| Table | `Item` | `"table":"Item"` |
| Shared struct | `ItemStack --shared` | `"owner":"ItemStack"` |
| Local struct | `Stage --local Info` | `"table":"Stage","owner":"Info"` |

A rename rewrites only [bound tokens](../../src/AgentTable.IO/SchemaReferences.cs)
in `index`, `display`, `type`, `ref`, `uniqueBy`, table rule paths,
sequence groups and `uniqueAcross`. It preserves unrelated names, literals
and comments. Use the **final** spelling in new paths and explicit
replacements. Resolve dependent uses in the same batch when dropping a
type, changing a key or removing a display field. Deletes never cascade.

## Individual commands

Prefix these forms with `schema`. Append `--dry-run` for preview or
`--if-match <planRevision>` for publication. The
[command handlers](../../src/AgentTable.Cli/SchemaCommands.cs) construct
the same edits as `schema apply`.

### Fields and keys

| Command | Effect |
| --- | --- |
| `field add <owner> <name> --type <type> [--no N] [--fill <literal>]` | Append a field. Allocate the next number above all active and reserved numbers, skipping 19000–19999, or supply an unused legal number. |
| `field update <owner> <field>` | Set or remove XML attributes. Include the required [migration flags](#physical-changes). |
| `field rename <owner> <field> <to>` | Keep the number and relative column order at every use. |
| `field drop <owner> <field>` | Remove its columns or detail sheet and reserve the original number and name together. |
| `rekey <table> <field>` | Select a new primary key. Check uniqueness and incoming references. Preserve detail owners by original row. |

Field attributes use `--type`, `--comment`, `--default`, `--min`, `--max`,
`--min-length`, `--max-length`, `--unique`, `--min-items`, `--max-items`,
`--layout`, `--target`, `--presence`, `--pattern`, `--unique-items`,
`--unique-by`, `--ref` and [`--source-max-length`](LOCALIZATION.md#content-constraints).
Supply `true` or `false` for uniqueness. Repeat `--unset` using XML spelling
such as `--unset maxLength`. Removing a default differs from setting
`default=""`. A missing or required attribute cannot be unset.

### Types and enum symbols

Types are shared by default. Add `--table <table>` for a local type.
Use `--dir` relative to the workspace for a new shared definition.

| Command | Effect |
| --- | --- |
| `type add <name> --kind struct --field name:type` | Repeat `--field` for members. A column array uses `name:type[]:maxItems`. |
| `type add <name> --kind enum --value NONE=0` | Repeat `--value SYMBOL=number`. Start with zero. |
| `type update <name>` | Set `--comment` or remove it with `--unset comment`. |
| `type rename <name> <to>` | Update bound uses, signatures and the shared filename when applicable. |
| `type drop <name>` | Remove an unused local declaration or shared XML file. |
| `enum add <type> <symbol> --no N` | Append an unused symbol and number. |
| `enum update <type> <symbol>` | Modify only the comment as for a type. Symbol renaming and renumbering are unsupported. |
| `enum drop <type> <symbol>` | Reserve the symbol and number. Remaining defaults or cells using it fail validation. |

### Rules

Use `schema show <table>` or `schema rules` to obtain the original
zero-based `index` and `digest`. The digest checks the expected declaration.
For a workspace rule, use `--global` with the rules file stem as owner.

| Command | Effect |
| --- | --- |
| `rule add <owner> --type <kind>` | Append a rule. Use `--dir` to place a new global rules file. |
| `rule update <owner> <index> --expect <digest> --type <kind>` | Replace the entire rule. |
| `rule drop <owner> <index> --expect <digest>` | Remove the rule and any resulting empty rules block or global rules file. |

Supply the arguments for the [rule kind](VALIDATION.md#table-rules).

| Kind | Arguments |
| --- | --- |
| `unique` | `--fields info.chapter,name_key` |
| `sequence` | `--field info.number --start 1 [--step 1] [--group-by info.chapter]` |
| `rowCount` | At least one of `--min N` and `--max N` |
| [`uniqueAcross`](VALIDATION.md#workspace-rules) | `--global --fields Item.id,Monster.id,Skill.id,Stage.id` |

## JSON batch

`schema apply` accepts one UTF-8 document via `--stdin` or `--file <path>`
relative to the process directory. The only root member is a nonempty
`operations` array. [The parser](../../src/AgentTable.Cli/SchemaJson.cs)
rejects unknown or duplicate properties, nulls and unsupported operations.
Parsing and addressing errors can identify `operations[i]`. Final binding
errors point to candidate XML. Existing cell errors keep source coordinates.

| `op` | Other members |
| --- | --- |
| `field.add` | [Owner scope](#declarations-and-references), `name`, `type`, optional `no`, `fill` and XML field attributes. |
| `field.update` | Owner scope, `field`, nonempty `set` object or `unset` array or both, and applicable migration flags. |
| `field.rename`, `field.drop` | Owner scope and `field`. Rename also requires `to`. |
| `table.rekey` | `table` and the new `field`. |
| `table.update` | `table` and either `"set":{"display":"name_key"}` or `"unset":["display"]`. Only ordinary tables support this [display edit](LOCALIZATION.md#schema-edits). |
| `type.add` | `name`, `kind`, optional `table` for a local type or `dir` for a shared file, optional `comment`. Supply `fields` for structs or `values` for enums, or add members separately in the same batch. |
| `type.update`, `type.rename`, `type.drop` | `name` and optional `table`. Update supplies `comment` or `"unset":["comment"]`. Rename requires `to`. |
| `enum.add`, `enum.update`, `enum.drop` | `enum`, symbol `name` and optional `table`. Add requires `no` and accepts `comment`. Update changes the comment as for a type. |
| `rule.add`, `rule.update`, `rule.drop` | Exactly one of `table` or `global`. Add and update require `rule` with `type` and XML attributes. Global add accepts `dir`. Update and drop require `index` and `expect`. |

Use XML attribute names. A struct entry in `fields` follows `field.add`
without `op` or scope. An enum entry in `values` has `name`, `no` and
optional `comment`.

| JSON type | Members |
| --- | --- |
| Nonnegative integer | Field and enum numbers, indexes, lengths, array bounds and row count bounds. |
| Boolean | `unique`, `uniqueItems`, `convert`, `promote`, `relayout`, `drop`. |
| String | Other attribute values and literals, including field `min` and `max`, sequence `start` and `step`, `default` and `fill`. Separate paths or targets with commas, including `"fields":"Item.id,Monster.id,Skill.id,Stage.id"` for `uniqueAcross`. |

New types register before their members. Rule indexes refer to the
original list even after a drop. Reject overlapping sets and removals.
Each existing declaration accepts one operation, with one exception.
A field can be both renamed and updated using the **original** name for
both operations, as in the [example batch](../../examples/schema-changes.json).

## Planning and validation

1. [Capture inputs](../../src/AgentTable.Application/SchemaInputs.cs).
   The opaque `planRevision` binds the workspace root, plan format,
   paths and bytes of all discovered XML, paired workbooks and optional
   root YAML, and the normalized operations in order. An added workbook,
   same-length change or changed fill invalidates the token. JSON object
   order and formatting whitespace do not affect it.
2. [Patch the original XML](../../src/AgentTable.IO/SchemaDocuments.cs)
   and reload the candidate. Preserve unrelated nodes and comments.
   Unchanged files keep their bytes. Edited files can normalize quoting,
   spacing and indentation. A batch with no changes fails with `SCHEMA_EDIT`.
3. [Expand each declaration edit](../../src/AgentTable.Core/SchemaMigration.cs)
   into physical paths in every affected workbook. Resolve existing layout
   differences first. [Adopt](MIGRATIONS.md#workbook-states) untracked
   workbooks under the original schema before changing their definitions.
   A physical migration requires readable original data. A constraint-only
   edit can resolve an existing violation if the complete result validates.
4. [Validate the combined candidate](../../src/AgentTable.Application/SchemaChanges.cs).
   Check all stored tables, references against final key indexes, global
   rules, and [projections and symbols](EXPORTS.md) for each configured
   target or the unnamed export. XML-only definitions are allowed. Stored
   tables need all referenced workbooks and global peers. Hidden data is
   still checked. Translation drafts may remain.

### Physical changes

New required scalar or enum fields in populated rows need a valid default
or fill. An XML default leaves inherited cells blank. A fill writes one
literal to the new member in existing rows and elements. Increasing capacity
in the same batch never fills new slots. Removing the last populated cell
of a retained column element fails with `EMPTY_ELEMENT`. Comments and
constraints normally leave workbooks untouched. Enum membership changes
update the recorded symbols. Use `xlsx sync <table> --refresh` to refresh
formatting hints separately.

| Change in `field update` | Required confirmation |
| --- | --- |
| Change a field type | `--convert`. Migrate struct members individually. |
| Promote a scalar to column array slot zero | `--convert --promote` and a positive `--max-items`. Remove incompatible attributes. The reverse conversion is unsupported. |
| Reduce column capacity | `--drop` removes trailing slots and their data while retaining the field. A tighter sheet bound must fit every existing position. |
| Move between columns and a sheet | `--relayout` with the target layout and any capacity change. Only layout moves are allowed in that batch. |

For instance, with the original Stage XML intact, this batch moves
`rewards` to a detail sheet and keeps the existing limit. If the XML
already specifies `layout="sheet"`, use the
[single-workbook move](MIGRATIONS.md#moving-an-existing-array) instead.

```json
{"operations":[
  {"op":"field.update","table":"Stage","field":"rewards","set":{"layout":"sheet"},"relayout":true}
]}
```

Apply the [conversion checks](MIGRATIONS.md#conversion-and-data-loss)
to the original typed value, even for a floating-point number stored
as text or inherited from an unchanged default. For example, a `double`
default of `9007199254740993` reads as `9007199254740992`. Converting that
literal to `long` would change the effective value and fails with
`PRECISION`. See [schema workflow tests](../../tests/AgentTable.Tests/SchemaWorkflowTests.cs).

## Result contract

Preview with `--dry-run` to verify without creating directories, temporary
files, backups or a journal. Publication requires `--if-match` with this
preview's `data.planRevision`. Omitting both flags reports `ARGUMENT`.
A [single-workbook revision](WORKBOOKS.md#workbook-replacement) cannot
authorize a schema edit. Preview reserves no files. On `CONFLICT`, inspect
the current sources and preview again.

| Member in [CLI result](CLI.md#json-results) `data` | Contents for an edit |
| --- | --- |
| `planRevision` | Token for these inputs and operations. |
| `changes` | Declaration edits and bound reference rewrites with subject, file and before/after values. |
| `files` | Absolute paths classified as `read`, `create`, `replace` or `delete`. |
| `tables` | Per-table name, workbook path and `rows` count. A null count means there is no workbook. |
| `tables[].plan`, `tables[].impact` | Physical mapping, expanded operations and [migration impact](MIGRATIONS.md#migration-impact). Both are null for unchanged workbooks. |
| `tables[].values` | Counts of changed rows, typed values, defaults and added or removed elements. Up to ten examples give original row, paths, values and default flags. When invalid original data prevents comparison, see `tables[].originalError`. |
| `exports` | Per-target changes to protocol numbers and types, JSON names and representation, presence, defaults, enum symbols and reservations. A null target means the unnamed export. |
| `localization` | With a source catalog, `before` and `after` list each target's mode, protocol, symbols, possible bundles, standalone visibility and localized paths. See also `localizedKey` on export members. |
| `backup` | Null in preview. Publication returns the group `id` and absolute `directory`. |

Stable field numbers alone do not ensure consumer compatibility. Renaming
`sell_price` to `price` changes the JSON property from `sellPrice` to
`price`. A literal string can become a localized key without a wire type
change. [Test the generated files](../../TESTING.md) independently.

## Publication and recovery

[`SchemaTransaction`](../../src/AgentTable.IO/SchemaTransaction.cs)
serializes schema publishers within the workspace. External readers can see
intermediate files. Avoid concurrent Excel saves, row edits, sync and
generation while the group is being published.

1. Stage replacements beside their destinations. Copy originals to
   `.agent-table/backups/<id>/`. Record relative paths and before/after
   hashes in `manifest.json`. Recheck the complete source set, manifest
   bytes and backup hashes before publishing
   `.agent-table/transactions/pending.json`.
2. Check and replace each file individually. Excel locks, changed bytes,
   occupied new paths and unsafe links block publication. Check the
   published workspace, backups and journal again before removing the
   journal.
3. A failure before replacement leaves sources untouched. On a later
   failure, undo completed replacements in reverse order. If rollback
   cannot finish, preserve the backup and journal. Ordinary workspace opens
   report `RECOVERY_REQUIRED` while the journal exists.

| Situation | Preview | Apply with **this preview's** `planRevision` |
| --- | --- | --- |
| Undo a completed group | `schema restore <id> --dry-run` | `schema restore <id> --if-match <token>` |
| Finish an interrupted rollback after the writer stops | `schema recover --dry-run` | `schema recover --if-match <token>` |

**Restore** uses the saved `backup.id`. Every affected file must still
match its published version. Restore verifies the backup and checks the
candidate against current dependencies and generated symbols for every
target. Publication creates a fresh backup for the reverse operation.

**Recovery** can open a mixture of original and published files without
binding those versions into one schema. Its token covers the workspace
root, journal, current mix of recorded versions and presence of identified
staging files. Recovery reverts outstanding replacements and removes
matching staged files. It uses the existing backup. On `CONFLICT`, keep
unrecognized versions and the journal for reconciliation. A malformed
manifest or unsafe path reports `BACKUP`.

Both commands return `planRevision`, `id`, `files` and `backup`. Reopen
the workspace and run `validate --all-errors` after publication.
