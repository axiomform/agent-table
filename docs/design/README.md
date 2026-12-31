# Designing AgentTable

A table edit can affect a spreadsheet, several other tables and multiple
applications. The decisions below explain which changes should travel
together. [Walkthroughs](FLOWS.md) show the consequences in GameConfig.
Use the [contracts](../contracts/README.md) for exact syntax and the
[architecture](../../ARCHITECTURE.md) for the implementing components.

## What identifies a field?

A designer can move a column without changing its meaning. A developer can
rename a field without giving it a new protocol number. A consumer reading
JSON, however, sees a different property after that rename.

XML gives each declaration a stable number within its owner. A workbook
records its last confirmed [column bindings](../contracts/WORKBOOKS.md#signatures)
so that a change under an existing header is detectable. Keeping a deleted
name and number reserved together prevents a later field from silently
taking over an old identity. A possible rename still requires an explicit
mapping. See [renaming a shared member](FLOWS.md#how-far-does-a-rename-travel).

## Why preserve a blank?

A blank can mean “use the current default”, “this optional value is absent”
or “there is no array element here”. Writing the effective value into every
blank would freeze a past default and could create new elements. The
[declaration](../contracts/SCHEMA.md#field-presence) and the
[physical layout](../contracts/WORKBOOKS.md) settle which reading applies.
A query can expose that distinction before an edit.

## Which changes belong together?

| Starting point | Unit of change | Reason |
| --- | --- | --- |
| Several values in one table | [One row batch](../contracts/ROWS.md#row-edits) | A swap can satisfy a uniqueness constraint only in the final state. The owner and its detail rows must stay together. |
| The original declarations are available | [One schema plan](../contracts/SCHEMA-EDITS.md) | A shared member or bound reference can move in several places. Check every resulting table together before publishing. |
| XML already describes the desired layout | [One workbook migration](../contracts/MIGRATIONS.md) | The workbook still holds the earlier layout. A diff shows discrepancies but cannot establish which data to move or remove. |
| A source phrase or translation changed | [Review each affected translation](../contracts/LOCALIZATION.md#translation-lifecycle) | A linguistically valid draft can still describe the previous wording or context. |

An edit can become stale while someone reviews it. The
[revision tokens](../contracts/README.md#which-revision-applies) distinguish
a repeatable read, the inputs to a single write and a complete schema plan.
A rejected preview leaves the source available for another attempt.

## Why check data that a target omits?

A client and a server share the same source. A hidden reference can still
point to a missing row. Accepting that error during a client build would
give different answers about source validity depending on the destination.
[Full validation](../contracts/VALIDATION.md#validation-scope) establishes
one set of valid business rows.

Publication then asks a narrower question. Which fields and languages does
this application consume? A target can omit a server-only weight or ship
just the source language. An unused translation can remain a draft. See
[the two exports of one stage](FLOWS.md#which-words-ship-with-a-stage).

## What can be rebuilt?

Original cells may be impossible to reconstruct from exported values.
Source replacement therefore preserves previous bytes and supports
[recovery of grouped edits](../contracts/SCHEMA-EDITS.md#publication-and-recovery).
Generated files can be rebuilt from validated inputs. The
[manifest](../contracts/EXPORTS.md#output-ownership) records which outputs the
tool can safely retire, so regeneration can coexist with unrelated files.
