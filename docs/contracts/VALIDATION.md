# Validation and relationships

In [GameConfig](../../examples/GameConfig), a [Stage](../../examples/GameConfig/Stages/Stage.table.xml)
can reference several monsters. A stage ID must also be unique across
four tables. Checking Stage alone tests the monster keys. Checking the
workspace also detects a stage ID already assigned to a skill.

## Validation scope

Run these read-only checks from the repository root in PowerShell with
the [temporary workspace](../../DEVELOPMENT.md#temporary-workspace).

```powershell
dotnet $cli -w $work --json schema validate
dotnet $cli -w $work --json validate --table Stage --all-errors
dotnet $cli -w $work --json validate --all-errors --max-errors 20
dotnet $cli -w $work --json text validate --target client --all-errors
```

| Operation | What it checks |
| --- | --- |
| `schema validate` | XML definitions, field constraints, paths, references, catalog binding, target visibility and workspace rules. Returns counts of tables, shared types and rule files without reading XLSX. |
| `xlsx diff` | [Layout and signatures](WORKBOOKS.md) against XML. Matching headers alone cannot establish row validity. |
| Ordinary `row get`, `row list`, `row count` | All local rows, detail sheets and table rules, even outside the page. Related files contribute to the revision. [Resolved views](LOCALIZATION.md) also read the selected dependencies. |
| `validate --table Stage` | Selected schema and workbook, transitive shared types and direct reference indexes. Includes source text where a length bound needs it. Skips incoming references, workspace rules and unrelated sources. |
| `validate` | Every schema and workbook, all references and workspace rules, including fields hidden from exports. Checks catalog data independently of translation coverage. |
| `text validate` | Full validation followed by [translation coverage](LOCALIZATION.md) for the selected locales or target. Source failures prevent the coverage pass. |
| `generate` | Full validation and the required translations for each selected target before publishing [outputs](EXPORTS.md). |

The selected name matches the table file stem ignoring case. Duplicate
definitions of that table still fail. On success, both forms of `validate`
return an array of table summaries. The scoped check above returns
`[{"table":"Stage","rows":3}]` in `data`, even though it reads other indexes.
For example, it checks `Monster.id` for `enemy_ids` without following
the [Monster.skill_id](../../examples/GameConfig/Encounters/Monster.table.xml)
reference to Skill.

### Write checks

- [Row edits](ROWS.md) require readable input cells. Table rules apply to
  the final batch, allowing an initial insert to satisfy a minimum row
  count. Edits, repairs and [single-workbook migrations](MIGRATIONS.md)
  check outgoing references and all applicable workspace rules. Deletion,
  repair, migration and edits to the source catalog also check incoming
  uses. Changes never cascade to other workbooks.
- [Schema edits](SCHEMA-EDITS.md) validate all stored workbooks together
  under the proposed XML. Both ends of a relationship use their final
  values. A declaration may precede its workbook, but every index needed
  by a stored table must exist. Plans also check export projections.
- Changing only a constraint preserves field numbers, column order,
  workbook signatures and protocol declarations. Reopen the workspace
  to load changed XML and repeat any pending preview. Use `xlsx sync`
  with `--refresh` to update workbook hints.

## References

```xml
<field no="10" name="next_id" type="int" presence="optional" ref="Stage.id" />
<field no="3" name="enemy_ids" type="int[]" minItems="1" maxItems="3" uniqueItems="true" ref="Monster.id" />
```

A field's `ref="Table.key"` requires the exact table and primary key
spelling and the identical integer or string type. Translation tables
cannot be reference targets. For localized keys, [`sourceMaxLength`](LOCALIZATION.md#content-constraints)
constrains the referenced source text.

[Reference binding](../../src/AgentTable.Core/References.cs) runs after
table registration. Self-references and cycles between tables are legal.
For fields with `ref`, each populated scalar or scalar array element must
match a key, including every use of a shared member. Only absence skips
the lookup. For instance, a blank `next_id` ends a chain. An explicit
zero or a value inherited from an XML default must resolve.

## Uniqueness

All uniqueness checks compare parsed values after [defaults](SCHEMA.md#field-presence).
Strings use ordinal, case-sensitive comparison. Tuples compare each member
independently, so separators inside a string have no special meaning.
Skip a key if any component is absent.

| Declaration | Scope |
| --- | --- |
| `unique="true"` | One top-level scalar or enum across table rows |
| `uniqueItems="true"` | Elements of a scalar or enum array within one owner |
| `uniqueBy="item_id,rarity"` | Tuples of struct members within one owner's array |

Both array forms work in either [storage layout](SCHEMA.md#arrays) and
are mutually exclusive. XML Boolean flags use lowercase `true` or `false`.
Lists in `uniqueBy`, `fields` and `groupBy` use distinct, nonempty,
comma-separated paths with surrounding whitespace trimmed. Start at
the array element for `uniqueBy` and the table row for table rules.
Paths can cross singular structs and must end at a scalar or enum.
Array traversal and indexed paths are invalid.

## Table rules

A table may contain one nonempty `rules` element. Each child is a leaf.
[Stage](../../examples/GameConfig/Stages/Stage.table.xml) checks these
three rules in declaration order.

```xml
<rules>
  <unique fields="info.chapter,name_key" />
  <sequence field="info.number" start="1" groupBy="info.chapter" />
  <rowCount min="1" />
</rules>
```

- `unique` requires at least two paths. A duplicate identifies the
  offending row and the first row with the same tuple.
- `sequence` requires an integer field and a `start`. The optional
  `step` defaults to 1 and must be positive. Both literals must fit
  the field type. Optional `groupBy` paths exclude the sequence field.
  Skip rows missing a group member or sequence value. Within each
  observed group, sort a copy, reject duplicates and check the start
  and exact step using wider integer arithmetic. Workbook order stays
  intact. There is no required final value.
- At most one `rowCount` supplies `min`, `max` or both as inclusive,
  nonnegative bounds, with `min <= max`. Count nonempty Data rows,
  excluding the header and detail rows. An empty table satisfies
  uniqueness and sequence rules. A positive minimum can require data.

## Workspace rules

A [rules file](SCHEMA.md#schema-files) contains one or more
`uniqueAcross` rules and has no workbook or output of its own.
Rule file names must be unique throughout the workspace ignoring case.
[Resource.rules.xml](../../examples/GameConfig/Resource.rules.xml)
requires IDs to be unique across four tables.

```xml
<rules name="Resource">
  <uniqueAcross>
    <field ref="Item.id" />
    <field ref="Monster.id" />
    <field ref="Skill.id" />
    <field ref="Stage.id" />
  </uniqueAcross>
</rules>
```

Each entry must name a distinct primary key or a top-level field marked
`unique="true"`. Use fields of one type across at least two tables.
Full validation compares each populated value against the first occurrence
in XML field order and physical row order. For a single-workbook write,
peer values come first so a new conflict points to the edited workbook.

Inspect table rules with `schema show Stage` and workspace rules with
`schema rules`. Keep the original zero-based `index` and `digest` for a
[rule update or drop](SCHEMA-EDITS.md).

## Collecting errors

`validate` and `text validate` stop at the first failure by default.
`--all-errors` collects independent failures. A positive `--max-errors N`
requires that flag and limits the entire command, including schema errors.

1. [Workspace loading](../../src/AgentTable.Application/Workspace.cs)
   checks settings before collecting declaration errors. An unreadable
   configuration can stop the run. Full discovery processes shared types,
   tables and rules in phases, with ordinal path order inside each file
   group. Binding errors precede workbook checks.
2. Check readable workbooks for valid schemas. A structural error skips
   the affected file. Read Data rows in physical order and fields in XML
   order, then [detail worksheets](../../src/AgentTable.IO/DetailRows.cs)
   and table rules. Detail cells retain physical locations even when
   positions reorder their logical values.
3. Valid members of a rejected row can still contribute to independent
   checks. Skip a [sequence](../../src/AgentTable.Core/Constraints.cs) if
   an invalid sequence or grouping input could create a false gap.
4. [Resolve references](../../src/AgentTable.Core/Relations.cs) against
   the completed key indexes, then evaluate workspace rules. An invalid
   target index suppresses dependent missing-key errors.

## Diagnostics

| Codes | Check |
| --- | --- |
| `XML`, `CONSTRAINT`, `INVALID_INDEX`, `DUPLICATE_RULES` | Declaration, constraint applicability, key or rules file name |
| `REQUIRED`, `TYPE_MISMATCH`, `ENUM_VALUE`, `RANGE`, `LENGTH` | Presence, literal and bounds |
| `PATTERN`, `PATTERN_TIMEOUT` | String mismatch or match timeout |
| `ARRAY_LENGTH`, `ARRAY_GAP`, `DUPLICATE_POSITION`, `ORPHAN` | Array size, ordering and owner links |
| `DUPLICATE`, `DUPLICATE_ITEMS`, `DUPLICATE_COMBINATION`, `DUPLICATE_ACROSS` | Repeated key or column value, array key, table tuple or workspace value |
| `SEQUENCE`, `ROW_COUNT` | Sequence value or table size |
| `REF_TABLE`, `REF_FIELD`, `REF_TYPE` | Unknown table, invalid target field or type mismatch |
| `REF_MISSING`, `REF_IN_USE`, `SOURCE_LENGTH` | Missing key, incoming reference preventing removal or source text over the bound |

For a detail error, `field` can be `drops[].item_id` while `location`
names the actual cell on `drops`. [Cell repairs](ROWS.md) require a
diagnostic for that workbook with a specific cell and non-null `actual`.
See the [CLI result contract](CLI.md) for output and exit codes, and
[validation tests](../../tests/AgentTable.Tests/ValidationTests.cs)
for ordering and limits.
