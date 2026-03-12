namespace GrpcBridge.Api.Models;

public enum SessionConnectionStatus
{
    Disconnected = 0,
    Connecting = 1,
    Connected = 2,
    Reconnecting = 3,
    Faulted = 4
}

public sealed record ConnectedClientState(
    string ClientId,
    string ClientName,
    bool IsMaster,
    string IpAddress,
    DateTimeOffset? ConnectedAtUtc);

public sealed record ConnectionState
{
    public required SessionConnectionStatus Status { get; init; }
    public required string Address { get; init; }
    public required DateTimeOffset UpdatedAtUtc { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<ConnectedClientState> ConnectedClients { get; init; } = Array.Empty<ConnectedClientState>();

    public bool IsConnected => Status == SessionConnectionStatus.Connected;

    public static ConnectionState Disconnected(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException("Address must be provided.", nameof(address));
        }

        return new ConnectionState
        {
            Address = address,
            Status = SessionConnectionStatus.Disconnected,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public ConnectionState ToConnecting()
    {
        if (Status is not (SessionConnectionStatus.Disconnected or SessionConnectionStatus.Faulted))
        {
            throw new InvalidOperationException($"Cannot transition from {Status} to {SessionConnectionStatus.Connecting}.");
        }

        return this with
        {
            Status = SessionConnectionStatus.Connecting,
            ErrorMessage = null,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public ConnectionState ToConnected(IReadOnlyList<ConnectedClientState>? clients = null)
    {
        if (Status is not (SessionConnectionStatus.Connecting or SessionConnectionStatus.Reconnecting or SessionConnectionStatus.Connected))
        {
            throw new InvalidOperationException($"Cannot transition from {Status} to {SessionConnectionStatus.Connected}.");
        }

        return this with
        {
            Status = SessionConnectionStatus.Connected,
            ErrorMessage = null,
            ConnectedClients = clients ?? Array.Empty<ConnectedClientState>(),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public ConnectionState ToReconnecting()
    {
        if (Status is not (SessionConnectionStatus.Connected or SessionConnectionStatus.Faulted))
        {
            throw new InvalidOperationException($"Cannot transition from {Status} to {SessionConnectionStatus.Reconnecting}.");
        }

        return this with
        {
            Status = SessionConnectionStatus.Reconnecting,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public ConnectionState ToDisconnected(string? reason = null)
    {
        return this with
        {
            Status = SessionConnectionStatus.Disconnected,
            ErrorMessage = reason,
            ConnectedClients = Array.Empty<ConnectedClientState>(),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public ConnectionState ToFaulted(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("A fault message is required.", nameof(message));
        }

        return this with
        {
            Status = SessionConnectionStatus.Faulted,
            ErrorMessage = message,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
