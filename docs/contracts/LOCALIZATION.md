# Reference displays and localization

Stage 42 drops item `1002`. A query can show its English and Chinese
names while the workbook and exported row keep the item ID. A language
bundle includes the item's name only if a visible field uses its text key
or the source marks that key for direct use.

| Question | Contract |
| --- | --- |
| Where does a label come from? | [Schema binding](#schema-binding) and [reference queries](#reference-queries) |
| Which text did a translator review? | [Translation lifecycle](#translation-lifecycle) and [confirmation](#authoring-and-confirmation) |
| Why can a draft pass validation but block a build? | [Coverage checks](#text-commands) and [language bundles](#language-bundles) |

## Schema binding

An ordinary table can name one required top-level string field with
`display`. It contains literal text or a [reference](VALIDATION.md#references)
to the source catalog key. Resolution stops there. There is no inferred
display field. Declaring a display leaves signatures, stored keys and export
visibility unchanged.

In GameConfig, [Monster](../../examples/GameConfig/Encounters/Monster.table.xml)
and [Skill](../../examples/GameConfig/Encounters/Skill.table.xml) display
literal names. [Item](../../examples/GameConfig/Items/Item.table.xml)
displays `name_key` and has a separate optional `description_key`.
Item 1003 leaves its description blank.

Each catalog owns one XML and XLSX pair, with `index="key"` and a unique
`locale`. Ordinary tables omit `kind` and `locale`. Table names and field
numbers are project choices. [CatalogSchema](../../src/AgentTable.Core/CatalogSchema.cs)
fixes the role names and types.

| Catalog | Required shape |
| --- | --- |
| [Source](../../examples/GameConfig/Text/Language.table.xml) | At most one `kind="localizationSource"`. Set `display="source"`. Require literal strings `key` and `source`. The table can also declare optional `context` (string) and `standalone` (bool). |
| [Translation](../../examples/GameConfig/Text/LanguageZhHans.table.xml) | One `kind="localizationTranslation"` per additional locale. Omit `display`. Require strings `key` and `text`. Bind `key` to the exact source key, here `ref="Language.key"`. Declare both `source_revision` and `confirmation` as optional strings. |

- Allow extra optional scalar metadata. Reject defaults, structured
  fields, local types and additional references. Only `standalone` accepts
  a target filter. Evidence fields accept no value constraints. No field
  can reference a translation table.
- Keys are case-sensitive. Keys, source text and translations must contain
  a non-whitespace character. Match locale tags exactly against
  `[a-z]{2,3}(-[A-Z][a-z]{3})?(-([A-Z]{2}|[0-9]{3}))?`. There is no
  parent-language fallback.

### Content constraints

Only ordinary references to the source key accept `sourceMaxLength`.
For example, `Item.name_key` limits the **source template** to 64 UTF-16
code units before substitution. The permitted bound is 1–32767. Other
string constraints on the reference apply to the key itself. Put
translation limits on `text`.

Full validation checks every populated use, including defaults, hidden
fields, shared members and both array layouts. Skip absent optionals.
Source edits recheck incoming uses against the final candidate.
`validate --table` checks only outgoing bounds for the chosen table.

### Schema edits

Use `--source-max-length` on a field command or remove the bound with
`--unset sourceMaxLength`. A [schema batch](SCHEMA-EDITS.md#json-batch) can set or
unset `display` with `table.update` using the final field name.
`schema refs` tracks display bindings. Renames rewrite them and a drop
requires removing or replacing the binding. Catalog roles, locales and
keys are fixed. A rename cannot repurpose a role field.

Preview checks target projections and reserved names independently of
translation progress. An export delta reports `localizedKey` even when
the string keeps its wire type. When [migrating literals](../../tests/AgentTable.Tests/LocalizationMigrationTests.cs),
review an explicit mapping on an isolated copy, preserve field numbers
and physical blanks, then compare the resolved text with every original
value. Separate row and schema batches have no shared rollback.

## Reference queries

Run from the checkout root with the [temporary workspace](../../DEVELOPMENT.md#temporary-workspace).

```powershell
$paths = 'next_id,enemy_ids[0],rewards[0].item_id,drops[0].item_id'
dotnet $cli -w $work --json row get Stage --key 42 --resolve --locale zh-Hans --select $paths
dotnet $cli -w $work --json row refs Language --key item.medium_potion.name
```

[Stage](../../examples/GameConfig/Stages/Stage.table.xml) 42 illustrates
three kinds of lookup in one row.

| Selected path | Stored value | Display |
| --- | --- | --- |
| `next_id` | 43 | Stage 43's `name_key` resolves to the source text `Cinder Den`. |
| `enemy_ids[0]` | 101 | Monster 101 has the literal name `Echo Bat`. |
| `rewards[0].item_id` and `drops[0].item_id` | 1002 | Both a column slot and a detail row lead to `Item.name_key`, then `item.medium_potion.name`. |

On `row get` and `row list`, `--resolve` returns `values` and a separate
`resolved` map keyed by selected logical leaf paths, including present
descendants. Omit absent values and references without a display. Missing
referenced rows fail with `REF_MISSING`. [Projection and source locations](ROWS.md#row-queries)
still work. Filters and counts use stored values.

Each display includes `table` and a typed `key`. Literal displays add
`display`. Localized displays add `textKey`, `sourceLocale`, `source` and
`translations`. A direct source reference has `key` equal to `textKey`.
Show the source once. The translation map defaults to empty. Repeat
`--locale` for distinct tags, including disabled locales. Each requested
translation includes `status` and stored `text`, with null text for
`Missing`. On these two commands `--locale` and `--if-view-match` require
`--resolve`.

`row refs` returns direct incoming uses in discovery order, then physical
sheet, row and column order. Each use records owner table and key, logical
path, file, location, default flag and kind (`business` or `translation`).
Detail links determine owner and position. The query above finds
`Item.xlsx` at `Data!B3` and `LanguageZhHans.xlsx` at `Data!A4`. Stage
stores the item ID, so it has no direct use of this text key. Bound XML
defaults appear separately in `defaults`. Check external callers separately.

### Read consistency

Pass `viewRevision` to `--if-view-match` on resolved get/list, row refs
and text list/status. Resolved reads return both workbook and view
revisions once per result or page. For a conditional single-workbook
write use [`revision`](README.md#which-revision-applies) with `--if-match`.

[ReadView](../../src/AgentTable.Application/ReadView.cs) covers
the workspace, normalized query, requested locales, YAML policy, base
revision when present and relevant declarations, rules and workbook bytes.
A stale view fails with `CONFLICT` even when `revision` still matches.
`row refs` and `text list` support the same paging as `row list`. Changing
offset and limit leaves the view valid.

Determine dependencies before paging. Include selected display paths,
candidate incoming tables even with zero matches, or requested catalogs
as applicable. Unfiltered status includes locale discovery. Open each
required workbook once per query.

### Spreadsheet review

```powershell
dotnet $cli -w $work --json xlsx preview Stage --locale zh-Hans --out "$sandbox/review"
```

This creates `Stage.zh-Hans.preview.xlsx` outside the workspace and
configured outputs. Use an unoccupied destination without links. The
[review copy](../../src/AgentTable.IO/WorkbookReview.cs) preserves row
numbers, detail links and literals, including strings beginning with `=`.
Add adjacent display text or source, requested text and status. Reject
column overflow. Return the path, row counts by sheet and view revision.
The copy has no signatures or companion XML.

## Translation lifecycle

Templates accept named parameters such as `{item}` matching
`{[a-z][a-z0-9_]*}`. Doubled braces `{{` and `}}` are literal. Report
other brace syntax at the first zero-based UTF-16 offset. Require the
same case-sensitive set of names in the translation. Repetition and
reordering are valid. Consumers perform substitution.

[Translation review](../../src/AgentTable.Core/Translation.cs) computes
the source revision and confirmation as follows.

```text
sourceRevision = digest("agent-table.source.v1", sourceLocale, key, source, context)
confirmation   = digest("agent-table.confirm.v1", locale, key, sourceRevision, text)
```

Encode each part as UTF-8 without a BOM and prefix it with its unsigned
32-bit big-endian byte count. Hash the concatenation with SHA-256 and
encode as 64 lowercase hex characters. Preserve whitespace, line endings
and Unicode spelling. Use an empty string for absent context and the hex
string for `sourceRevision`. The literal prefixes are part of the format.
Changing them invalidates existing confirmations. See the
[digest vectors](../../tests/AgentTable.Tests/LocalizationTests.cs).

On read, choose the first matching state and report every applicable
reason. Compare `source_revision` with the current source. Verify
`confirmation` against the **stored** revision and current translation,
so a source edit alone does not imply a translation edit. Skip this
comparison if `source_revision` is absent.

| State | Condition in priority order |
| --- | --- |
| `Missing` | No translation row exists for the key. |
| `Invalid` | The translated template has invalid syntax or a different parameter set. |
| `Changed` | The recorded source revision exists and differs from the current one. |
| `Unconfirmed` | Either evidence cell is blank or the confirmation differs. |
| `Current` | The template and both evidence values agree. |

Full `validate`, schema edits and restore allow drafts. Duplicate or
orphan keys, blank required text, malformed evidence and invalid source
templates are structural failures. They block generation even for an
unselected language. Queries, validation and generation leave evidence
unchanged.

## Text commands

Text commands require a source. Locale selectors here name translations.
Status and list report drafts as successful data. `text validate` checks
the complete workspace first, then requires `Current` for the chosen
coverage. Select one scope. Success returns counts by locale.
Use `--all-errors` with an optional positive `--max-errors N`.

| Command | Scope and result |
| --- | --- |
| `text status [--locale <tag>]` | Source locale and row count, enabled flag and five state counts for one or all translation locales. |
| `text list --locale <tag>` | In source order, return key, source, context, current and recorded source revisions, text, status, reasons and locations. Filter by distinct comma-separated states with `--status` before paging. The page also supplies the translation workbook revision. |
| `text validate --locale <tag>` | Every source key for one translation, even if disabled. |
| `text validate --enabled` | Every source key for all enabled translations, even unused keys. |
| `text validate --target <name>` | Only the target's required keys and locales. Use bare `text validate` for the unnamed export. |

### Authoring and confirmation

Create source keys with [row edits](ROWS.md#row-edits). Before deleting a key, check
external users, remove or redirect references and defaults, then delete
its translation rows. Manual translation edits retain the previous
evidence. Ordinary assignments, clears, fills and conversions cannot set
evidence. A [repair](ROWS.md#cell-repairs) can blank a malformed evidence
cell for later review.

```powershell
dotnet $cli -w $work --json text status
dotnet $cli -w $work --json text list --locale zh-Hans
dotnet $cli -w $work --json text validate --target client --all-errors
dotnet $cli -w $work --json text apply --locale zh-Hans --file ./examples/translation-changes.json --dry-run
```

The [example batch](../../examples/translation-changes.json) updates
`ui.reward.received`, reversing the order of `{item}` and `{count}`.
`text apply` reads one UTF-8 JSON batch via `--file` or `--stdin`.
Each entry in `operations` supplies `op`, a distinct `key` and the reviewed
`sourceRevision` from `text list`. All values are strings. Reject unknown
members and nulls.

| Operation | Additional members and checks |
| --- | --- |
| `add` | Supply `text` for an absent row. |
| `update` | Match the exact previous text with `expect` and supply new `text`. |
| `confirm` | Match `expect` and keep that text unchanged. |

`--dry-run` verifies the full candidate in memory and returns `revision`,
before/after `changes`, `impact` counts and a null `backup`. To publish,
repeat the identical payload with `--if-match <revision>`. The revision
covers inputs and excludes the payload. A mismatch in source revision,
row existence or expected text rejects the batch with `CONFLICT`. Read
and review the changed entries again.

Write text and both evidence values together. Each edited row must
become `Current`. Unrelated drafts can remain. Recheck dependencies and
locks before [replacing one workbook with one backup](WORKBOOKS.md#workbook-replacement).
A rejected batch leaves source files unchanged.

## Publication settings

Omit localization settings without a source. With a source, every named
target needs a mode in [workspace settings](EXPORTS.md#workspace-settings).
The unnamed export uses `all`. The source locale is implicit. Every
`localization.locales.<tag>` must name a declared translation and set
`enabled` to exactly `true` or `false`. Unlisted translations remain
available for review and disabled for publication. `schema validate`
checks bindings and collisions without opening workbooks.

| Mode | Publication |
| --- | --- |
| `all` | Source followed by enabled translations in ordinal locale order. |
| `source` | Source only. |
| `none` | No language files. Reject visible localized fields or a visible `standalone` declaration, even in an empty table. |

With named targets, the `standalone` field must declare its targets
explicitly. Otherwise omit its `target`. Set `standalone=true` for a key
used directly by code. False or absent leaves referenced keys intact.

## Language bundles

[LanguageExports](../../src/AgentTable.Application/LanguageExports.cs)
selects keys independently for each target.

1. Apply [visibility](EXPORTS.md#target-visibility) to ordinary tables,
   preserving their keys and field numbers. Exclude both catalog roles
   from ordinary output.
2. Collect distinct source keys from visible, populated direct references,
   including applied defaults, shared members and both array layouts.
   Add visible `standalone=true` keys. Exclude unused defaults, absent
   values, hidden fields, translation references and display lookups.
3. Filter source rows by this set. Keep source order across all languages,
   even if a translation sheet uses another order. An empty set gives
   `rows: []`. Check every selected target before staging. One unfinished
   required translation blocks a combined build. An unused draft can
   fail `text validate --enabled` while the target still builds.

With [GameConfig](../../examples/GameConfig/agent-table.yaml), the client
receives nine keys in English and Simplified Chinese. Five cover items,
three cover stages and `ui.reward.received` comes from `standalone`.
The server receives only the three English stage names. Its item IDs
create no language dependency because the item text fields are client-only.

Each participating target emits one `Localization.proto` using the
workspace package and file options. `LocalizedText` has optional strings
`key = 1` and `text = 2`. `LocalizationBundle` has optional string
`locale = 1` and repeated `LocalizedText rows = 2`. Keep literal templates
and omit authoring metadata.

Emit one ProtoJSON file per locale with the exact `locale` and `rows`
of `key` and `text`. Capitalize the first letter and remove hyphens in the
filename only, as in `LocalizationZhHans.json` for `zh-Hans`. Check names
and symbols ignoring case, including `Localization`, `LocalizedText`,
`LocalizationBundle` and `LocalizationReflection`.

Append one result per bundle after each target's tables with
`table="Localization"`, `target`, `locale`, shared `proto` path, individual
`json` path, `rows` count and empty `sharedProtocols`. Compile the protocol
once and keep every JSON file. [Manifests](EXPORTS.md#output-ownership)
retire unchanged obsolete bundles and the last unused protocol.

## Diagnostics

| Code | Location |
| --- | --- |
| `DISPLAY`, `LOCALIZATION_SCHEMA`, `LOCALE`, `LOCALIZATION_TARGET` | Invalid declaration, binding or policy. |
| `SOURCE_LENGTH`, `SOURCE_TEMPLATE` | Referring cell with key, source address, bound and measured length, or the malformed source cell. |
| `TRANSLATION_EVIDENCE` | Malformed evidence cell or prohibited operation. |
| `TRANSLATION_MISSING` | Source key cell and expected translation table. |
| `TRANSLATION_INVALID`, `TRANSLATION_CHANGED`, `TRANSLATION_UNCONFIRMED` | Translation text cell with all applicable reasons. |

Report structural errors before coverage failures. Order coverage by
target, locale and source row. See [verification](../../TESTING.md) for
regression and consumer checks and the [benchmarks](../../tests/AgentTable.Benchmarks/README.md)
for workbook open counts.
