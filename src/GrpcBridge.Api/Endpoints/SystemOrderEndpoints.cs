using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Services;
using SystemOrder.SourceModel;

namespace GrpcBridge.Api.Endpoints;

public static class SystemOrderEndpoints
{
    public static IEndpointRouteBuilder MapSystemOrderEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapPost("/api/system-order/parse", ParseSystemOrderAsync);
        endpointRouteBuilder.MapPost("/api/system-order/parse/upload", ParseUploadedSystemOrderAsync);
        endpointRouteBuilder.MapPost("/api/system-order/init", InitOrderAsync);

        return endpointRouteBuilder;
    }

    internal static IResult ParseSystemOrderAsync(
        ParseSystemOrderRequestDto? request,
        SystemOrderSourceParser systemOrderSourceParser)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.SourceText))
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "parse_source_required",
                "Provide C# source text in 'sourceText'.");
        }

        var sourcePath = string.IsNullOrWhiteSpace(request.SourcePath) ? "inline" : request.SourcePath.Trim();

        try
        {
            var canonicalJson = systemOrderSourceParser.ParseToCanonicalJson(request.SourceText, sourcePath);
            return Results.Ok(new ParseSystemOrderResponseDto(canonicalJson, Array.Empty<string>()));
        }
        catch (ArgumentException ex)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "parse_invalid_input",
                "SystemOrder source parsing failed because the input was invalid.",
                ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return GatewayError(
                StatusCodes.Status500InternalServerError,
                "parse_runtime_unavailable",
                "SystemOrder parsing failed because runtime compiler references were unavailable.",
                ex.Message);
        }
    }

    internal static async Task<IResult> ParseUploadedSystemOrderAsync(
        IFormFile? sourceFile,
        SystemOrderSourceParser systemOrderSourceParser,
        CancellationToken cancellationToken)
    {
        if (sourceFile is null || sourceFile.Length == 0)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "parse_file_required",
                "Upload a non-empty C# source file in form field 'sourceFile'.");
        }

        try
        {
            await using var stream = sourceFile.OpenReadStream();
            using var reader = new StreamReader(stream);
            var sourceText = await reader.ReadToEndAsync().WaitAsync(cancellationToken).ConfigureAwait(false);

            var sourcePath = string.IsNullOrWhiteSpace(sourceFile.FileName) ? "upload.cs" : sourceFile.FileName;
            var canonicalJson = systemOrderSourceParser.ParseToCanonicalJson(sourceText, sourcePath);
            return Results.Ok(new ParseSystemOrderResponseDto(canonicalJson, Array.Empty<string>()));
        }
        catch (IOException ex)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "parse_file_read_failed",
                "Unable to read uploaded source file.",
                ex.Message);
        }
        catch (ArgumentException ex)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "parse_invalid_input",
                "SystemOrder source parsing failed because the uploaded file input was invalid.",
                ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return GatewayError(
                StatusCodes.Status500InternalServerError,
                "parse_runtime_unavailable",
                "SystemOrder parsing failed because runtime compiler references were unavailable.",
                ex.Message);
        }
    }

    internal static async Task<IResult> InitOrderAsync(
        InitOrderRequestDto? request,
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.SystemOrderJson))
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "init_order_json_required",
                "Provide canonical SystemOrder JSON in 'systemOrderJson'.");
        }

        try
        {
            await gatewaySession.InitOrderAsync(request.SystemOrderJson, cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return GatewayError(
                StatusCodes.Status409Conflict,
                "session_not_connected",
                "Gateway session is not connected.",
                ex.Message);
        }
        catch (GrpcCommandException ex)
        {
            return GatewayError(
                StatusCodes.Status502BadGateway,
                "grpc_init_order_failed",
                "Failed to execute InitOrder command.",
                ex.Message);
        }
    }

    private static IResult GatewayError(int statusCode, string code, string message, string? detail = null)
    {
        return Results.Json(
            new GatewayErrorResponseDto(code, message, detail),
            statusCode: statusCode);
    }
}
