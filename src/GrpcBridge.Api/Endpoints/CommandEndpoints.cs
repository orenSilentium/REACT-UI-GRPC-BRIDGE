using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Services;

namespace GrpcBridge.Api.Endpoints;

public static class CommandEndpoints
{
    public static IEndpointRouteBuilder MapCommandEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapPost("/api/connection/connect", ConnectAsync);
        endpointRouteBuilder.MapPost("/api/connection/disconnect", DisconnectAsync);
        endpointRouteBuilder.MapGet("/api/connection/status", GetConnectionStatus);
        endpointRouteBuilder.MapGet("/api/connection/clients", GetConnectedClientsAsync);

        endpointRouteBuilder.MapPost("/api/commands/change-task", ChangeTaskAsync);
        endpointRouteBuilder.MapPost("/api/commands/reconnect", ReconnectAsync);
        endpointRouteBuilder.MapPost("/api/commands/restart", RestartAsync);
        endpointRouteBuilder.MapPost("/api/commands/toggle-console", ToggleConsoleAsync);
        endpointRouteBuilder.MapPost("/api/commands/toggle-rt-messages", ToggleRtMessagesAsync);

        return endpointRouteBuilder;
    }

    internal static async Task<IResult> ConnectAsync(
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        try
        {
            await gatewaySession.ConnectAsync(cancellationToken).ConfigureAwait(false);
            return Results.NoContent();
        }
        catch (GrpcCommandException ex)
        {
            return GatewayError(
                StatusCodes.Status502BadGateway,
                "grpc_connect_failed",
                "Failed to establish gateway connection.",
                ex.Message);
        }
    }

    internal static Task<IResult> DisconnectAsync(IGatewaySession gatewaySession)
    {
        return DisconnectCoreAsync(gatewaySession);
    }

    internal static IResult GetConnectionStatus(IGatewaySession gatewaySession)
    {
        return Results.Ok(ConnectionStatusDto.FromState(gatewaySession.State));
    }

    internal static async Task<IResult> GetConnectedClientsAsync(
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        try
        {
            var reply = await gatewaySession.GetConnectedClientsAsync(cancellationToken).ConfigureAwait(false);
            return Results.Ok(ConnectedClientsResponseDto.FromGrpcReply(reply));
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
                "grpc_get_connected_clients_failed",
                "Failed to retrieve connected clients from gRPC gateway.",
                ex.Message);
        }
    }

    internal static async Task<IResult> ChangeTaskAsync(
        ChangeTaskRequestDto? request,
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "request_required",
                "A change-task payload is required.");
        }

        if (request.Task < 0 || request.Time < 0)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "invalid_change_task_values",
                "Task and time must be zero or positive values.");
        }

        try
        {
            await gatewaySession.ChangeTaskAsync(request.Task, request.Time, cancellationToken).ConfigureAwait(false);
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
                "grpc_change_task_failed",
                "Failed to execute ChangeTask command.",
                ex.Message);
        }
    }

    internal static async Task<IResult> ReconnectAsync(
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        try
        {
            await gatewaySession.ReconnectAsync(cancellationToken).ConfigureAwait(false);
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
                "grpc_reconnect_failed",
                "Failed to execute Reconnect command.",
                ex.Message);
        }
    }

    internal static async Task<IResult> RestartAsync(
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        try
        {
            await gatewaySession.RestartAsync(cancellationToken).ConfigureAwait(false);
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
                "grpc_restart_failed",
                "Failed to execute Restart command.",
                ex.Message);
        }
    }

    internal static async Task<IResult> ToggleConsoleAsync(
        ToggleConsoleRequestDto? request,
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "request_required",
                "A toggle-console payload is required.");
        }

        try
        {
            await gatewaySession.ToggleConsoleAsync(request.ShowConsole, cancellationToken).ConfigureAwait(false);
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
                "grpc_toggle_console_failed",
                "Failed to execute ToggleConsole command.",
                ex.Message);
        }
    }

    internal static async Task<IResult> ToggleRtMessagesAsync(
        ToggleRtMessagesRequestDto? request,
        IGatewaySession gatewaySession,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return GatewayError(
                StatusCodes.Status400BadRequest,
                "request_required",
                "A toggle-rt-messages payload is required.");
        }

        try
        {
            await gatewaySession.ToggleRtMessageAsync(request.Enabled, cancellationToken).ConfigureAwait(false);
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
                "grpc_toggle_rt_messages_failed",
                "Failed to execute ToggleRT_Message command.",
                ex.Message);
        }
    }

    private static async Task<IResult> DisconnectCoreAsync(IGatewaySession gatewaySession)
    {
        await gatewaySession.DisconnectAsync("Disconnected through HTTP API.").ConfigureAwait(false);
        return Results.NoContent();
    }

    private static IResult GatewayError(int statusCode, string code, string message, string? detail = null)
    {
        return Results.Json(
            new GatewayErrorResponseDto(code, message, detail),
            statusCode: statusCode);
    }
}
