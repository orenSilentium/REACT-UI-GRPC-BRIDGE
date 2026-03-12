namespace SystemOrder.SourceModel.Dtos;

public sealed class SystemOrderSchema
{
    public string SourcePath { get; init; } = string.Empty;

    public string? Namespace { get; init; }

    public IReadOnlyList<TypeSchema> Types { get; init; } = Array.Empty<TypeSchema>();
}

public sealed class TypeSchema
{
    public string Name { get; init; } = string.Empty;

    public string Kind { get; init; } = "class";

    public IReadOnlyList<TypeReferenceSchema> BaseTypes { get; init; } = Array.Empty<TypeReferenceSchema>();

    public IReadOnlyList<AttributeSchema> Attributes { get; init; } = Array.Empty<AttributeSchema>();

    public IReadOnlyList<MemberSchema> Members { get; init; } = Array.Empty<MemberSchema>();
}

public sealed class MemberSchema
{
    public string Name { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;

    public TypeReferenceSchema Type { get; init; } = new();

    public string? DefaultValue { get; init; }

    public bool IsComputed { get; init; }

    public string? Summary { get; init; }

    public IReadOnlyList<string> Accessors { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AttributeSchema> Attributes { get; init; } = Array.Empty<AttributeSchema>();

    public bool IsObservablePropertyField { get; init; }
}

public sealed class TypeReferenceSchema
{
    public string Name { get; init; } = string.Empty;

    public string Resolution { get; init; } = string.Empty;

    public string? FullyQualifiedName { get; init; }
}

public sealed class AttributeSchema
{
    public string Name { get; init; } = string.Empty;

    public bool IsUnresolved { get; init; }

    public IReadOnlyList<string> Arguments { get; init; } = Array.Empty<string>();
}
