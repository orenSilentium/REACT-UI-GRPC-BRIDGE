using System.Net.Http;
using Grpc.Core;
using Grpc.Net.Client;
using GrpcBridge.Api.Contracts;
using SiloutMock.Services;

namespace GrpcBridge.Api.Services;

public sealed record HeartbeatStreamEvent(string EventName, object Payload);

public sealed class HeartbeatStreamService
{
    private const int RealTimeDisconnected = 0;
    private const int RealTimeStale = 1;
    private const int RealTimeActive = 2;

    private static readonly TimeSpan DefaultStaleAfter = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DefaultReconnectDelay = TimeSpan.FromSeconds(1);

    private readonly IConfiguration _configuration;
    private readonly Func<Uri, GrpcChannel> _channelFactory;

    public HeartbeatStreamService(IConfiguration configuration, Func<Uri, GrpcChannel>? channelFactory = null)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _channelFactory = channelFactory ?? GrpcChannel.ForAddress;
    }

    public async Task StreamAsync(
        Func<HeartbeatStreamEvent, CancellationToken, Task> onEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onEvent);

        var staleAfter = ResolveStaleAfter();
        var reconnectDelay = ResolveReconnectDelay();

        while (!cancellationToken.IsCancellationRequested)
        {
            var address = ResolveGatewayAddress();

            try
            {
                using var channel = _channelFactory(address);
                var client = new SubProccessInterface.SubProccessInterfaceClient(channel);
                using var streamCall = client.GetHeartBeat(new HeartBeatRequest(), cancellationToken: cancellationToken);

                var staleRaised = false;
                while (!cancellationToken.IsCancellationRequested)
                {
                    var moveNextTask = streamCall.ResponseStream.MoveNext(cancellationToken);
                    var timeoutTask = Task.Delay(staleAfter, cancellationToken);
                    var completedTask = await Task.WhenAny(moveNextTask, timeoutTask).ConfigureAwait(false);

                    if (completedTask != moveNextTask)
                    {
                        if (!staleRaised)
                        {
                            staleRaised = true;
                            await onEvent(
                                StatusEvent(
                                    HeartbeatConnectionStates.Stale,
                                    $"No heartbeat frames received for {staleAfter.TotalSeconds:0.#} seconds."),
                                cancellationToken).ConfigureAwait(false);
                        }

                        continue;
                    }

                    var hasFrame = await moveNextTask.ConfigureAwait(false);
                    if (!hasFrame)
                    {
                        await onEvent(
                            StatusEvent(
                                HeartbeatConnectionStates.Disconnected,
                                "Heartbeat stream ended by server."),
                            cancellationToken).ConfigureAwait(false);
                        break;
                    }

                    staleRaised = false;

                    var snapshot = MapHeartbeat(streamCall.ResponseStream.Current);
                    await onEvent(new HeartbeatStreamEvent("heartbeat", snapshot), cancellationToken).ConfigureAwait(false);
                    await onEvent(new HeartbeatStreamEvent("signals", snapshot.Signals), cancellationToken).ConfigureAwait(false);
                }
            }
            catch (RpcException ex) when (!cancellationToken.IsCancellationRequested)
            {
                await onEvent(
                    StatusEvent(
                        HeartbeatConnectionStates.Disconnected,
                        $"gRPC heartbeat stream failed with status '{ex.StatusCode}': {ex.Status.Detail}"),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
            {
                await onEvent(
                    StatusEvent(
                        HeartbeatConnectionStates.Disconnected,
                        $"HTTP transport error while streaming heartbeat: {ex.Message}"),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (IOException ex) when (!cancellationToken.IsCancellationRequested)
            {
                await onEvent(
                    StatusEvent(
                        HeartbeatConnectionStates.Disconnected,
                        $"I/O transport error while streaming heartbeat: {ex.Message}"),
                    cancellationToken).ConfigureAwait(false);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            await Task.Delay(reconnectDelay, cancellationToken).ConfigureAwait(false);
        }
    }

    public static HeartbeatSnapshotDto MapHeartbeat(HeartBeat heartbeat)
    {
        ArgumentNullException.ThrowIfNull(heartbeat);

        var signals = heartbeat.Signals ?? new Signals();
        var signalSet = new SignalArraySetDto(
            signals.Refs.Select(static sample => sample.Value).ToArray(),
            signals.PErrs.Select(static sample => sample.Value).ToArray(),
            signals.VErrs.Select(static sample => sample.Value).ToArray(),
            signals.Spks.Select(static sample => sample.Value).ToArray());

        return new HeartbeatSnapshotDto(
            heartbeat.Task,
            heartbeat.Speed,
            heartbeat.RPM,
            heartbeat.Cycles,
            heartbeat.SystemStatus ?? string.Empty,
            MapConnectionState(heartbeat),
            signalSet);
    }

    public static string MapConnectionState(HeartBeat heartbeat)
    {
        ArgumentNullException.ThrowIfNull(heartbeat);

        return heartbeat.RealTimeStatus switch
        {
            RealTimeActive => HeartbeatConnectionStates.Connected,
            RealTimeStale => HeartbeatConnectionStates.Stale,
            RealTimeDisconnected => HeartbeatConnectionStates.Disconnected,
            _ => heartbeat.IsOfflineConnected
                ? HeartbeatConnectionStates.Connected
                : HeartbeatConnectionStates.Disconnected
        };
    }

    private static HeartbeatStreamEvent StatusEvent(string state, string detail)
    {
        return new HeartbeatStreamEvent("status", new StreamStatusUpdateDto(state, detail));
    }

    private Uri ResolveGatewayAddress()
    {
        var host = _configuration["Gateway:Host"] ?? "localhost";
        var port = int.TryParse(_configuration["Gateway:Port"], out var parsedPort) ? parsedPort : 7179;
        var useTls = bool.TryParse(_configuration["Gateway:UseTls"], out var parsedUseTls) && parsedUseTls;
        var scheme = useTls ? "https" : "http";
        return new Uri($"{scheme}://{host}:{port}", UriKind.Absolute);
    }

    private TimeSpan ResolveStaleAfter()
    {
        if (double.TryParse(_configuration["Gateway:HeartbeatStaleSeconds"], out var seconds) && seconds > 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return DefaultStaleAfter;
    }

    private TimeSpan ResolveReconnectDelay()
    {
        if (double.TryParse(_configuration["Gateway:HeartbeatReconnectDelaySeconds"], out var seconds) && seconds > 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return DefaultReconnectDelay;
    }
}
