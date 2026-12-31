# Following a change through GameConfig

These cases use the initial [GameConfig](../../examples/GameConfig) files.
Start each case from a fresh [temporary workspace](../../DEVELOPMENT.md#temporary-workspace).
The observations below describe expected behavior. The
[verification scenarios](../../TESTING.md#checks-by-change) exercise it.

## Which counts would change?

Suppose the default quantity of an [ItemStack](../../examples/GameConfig/Types/ItemStack.struct.xml)
changes from 1 to 2. Three values in [Stage](../../examples/GameConfig/Stages/Stage.table.xml)
42 currently read as 1. Which ones would follow the new default?

```powershell
dotnet $cli -w $work --json row get Stage --key 42 --with-source --select 'cost.count,rewards[1].count,drops[0].count'
```

| Path | Evidence in the result | With the new default |
| --- | --- | --- |
| `cost.count` | Listed in `defaulted` | Entry cost rises to 2. |
| `rewards[1].count` | Listed in `defaulted` | The second guaranteed reward rises to 2. |
| `drops[0].count` | Present in `values` only | The first drop stays at its explicit 1. |

A third reward slot exists in the layout. Its cells are all blank, so
there is no third reward to inherit the change. The
[workbook layout](../contracts/WORKBOOKS.md#array-worksheets) explains how
to find the first drop even if someone sorts the detail sheet.

## Can item 1003 be removed?

A proposed deletion has two consumers in the workspace. Find them before
deciding how to change the data.

```powershell
dotnet $cli -w $work --json row refs Item --key 1003
dotnet $cli -w $work --json row delete Item --key 1003 --dry-run
```

The first command finds Stage 43's first reward at `Data!T3` and Stage 44's
entry cost at `Data!N4` in `Stage.xlsx`. The preview **should fail** with
`REF_IN_USE` and exit code 3. It identifies the first use and leaves both
workbooks unchanged. Choosing a replacement reward and a new entry cost
requires two domain decisions. A cascade would make those choices silently.

[Reverse references](../contracts/LOCALIZATION.md#reference-queries) can
identify declared uses and XML defaults. Check external game code separately.

## How far does a rename travel?

The [sample schema batch](../../examples/schema-changes.json) renames
`ItemStack.count` to `quantity` and widens it to `long`. It also adds a
member, an enum symbol and a table rule. Follow the
[shared change preview](../contracts/SCHEMA-EDITS.md#preview-a-shared-change)
to inspect the whole plan.

| Boundary | What to check |
| --- | --- |
| XML | Both edits address the original member `count`. The resulting `quantity` retains number 2. |
| Workbooks | Six column bindings use the member. Monster has one. Stage has its cost, three reward slots and one detail column for all drops. A fill reaches only present elements. |
| Output | Regeneration changes the member name and the numeric representation. For the first reward in Stage 42, `"count": 2` becomes `"quantity": "2"`. |
| Consumer | Recompile each target separately. Check the field number, the new `int64` type and the values across both layouts. |

If a source changes during review, the old plan can no longer publish.
Review a fresh preview. After publication a [group restore](../contracts/SCHEMA-EDITS.md#publication-and-recovery)
can put the original files back. Regenerate separately to bring the
consumer outputs back into agreement.

## Which words ship with a stage?

Both the first reward and the first drop in Stage 42 point to item 1002.
A [resolved query](../contracts/LOCALIZATION.md#reference-queries) can follow
its display to `item.medium_potion.name`. Both stored values remain integers.

The [client and server](../../examples/GameConfig/agent-table.yaml) each
receive the item ID. Only the client receives the item's name key. The
client also needs the standalone `ui.reward.received` template because
the UI uses it directly. The [translation batch](../../examples/translation-changes.json)
reorders its parameters while preserving both names.

An unconfirmed translation of that template blocks a client build. The
server needs only the English stage names, so its own build can proceed
if the sources are structurally sound. Selecting both targets together
checks both before publishing either. See [language bundles](../contracts/LOCALIZATION.md#language-bundles)
and the [independent consumer](../../TESTING.md#independent-consumer).
