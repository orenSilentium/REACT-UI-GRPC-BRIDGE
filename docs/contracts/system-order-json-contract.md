# SystemOrder Source-to-JSON Contract

This contract defines the canonical JSON emitted by `SystemOrderSourceParser` from C# source such as `Info\SystemOrder.cs`.

## Parser goals

- Parse C# source with Roslyn (`Microsoft.CodeAnalysis.CSharp`).
- Capture type declarations, property-like members, defaults, and relevant attributes.
- Preserve nested object shapes by recording local type references.
- Mark unresolved symbols explicitly (`"resolution": "unresolved"`) instead of guessing.

## Canonical JSON shape

Top-level:

- `sourcePath`: source file path or logical source name.
- `namespace`: namespace parsed from the compilation unit.
- `types[]`: class declarations in source order.

Type entry:

- `name`: class identifier.
- `kind`: currently `"class"`.
- `baseTypes[]`: type references for inherited/base types.
- `attributes[]`: class-level attributes.
- `members[]`: canonical property-like members.

Member entry:

- `name`: property/field name.
- `sourceKind`: `"property"` or `"observableField"`.
- `type`: type reference with `name`, `resolution`, and optional `fullyQualifiedName`.
- `defaultValue`: initializer/expression text when discoverable.
- `isComputed`: `true` for expression-bodied or computed members.
- `summary`: normalized XML `<summary>` content if present.
- `accessors[]`: declared accessors (`get`, `set`, `init`) or generated accessors for observable fields.
- `attributes[]`: member-level attributes.
- `isObservablePropertyField`: `true` when the member originated from an `[ObservableProperty]` field.

Attribute entry:

- `name`: attribute name without the `Attribute` suffix.
- `isUnresolved`: `true` when Roslyn cannot bind the symbol from supplied source/references.
- `arguments[]`: raw attribute argument expressions.

Type resolution values:

- `intrinsic`: built-in primitive CLR/C# types (for example `int`, `bool`, `string`).
- `local`: symbol is declared in the parsed source compilation.
- `external`: symbol resolved from referenced assemblies.
- `unresolved`: symbol could not be resolved from supplied source/references.

## Determinism

`ParseFileToCanonicalJson` and `ParseToCanonicalJson` use stable source-order traversal and fixed JSON serialization options (camelCase + indentation), ensuring deterministic output for identical input text.
