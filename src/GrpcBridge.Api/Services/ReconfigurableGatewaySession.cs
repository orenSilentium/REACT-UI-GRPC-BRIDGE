using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Models;
using SiloutMock.Services;

namespace GrpcBridge.Api.Services;

/// <summary>
/// Wraps a <see cref="SubProcessSession"/> and implements <see cref="IGatewayTargetManager"/> so
/// the gateway target can be changed at runtime without restarting the process.  Changing the
/// target atomically swaps the inner session and disconnects the previous one; the next
/// <see cref="ConnectAsync"/> call will open a fresh connection to the new address.
/// </summary>
public sealed class ReconfigurableGatewaySession : IGatewaySession, IGatewayTargetManager, IAsyncDisposable
{
    private readonly object _lock = new();
    private string _host;
    private int _port;
    private bool _useTls;
    private SubProcessSession _inner;

    public ReconfigurableGatewaySession(string host, int port, bool useTls)
    {
        _host = host;
        _port = port;
        _useTls = useTls;
        _inner = CreateSession(host, port, useTls);
    }

    public ConnectionState State => GetCurrentInner().State;

    // ─── IGatewayTargetManager ───────────────────────────────────────────────

    public GatewayTargetDto GetCurrentTarget()
    {
        string host;
        int port;
        bool useTls;
        lock (_lock)
        {
            host = _host;
            port = _port;
            useTls = _useTls;
        }

        return GatewayTargetDto.Create(host, port, useTls);
    }

    public async Task UpdateTargetAsync(string host, int port, bool useTls, CancellationToken cancellationToken = default)
    {
        SubProcessSession oldInner;
        lock (_lock)
        {
            oldInner = _inner;
            _host = host;
            _port = port;
            _useTls = useTls;
            _inner = CreateSession(host, port, useTls);
        }

        await oldInner.DisconnectAsync("Target reconfigured.").ConfigureAwait(false);
    }

    // ─── IGatewaySession ─────────────────────────────────────────────────────

    public Task ConnectAsync(CancellationToken cancellationToken = default)
        => GetCurrentInner().ConnectAsync(cancellationToken);

    public Task ReconnectAsync(CancellationToken cancellationToken = default)
        => GetCurrentInner().ReconnectAsync(cancellationToken);

    public Task DisconnectAsync(string? reason = null)
        => GetCurrentInner().DisconnectAsync(reason);

    public Task<Empty> InitOrderAsync(string systemOrderJson, CancellationToken cancellationToken = default)
        => GetCurrentInner().InitOrderAsync(systemOrderJson, cancellationToken);

    public Task<Empty> ChangeTaskAsync(int task, int time, CancellationToken cancellationToken = default)
        => GetCurrentInner().ChangeTaskAsync(task, time, cancellationToken);

    public Task<RestartReplay> RestartAsync(CancellationToken cancellationToken = default)
        => GetCurrentInner().RestartAsync(cancellationToken);

    public Task<ToggleConsoleMSG> ToggleConsoleAsync(bool showConsole, CancellationToken cancellationToken = default)
        => GetCurrentInner().ToggleConsoleAsync(showConsole, cancellationToken);

    public Task<RTMessageToggle> ToggleRtMessageAsync(bool enabled, CancellationToken cancellationToken = default)
        => GetCurrentInner().ToggleRtMessageAsync(enabled, cancellationToken);

    public Task<GetConnectedClientsReply> GetConnectedClientsAsync(CancellationToken cancellationToken = default)
        => GetCurrentInner().GetConnectedClientsAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        SubProcessSession inner;
        lock (_lock) { inner = _inner; }
        await inner.DisposeAsync().ConfigureAwait(false);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private SubProcessSession GetCurrentInner()
    {
        lock (_lock) { return _inner; }
    }

    private static SubProcessSession CreateSession(string host, int port, bool useTls)
        => new SubProcessSession(new SubProcessSessionOptions { Host = host, Port = port, UseTls = useTls });
}
