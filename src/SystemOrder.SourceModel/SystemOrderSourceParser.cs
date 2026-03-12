using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SystemOrder.SourceModel.Dtos;

namespace SystemOrder.SourceModel;

public sealed class SystemOrderSourceParser
{
    private const string ParsingAssemblyName = "SystemOrder.SourceModel.Parsing";

    private static readonly Lazy<IReadOnlyList<MetadataReference>> RuntimeReferences = new(BuildRuntimeReferences);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public SystemOrderSchema ParseFromFile(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("Source path is required.", nameof(sourcePath));
        }

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Source file was not found.", sourcePath);
        }

        var sourceText = File.ReadAllText(sourcePath);
        return Parse(sourceText, sourcePath);
    }

    public SystemOrderSchema Parse(string sourceText, string sourcePath = "inline")
    {
        if (sourceText is null)
        {
            throw new ArgumentNullException(nameof(sourceText));
        }

        var syntaxTree = CSharpSyntaxTree.ParseText(
            sourceText,
            new CSharpParseOptions(LanguageVersion.Latest),
            sourcePath);

        var compilation = CSharpCompilation.Create(
            ParsingAssemblyName,
            syntaxTrees: new[] { syntaxTree },
            references: RuntimeReferences.Value,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var semanticModel = compilation.GetSemanticModel(syntaxTree, ignoreAccessibility: true);
        var root = syntaxTree.GetCompilationUnitRoot();

        var declaredTypeNames = root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Select(type => type.Identifier.ValueText)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToHashSet(StringComparer.Ordinal);

        var types = root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Select(type => BuildTypeSchema(type, semanticModel, declaredTypeNames))
            .ToArray();

        var namespaceName = root.Members
            .OfType<BaseNamespaceDeclarationSyntax>()
            .Select(namespaceDeclaration => namespaceDeclaration.Name.ToString())
            .FirstOrDefault();

        return new SystemOrderSchema
        {
            SourcePath = sourcePath,
            Namespace = namespaceName,
            Types = types
        };
    }

    public string ParseFileToCanonicalJson(string sourcePath)
    {
        var schema = ParseFromFile(sourcePath);
        return SerializeToCanonicalJson(schema);
    }

    public string ParseToCanonicalJson(string sourceText, string sourcePath = "inline")
    {
        var schema = Parse(sourceText, sourcePath);
        return SerializeToCanonicalJson(schema);
    }

    public string SerializeToCanonicalJson(SystemOrderSchema schema)
    {
        if (schema is null)
        {
            throw new ArgumentNullException(nameof(schema));
        }

        return JsonSerializer.Serialize(schema, SerializerOptions);
    }

    private static TypeSchema BuildTypeSchema(
        ClassDeclarationSyntax typeDeclaration,
        SemanticModel semanticModel,
        IReadOnlySet<string> declaredTypeNames)
    {
        var members = new List<MemberSchema>();
        foreach (var member in typeDeclaration.Members)
        {
            switch (member)
            {
                case PropertyDeclarationSyntax property:
                    members.Add(BuildPropertyMember(property, semanticModel, declaredTypeNames));
                    break;
                case FieldDeclarationSyntax field when HasObservablePropertyAttribute(field):
                    members.AddRange(BuildObservableFieldMembers(field, semanticModel, declaredTypeNames));
                    break;
            }
        }

        var baseTypes = typeDeclaration.BaseList?.Types
            .Select(baseType => BuildTypeReference(baseType.Type, semanticModel, declaredTypeNames))
            .ToArray() ?? Array.Empty<TypeReferenceSchema>();

        return new TypeSchema
        {
            Name = typeDeclaration.Identifier.ValueText,
            Kind = "class",
            BaseTypes = baseTypes,
            Attributes = ParseAttributes(typeDeclaration.AttributeLists, semanticModel),
            Members = members
        };
    }

    private static MemberSchema BuildPropertyMember(
        PropertyDeclarationSyntax property,
        SemanticModel semanticModel,
        IReadOnlySet<string> declaredTypeNames)
    {
        var accessorKinds = property.AccessorList is null
            ? (property.ExpressionBody is null ? Array.Empty<string>() : new[] { "get" })
            : property.AccessorList.Accessors.Select(accessor => accessor.Keyword.ValueText).ToArray();

        var hasSetter = accessorKinds.Contains("set", StringComparer.Ordinal) ||
                        accessorKinds.Contains("init", StringComparer.Ordinal);

        var defaultValue = property.Initializer?.Value.ToString();
        if (defaultValue is null && property.ExpressionBody is not null)
        {
            defaultValue = property.ExpressionBody.Expression.ToString();
        }

        return new MemberSchema
        {
            Name = property.Identifier.ValueText,
            SourceKind = "property",
            Type = BuildTypeReference(property.Type, semanticModel, declaredTypeNames),
            DefaultValue = NormalizeValue(defaultValue),
            IsComputed = property.ExpressionBody is not null || (!hasSetter && property.Initializer is null),
            Summary = ExtractSummaryText(property),
            Accessors = accessorKinds,
            Attributes = ParseAttributes(property.AttributeLists, semanticModel),
            IsObservablePropertyField = false
        };
    }

    private static IEnumerable<MemberSchema> BuildObservableFieldMembers(
        FieldDeclarationSyntax field,
        SemanticModel semanticModel,
        IReadOnlySet<string> declaredTypeNames)
    {
        foreach (var variable in field.Declaration.Variables)
        {
            yield return new MemberSchema
            {
                Name = variable.Identifier.ValueText,
                SourceKind = "observableField",
                Type = BuildTypeReference(field.Declaration.Type, semanticModel, declaredTypeNames),
                DefaultValue = NormalizeValue(variable.Initializer?.Value.ToString()),
                IsComputed = false,
                Summary = ExtractSummaryText(field),
                Accessors = new[] { "generated:get", "generated:set" },
                Attributes = ParseAttributes(field.AttributeLists, semanticModel),
                IsObservablePropertyField = true
            };
        }
    }

    private static TypeReferenceSchema BuildTypeReference(
        TypeSyntax typeSyntax,
        SemanticModel semanticModel,
        IReadOnlySet<string> declaredTypeNames)
    {
        var symbol = semanticModel.GetTypeInfo(typeSyntax).Type;
        var syntaxName = typeSyntax.ToString();

        if (symbol is null || symbol is IErrorTypeSymbol)
        {
            var fallbackTypeName = ExtractSimpleTypeName(typeSyntax);
            var fallbackResolution = declaredTypeNames.Contains(fallbackTypeName) ? "local" : "unresolved";
            return new TypeReferenceSchema
            {
                Name = syntaxName,
                Resolution = fallbackResolution
            };
        }

        return new TypeReferenceSchema
        {
            Name = syntaxName,
            Resolution = ResolveTypeResolution(symbol, declaredTypeNames),
            FullyQualifiedName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
        };
    }

    private static string ResolveTypeResolution(ITypeSymbol typeSymbol, IReadOnlySet<string> declaredTypeNames)
    {
        if (typeSymbol is IArrayTypeSymbol arrayType)
        {
            return ResolveTypeResolution(arrayType.ElementType, declaredTypeNames);
        }

        if (typeSymbol.SpecialType is not SpecialType.None)
        {
            return "intrinsic";
        }

        if (typeSymbol.ContainingAssembly?.Name.Equals(ParsingAssemblyName, StringComparison.Ordinal) == true ||
            declaredTypeNames.Contains(typeSymbol.Name))
        {
            return "local";
        }

        return "external";
    }

    private static IReadOnlyList<AttributeSchema> ParseAttributes(
        SyntaxList<AttributeListSyntax> attributeLists,
        SemanticModel semanticModel)
    {
        var attributes = new List<AttributeSchema>();
        foreach (var attribute in attributeLists.SelectMany(list => list.Attributes))
        {
            var symbol = semanticModel.GetSymbolInfo(attribute).Symbol as IMethodSymbol;
            var attributeType = symbol?.ContainingType;
            var unresolved = attributeType is null || attributeType.TypeKind == TypeKind.Error;
            var attributeName = unresolved ? attribute.Name.ToString() : attributeType!.Name;

            if (attributeName.EndsWith("Attribute", StringComparison.Ordinal))
            {
                attributeName = attributeName[..^9];
            }

            attributes.Add(new AttributeSchema
            {
                Name = attributeName,
                IsUnresolved = unresolved,
                Arguments = attribute.ArgumentList?.Arguments.Select(argument => argument.ToString()).ToArray() ?? Array.Empty<string>()
            });
        }

        return attributes;
    }

    private static bool HasObservablePropertyAttribute(FieldDeclarationSyntax fieldDeclaration)
    {
        return fieldDeclaration.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => attribute.Name.ToString())
            .Any(name => name.EndsWith("ObservableProperty", StringComparison.Ordinal) ||
                         name.EndsWith("ObservablePropertyAttribute", StringComparison.Ordinal));
    }

    private static string? ExtractSummaryText(MemberDeclarationSyntax memberDeclaration)
    {
        var fullTrivia = string.Concat(memberDeclaration.GetLeadingTrivia().Select(trivia => trivia.ToFullString()));
        if (string.IsNullOrWhiteSpace(fullTrivia))
        {
            return null;
        }

        var match = Regex.Match(fullTrivia, "<summary>(?<summary>[\\s\\S]*?)</summary>", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return null;
        }

        var summaryText = Regex.Replace(match.Groups["summary"].Value, @"^\s*///\s?", string.Empty, RegexOptions.Multiline);
        summaryText = Regex.Replace(summaryText, @"\s+", " ").Trim();
        return string.IsNullOrWhiteSpace(summaryText) ? null : summaryText;
    }

    private static string ExtractSimpleTypeName(TypeSyntax typeSyntax)
    {
        return typeSyntax switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualifiedName => qualifiedName.Right.Identifier.ValueText,
            GenericNameSyntax genericName => genericName.Identifier.ValueText,
            PredefinedTypeSyntax predefinedType => predefinedType.Keyword.ValueText,
            NullableTypeSyntax nullableType => ExtractSimpleTypeName(nullableType.ElementType),
            ArrayTypeSyntax arrayType => ExtractSimpleTypeName(arrayType.ElementType),
            _ => typeSyntax.ToString().Split('.', '<', '[', '?').Last()
        };
    }

    private static string? NormalizeValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static IReadOnlyList<MetadataReference> BuildRuntimeReferences()
    {
        var trustedPlatformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        if (string.IsNullOrWhiteSpace(trustedPlatformAssemblies))
        {
            throw new InvalidOperationException("Runtime assembly references were not available.");
        }

        return trustedPlatformAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToArray();
    }
}
