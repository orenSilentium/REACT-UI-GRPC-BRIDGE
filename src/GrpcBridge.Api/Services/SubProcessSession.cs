using Grpc.Net.Client;
using GrpcBridge.Api.Models;
using SiloutMock.Services;

namespace GrpcBridge.Api.Services;

public sealed record SubProcessSessionOptions
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 7179;
    public bool UseTls { get; init; }

    public Uri Address
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Host))
            {
                throw new InvalidOperationException("Host is required for SubProcessSessionOptions.");
            }

            var scheme = UseTls ? "https" : "http";
            return new Uri($"{scheme}://{Host}:{Port}", UriKind.Absolute);
        }
    }
}

public interface IGatewaySession
{
    ConnectionState State { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);

    Task ReconnectAsync(CancellationToken cancellationToken = default);

    Task DisconnectAsync(string? reason = null);

    Task<Empty> InitOrderAsync(string systemOrderJson, CancellationToken cancellationToken = default);

    Task<Empty> ChangeTaskAsync(int task, int time, CancellationToken cancellationToken = default);

    Task<RestartReplay> RestartAsync(CancellationToken cancellationToken = default);

    Task<ToggleConsoleMSG> ToggleConsoleAsync(bool showConsole, CancellationToken cancellationToken = default);

    Task<RTMessageToggle> ToggleRtMessageAsync(bool enabled, CancellationToken cancellationToken = default);

    Task<GetConnectedClientsReply> GetConnectedClientsAsync(CancellationToken cancellationToken = default);
}

public sealed class SubProcessSession : IGatewaySession, IAsyncDisposable
{
    private readonly SubProcessSessionOptions _options;
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private readonly Func<Uri, GrpcChannel> _channelFactory;
    private readonly object _stateLock = new();

    private GrpcChannel? _channel;
    private GrpcCommandClient? _commandClient;
    private ConnectionState _state;

    public SubProcessSession(
        SubProcessSessionOptions options,
        Func<Uri, GrpcChannel>? channelFactory = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _channelFactory = channelFactory ?? GrpcChannel.ForAddress;
        _state = ConnectionState.Disconnected(_options.Address.ToString());
    }

    public ConnectionState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_state.Status == SessionConnectionStatus.Connected)
            {
                return;
            }

            SetState(current => current.ToConnecting());
            await OpenNewConnectionAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            SetState(current => current.ToFaulted($"Connect failed: {ex.Message}"));
            throw;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async Task ReconnectAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_commandClient is null)
            {
                SetState(current => current.ToConnecting());
                await OpenNewConnectionAsync(cancellationToken).ConfigureAwait(false);
                return;
            }

            SetState(current => current.ToReconnecting());
            await _commandClient.ReconnectAsync(cancellationToken).ConfigureAwait(false);
            var connectedClients = await _commandClient.GetConnectedClientStatesAsync(cancellationToken).ConfigureAwait(false);
            SetState(current => current.ToConnected(connectedClients));
        }
        catch (Exception ex)
        {
            SetState(current => current.ToFaulted($"Reconnect failed: {ex.Message}"));
            throw;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async Task DisconnectAsync(string? reason = null)
    {
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            _channel?.Dispose();
            _channel = null;
            _commandClient = null;
            SetState(current => current.ToDisconnected(reason));
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public Task<Empty> ChangeTaskAsync(int task, int time, CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().ChangeTaskAsync(task, time, cancellationToken);
    }

    public Task<Empty> InitOrderAsync(string systemOrderJson, CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().InitOrderAsync(systemOrderJson, cancellationToken);
    }

    public Task<ReconnectReply> SendReconnectCommandAsync(CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().ReconnectAsync(cancellationToken);
    }

    public Task<RestartReplay> RestartAsync(CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().RestartAsync(cancellationToken);
    }

    public Task<ToggleConsoleMSG> ToggleConsoleAsync(bool showConsole, CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().ToggleConsoleAsync(showConsole, cancellationToken);
    }

    public Task<RTMessageToggle> ToggleRtMessageAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        return RequireCommandClient().ToggleRtMessageAsync(enabled, cancellationToken);
    }

    public async Task<GetConnectedClientsReply> GetConnectedClientsAsync(CancellationToken cancellationToken = default)
    {
        var response = await RequireCommandClient().GetConnectedClientsAsync(cancellationToken).ConfigureAwait(false);
        var clients = response.Clients
            .Select(client => new ConnectedClientState(
                client.ClientId,
                client.ClientName,
                client.IsMaster,
                client.IpAddress,
                client.ConnectedAtUtc > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(client.ConnectedAtUtc)
                    : null))
            .ToArray();

        SetState(current => current.ToConnected(clients));
        return response;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync("Session disposed.").ConfigureAwait(false);
        _lifecycleGate.Dispose();
    }

    private GrpcCommandClient RequireCommandClient()
    {
        var commandClient = _commandClient;
        if (commandClient is null)
        {
            throw new InvalidOperationException("Session is not connected. Call ConnectAsync first.");
        }

        return commandClient;
    }

    private void SetState(Func<ConnectionState, ConnectionState> transition)
    {
        lock (_stateLock)
        {
            _state = transition(_state);
        }
    }

    private async Task OpenNewConnectionAsync(CancellationToken cancellationToken)
    {
        var channel = _channelFactory(_options.Address);
        var grpcClient = new SubProccessInterface.SubProccessInterfaceClient(channel);
        var commandClient = new GrpcCommandClient(grpcClient);

        IReadOnlyList<ConnectedClientState> connectedClients;
        try
        {
            connectedClients = await commandClient.GetConnectedClientStatesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            channel.Dispose();
            throw;
        }

        _channel?.Dispose();
        _channel = channel;
        _commandClient = commandClient;
        SetState(current => current.ToConnected(connectedClients));
    }
}
