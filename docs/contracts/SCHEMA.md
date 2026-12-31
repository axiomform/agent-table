# XML schemas and values

In [Stage](../../examples/GameConfig/Stages/Stage.table.xml), `cost`,
`rewards` and `drops` all use the same [ItemStack](../../examples/GameConfig/Types/ItemStack.struct.xml)
definition. A cost is one stack, rewards occupy columns and drops occupy
rows on a separate sheet. A change to `ItemStack.count`
affects all three uses and [Monster.reward](../../examples/GameConfig/Encounters/Monster.table.xml).
Inspect the affected declarations and columns before a
[schema edit](SCHEMA-EDITS.md). From the checkout root, use the
[temporary workspace](../../DEVELOPMENT.md#temporary-workspace).

```powershell
dotnet $cli -w $work --json schema show Stage
dotnet $cli -w $work --json schema types
dotnet $cli -w $work --json schema refs ItemStack --field count
```

The last command reports six uses. Five are on `Data` across two
workbooks. The sixth, `drops[].count`, covers every row of the
`drops` sheet in Stage.

## Schema files

[Workspace discovery](../../src/AgentTable.Application/Workspace.cs) walks
the existing workspace directory recursively and orders paths by ordinal
comparison. It skips `.git`, `.agent-table` and `Generated` directories
regardless of case, reparse points and files beginning with `~$`.
The root element and its `name` must match the file exactly, including case.

| File | Root | Scope |
| --- | --- | --- |
| `Name.table.xml` | `<table name="Name" index="id">` | One table paired with `Name.xlsx` in the same directory |
| `Name.struct.xml` | `<struct name="Name">` | Shared fields |
| `Name.enum.xml` | `<enum name="Name">` | Shared symbols |
| `Name.rules.xml` | `<rules name="Name">` | [Workspace rules](VALIDATION.md#workspace-rules) |

Only table XML introduces a table. Moving the pair together within the
workspace preserves its protocol name. Schema inspection works before
workbook creation. Full validation and generation require at least one
table and a workbook for each. The optional root
[`agent-table.yaml`](EXPORTS.md) configures exports independently of discovery.

In [Level](../../examples/GameConfig/Progression/Level.table.xml), field
3 remains reserved after the deletion of `legacy_rate`.

```xml
<table name="Level" index="level" comment="Level progression">
  <field no="1" name="level" type="uint" min="1" comment="Level" />
  <field no="2" name="total_exp" type="ulong" comment="Total experience required to reach this level" />
  <reserved no="3" name="legacy_rate" />
  <field no="4" name="bonus_rate" type="float" min="0" default="1" comment="Bonus multiplier" />
  <field no="5" name="coefficient" type="double" default="1" comment="Growth coefficient" />
</table>
```

[SchemaXml](../../src/AgentTable.IO/SchemaXml.cs) accepts XML comments
and whitespace between declarations. DTDs, non-whitespace element text,
unknown elements or attributes and children inside a `field` are invalid.
Tables, structs, enums, fields and enum values accept a `comment` attribute.
Only tables and fields accept [`target`](EXPORTS.md#target-visibility).
See [catalog and display binding](LOCALIZATION.md#schema-binding) for
the table attributes `kind`, `locale` and `display`.

## Names and numbers

[Name checks](../../src/AgentTable.Core/Model.cs) apply to the whole name.
Use at most 100 ASCII characters for each table, type, field or enum symbol.

| Name | Pattern | Uniqueness |
| --- | --- | --- |
| Table, struct or enum | `[A-Z][A-Za-z0-9]*` | Tables throughout the workspace, types within their scope, ignoring case |
| Field | `[a-z][a-z0-9]*(_[a-z][a-z0-9]*)*` | Within its table or struct |
| Enum value | `[A-Z][A-Z0-9]*(_[A-Z][A-Z0-9]*)*` | Within its enum |

Table and type names exclude Windows device names `CON`, `PRN`, `AUX`,
`NUL`, `COM1`–`COM9` and `LPT1`–`LPT9`, ignoring case.

Each table or struct needs at least one `field` with `no`, `name` and
`type`. [Field numbers](https://protobuf.dev/programming-guides/proto3/)
range from 1 to 536870911, excluding 19000–19999.
Declaration order determines the initial column order and protocol field
order. A rename preserves the number, even when the field moves.

Within each table, struct or enum, names and numbers are independently
unique across active and reserved declarations. Keep a deleted member's
original pair in one `<reserved no="3" name="legacy_rate" />`. The
[generated protocol](EXPORTS.md#generated-files) reserves the name and
number separately. Current XML and [workbook signatures](WORKBOOKS.md)
are the available evidence. There is no permanent history of discarded
reservations.

## Types and scopes

A field names a [scalar](#scalar-values), a struct or an enum, optionally
followed by `[]`. Use exact spelling. The reader registers names before
binding fields, so forward references work. It rejects recursive types
and direct multidimensional arrays such as `int[][]`.

- A shared definition can use only scalars and shared types as field
  types or array elements. Full schema checks resolve unused definitions.
  For each table `Name`, shared types must avoid `Name`, `NameRow`,
  `NameTable` and `NameReflection`.
- Local `struct` and `enum` declarations are direct children of a table.
  The table and its local structs can use both local and shared types.
  A local type cannot shadow a shared type. For example, only Stage can
  use its `Info` struct and `StageKind` enum.
- A singular struct is always assembled. Declare defaults and scalar
  constraints on its members. A struct has its own field number space.
- An enum contains `value` elements with explicit `no` and `name` plus any
  reservations. Numbers range from 0 to 2147483647. The first value must
  be zero. Cells, defaults and CLI values use exact declared symbols such
  as `RARE` in [Rarity](../../examples/GameConfig/Types/Rarity.enum.xml).
  Numeric literals and undeclared symbols fail with `ENUM_VALUE`.

## Scalar values

The [scalar parser](../../src/AgentTable.Core/Scalars.cs) uses invariant
culture. Numbers accept a leading sign and no surrounding whitespace
or grouping separators. Integers reject decimals and exponents.
Floating-point values accept a decimal point and exponent and must be finite.

| XML | proto3 | ProtoJSON | Input |
| --- | --- | --- | --- |
| `bool` | `bool` | Boolean | `true` or `false`, case-insensitive |
| `int` | `int32` | Number | Signed 32-bit integer |
| `uint` | `uint32` | Number | Unsigned 32-bit integer |
| `long` | `int64` | Decimal string | Signed 64-bit integer |
| `ulong` | `uint64` | Decimal string | Unsigned 64-bit integer |
| `float` | `float` | Number | Single precision |
| `double` | `double` | Number | Double precision |
| `string` | `string` | String | Literal text, preserving spaces and leading zeros |

Use inclusive `min` and `max` for numeric values. Strings support
`minLength` and `maxLength` measured in .NET UTF-16 code units, with a
cell limit of 32,767. A `pattern` must match the full string. Matching
uses the .NET culture-invariant, nonbacktracking engine, case-sensitive
by default, with a 250 ms timeout per match. The reader rejects malformed
or unsupported patterns, inverted ranges and invalid defaults.

[Excel retains only 15 digits of numeric precision](https://support.microsoft.com/en-us/excel/keeping-leading-zeros-and-large-numbers).
AgentTable writes `long`, `ulong` and `double` as text. Numeric cells
for 64-bit integers fail with `PRECISION` at an absolute value of 10¹⁵
or greater. Re-enter the original literal as text. Changing the cell
format cannot recover rounded digits.

## Field presence

The table's `index` names one top-level, required integer or string field
with no default. Its values must be unique and a string key must contain
a non-whitespace character. Every target that includes the table needs
its key. [Additional uniqueness checks](VALIDATION.md#uniqueness) leave
this addressing rule unchanged.

Every scalar or enum, including a struct member, defaults to
`presence="required"`. A blank cell and empty text have the same effect.
Whitespace, zero and false are present. Invalid input always fails, even
if a default exists.

| Declaration | Blank cell | Effective row |
| --- | --- | --- |
| Required, no default | `REQUIRED`, including for enums with a zero symbol | Invalid |
| Required with `default` | Parse and validate the default | Include its value, even for `default=""` on a string |
| `presence="optional"` | Skip value checks | Omit the member |

Optional fields cannot have defaults. Structs and arrays accept neither
`presence` nor `default`. Every physical column still needs its header.
There is no null literal. [Row projections](ROWS.md) can report an absent
path as JSON null.

Defaults leave physical cells blank. See [which counts would change](../design/FLOWS.md#which-counts-would-change)
for a comparison with an explicit value on the same row.

## Arrays

Use `minItems` (default 0) and a positive `maxItems` to constrain each
owner's element count. Equal bounds specify a fixed length. A missing
array reads as `[]` when the minimum permits it. Null elements and empty
string elements are unsupported.

| Layout | Declaration | How an element exists |
| --- | --- | --- |
| `columns` (default) | Requires `maxItems`. Also allowed inside structs. | At least one physical cell in the slot is populated, before defaults. Empty slots must form a suffix. |
| `sheet` | Top-level arrays only. `maxItems` is optional. | A detail row supplies the owner and zero-based position. A struct can have all member cells blank if its members allow that. |

The [layout compiler](../../src/AgentTable.Core/Layout.cs) allows up to
16 nested steps and 16,384 columns per expanded worksheet. A detail sheet
reserves two columns for links and has at most 1,048,575 rows of elements
across all owners. See [workbook layout](WORKBOOKS.md) for header names,
positions and link checks.

Numeric and string constraints apply to individual scalar elements.
Use [array uniqueness](VALIDATION.md#uniqueness) for comparisons within
an owner and [references](VALIDATION.md#references) for lookups by key.
