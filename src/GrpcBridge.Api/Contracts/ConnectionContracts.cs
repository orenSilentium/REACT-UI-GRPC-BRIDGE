using GrpcBridge.Api.Models;
using SiloutMock.Services;

namespace GrpcBridge.Api.Contracts;

public sealed record GatewayErrorResponseDto(
    string Code,
    string Message,
    string? Detail = null);

public sealed record ConnectionStatusDto(
    string Status,
    string Address,
    DateTimeOffset UpdatedAtUtc,
    string? ErrorMessage,
    int ConnectedClientCount)
{
    public static ConnectionStatusDto FromState(ConnectionState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return new ConnectionStatusDto(
            state.Status.ToString().ToLowerInvariant(),
            state.Address,
            state.UpdatedAtUtc,
            state.ErrorMessage,
            state.ConnectedClients.Count);
    }
}

public sealed record ConnectedClientDto(
    string ClientId,
    string ClientName,
    bool IsMaster,
    string IpAddress,
    long ConnectedAtUtc)
{
    public static ConnectedClientDto FromGrpcClient(ConnectedClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        return new ConnectedClientDto(
            client.ClientId,
            client.ClientName,
            client.IsMaster,
            client.IpAddress,
            client.ConnectedAtUtc);
    }
}

public sealed record ConnectedClientsResponseDto(
    IReadOnlyList<ConnectedClientDto> Clients,
    string MasterClientId)
{
    public static ConnectedClientsResponseDto FromGrpcReply(GetConnectedClientsReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);

        var clients = reply.Clients.Select(ConnectedClientDto.FromGrpcClient).ToArray();
        var masterClientId = reply.MasterClientId ?? string.Empty;
        return new ConnectedClientsResponseDto(clients, masterClientId);
    }
}

public sealed record ChangeTaskRequestDto(int Task, int Time);

public sealed record ToggleConsoleRequestDto(bool ShowConsole);

public sealed record ToggleRtMessagesRequestDto(bool Enabled);
