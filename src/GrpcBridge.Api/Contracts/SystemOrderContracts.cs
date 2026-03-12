namespace GrpcBridge.Api.Contracts;

public sealed record ParseSystemOrderRequestDto(
    string SourceText,
    string? SourcePath = null);

public sealed record ParseSystemOrderResponseDto(
    string SchemaJson,
    IReadOnlyList<string> Diagnostics);

public sealed record InitOrderRequestDto(string SystemOrderJson);
