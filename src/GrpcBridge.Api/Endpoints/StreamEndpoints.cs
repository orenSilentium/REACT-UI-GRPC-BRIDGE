using System.Text.Json;
using GrpcBridge.Api.Services;

namespace GrpcBridge.Api.Endpoints;

public static class StreamEndpoints
{
    private static readonly JsonSerializerOptions SseJsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapStreamEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapGet("/api/stream/heartbeat", HandleHeartbeatStreamAsync);
        return endpointRouteBuilder;
    }

    private static async Task HandleHeartbeatStreamAsync(HttpContext context, HeartbeatStreamService heartbeatStreamService)
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Connection = "keep-alive";
        context.Response.Headers["X-Accel-Buffering"] = "no";

        var cancellationToken = context.RequestAborted;

        await heartbeatStreamService
            .StreamAsync(
                (streamEvent, token) =>
                    WriteEventAsync(context.Response, streamEvent.EventName, streamEvent.Payload, token),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task WriteEventAsync(
        HttpResponse response,
        string eventName,
        object payload,
        CancellationToken cancellationToken)
    {
        var payloadJson = JsonSerializer.Serialize(payload, SseJsonOptions);

        await response.WriteAsync($"event: {eventName}\n", cancellationToken).ConfigureAwait(false);
        await response.WriteAsync($"data: {payloadJson}\n\n", cancellationToken).ConfigureAwait(false);
        await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
