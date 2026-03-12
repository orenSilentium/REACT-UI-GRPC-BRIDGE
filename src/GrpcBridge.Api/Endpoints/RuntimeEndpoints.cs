using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Services;

namespace GrpcBridge.Api.Endpoints;

public static class RuntimeEndpoints
{
    public static IEndpointRouteBuilder MapRuntimeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/runtime/target", GetGatewayTarget);
        endpoints.MapPut("/api/runtime/target", UpdateGatewayTargetAsync);
        return endpoints;
    }

    internal static IResult GetGatewayTarget(IGatewayTargetManager targetManager)
    {
        return Results.Ok(targetManager.GetCurrentTarget());
    }

    internal static async Task<IResult> UpdateGatewayTargetAsync(
        UpdateGatewayTargetRequestDto? request,
        IGatewayTargetManager targetManager,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "request_required",
                "A target update payload is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Host))
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "host_required",
                "Host must not be empty.");
        }

        if (request.Port < 1 || request.Port > 65535)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "port_out_of_range",
                "Port must be between 1 and 65535.");
        }

        await targetManager.UpdateTargetAsync(request.Host, request.Port, request.UseTls, cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(targetManager.GetCurrentTarget());
    }

    private static IResult GatewayError(int statusCode, string code, string message, string? detail = null)
    {
        return Results.Json(
            new GatewayErrorResponseDto(code, message, detail),
            statusCode: statusCode);
    }
}
