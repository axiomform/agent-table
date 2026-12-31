# AgentTable.Generator development guidelines

## Protocol and data

- Consume validated tables from `ExportBatch`. Keep source discovery and workbook access outside this project. Use one [target projection](../../docs/contracts/EXPORTS.md#target-visibility) for protocols, imports and ProtoJSON. Use the global package for all generated types.
- Render `.proto` files with the [embedded Scriban template](Templates/Table.proto.sbn). Treat schema comments and cell contents as literal data. Keep ProtoJSON serialization separate.
- Preserve field numbers, reservations, XML field order and workbook row order. Keep scalar fields optional so zero, false and empty strings retain presence.
- Use lowerCamelCase field names and decimal strings for 64-bit integers in ProtoJSON. Follow the [generated file contract](../../docs/contracts/EXPORTS.md#generated-files) for encoding and layout.
- Follow [language bundle generation](../../docs/contracts/LOCALIZATION.md#language-bundles) for target-specific keys and locales. Share one localization protocol across the selected locales of each target.

## Publication and verification

- Produce deterministic UTF-8 without a BOM, use LF line endings and omit timestamps and absolute paths.
- Stage both formats and check the [output manifests](../../docs/contracts/EXPORTS.md#output-ownership) for every selected target before publication. Clean up pending temporary files on failure. Retire only unchanged, previously managed outputs in selected directories. Protect unrelated files and external edits.
- Review [the reference protocol](../../tests/AgentTable.Tests/Fixtures/Example.proto) against the contract independently of template changes. Keep protoc and generated C# in test projects.
- For output changes, check `GeneratorTests` and run `pwsh -File ./scripts/verify.ps1` from the repository root to exercise the [independent consumer](../../TESTING.md#independent-consumer).
