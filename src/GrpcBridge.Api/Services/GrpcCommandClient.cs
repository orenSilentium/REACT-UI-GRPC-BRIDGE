using Grpc.Core;
using GrpcBridge.Api.Models;
using SiloutMock.Services;

namespace GrpcBridge.Api.Services;

public sealed class GrpcCommandException : Exception
{
    public GrpcCommandException(string commandName, string message, Exception innerException)
        : base(message, innerException)
    {
        CommandName = commandName;
    }

    public string CommandName { get; }
}

public sealed class GrpcCommandClient
{
    public const string InitOrderCommandName = "InitOrder";
    public const string ChangeTaskCommandName = "ChangeTask";
    public const string ReconnectCommandName = "Reconnect";
    public const string RestartCommandName = "Restart";
    public const string ToggleConsoleCommandName = "ToggleConsole";
    public const string ToggleRtMessageCommandName = "ToggleRT_Message";
    public const string GetConnectedClientsCommandName = "GetConnectedClients";

    private readonly SubProccessInterface.SubProccessInterfaceClient _client;

    public GrpcCommandClient(SubProccessInterface.SubProccessInterfaceClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public Task<Empty> InitOrderAsync(string systemOrderJson, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(systemOrderJson))
        {
            throw new ArgumentException("SystemOrder JSON payload is required.", nameof(systemOrderJson));
        }

        var request = new InitOrderMsg
        {
            SystemOrderJson = systemOrderJson
        };

        return ExecuteUnaryAsync(
            InitOrderCommandName,
            () => _client.InitOrderAsync(request, cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<Empty> ChangeTaskAsync(int task, int time, CancellationToken cancellationToken = default)
    {
        var request = new TaskChange
        {
            Task = task,
            Time = time
        };

        return ExecuteUnaryAsync(
            ChangeTaskCommandName,
            () => _client.ChangeTaskAsync(request, cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<ReconnectReply> ReconnectAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteUnaryAsync(
            ReconnectCommandName,
            () => _client.ReconnectAsync(new ReconnectRequest(), cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<RestartReplay> RestartAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteUnaryAsync(
            RestartCommandName,
            () => _client.RestartAsync(new RestartRequest(), cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<ToggleConsoleMSG> ToggleConsoleAsync(bool showConsole, CancellationToken cancellationToken = default)
    {
        var request = new ToggleConsoleMSG
        {
            ShowConsole = showConsole
        };

        return ExecuteUnaryAsync(
            ToggleConsoleCommandName,
            () => _client.ToggleConsoleAsync(request, cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<RTMessageToggle> ToggleRtMessageAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        var request = new RTMessageToggle
        {
            Enebled = enabled
        };

        return ExecuteUnaryAsync(
            ToggleRtMessageCommandName,
            () => _client.ToggleRT_MessageAsync(request, cancellationToken: cancellationToken).ResponseAsync);
    }

    public Task<GetConnectedClientsReply> GetConnectedClientsAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteUnaryAsync(
            GetConnectedClientsCommandName,
            () => _client.GetConnectedClientsAsync(new GetConnectedClientsRequest(), cancellationToken: cancellationToken).ResponseAsync);
    }

    public async Task<IReadOnlyList<ConnectedClientState>> GetConnectedClientStatesAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetConnectedClientsAsync(cancellationToken).ConfigureAwait(false);

        return response.Clients
            .Select(client => new ConnectedClientState(
                client.ClientId,
                client.ClientName,
                client.IsMaster,
                client.IpAddress,
                client.ConnectedAtUtc > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(client.ConnectedAtUtc)
                    : null))
            .ToArray();
    }

    private static async Task<T> ExecuteUnaryAsync<T>(string commandName, Func<Task<T>> commandCall)
    {
        try
        {
            return await commandCall().ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw new GrpcCommandException(
                commandName,
                $"gRPC command '{commandName}' failed with status '{ex.StatusCode}': {ex.Status.Detail}",
                ex);
        }
        catch (Exception ex)
        {
            throw new GrpcCommandException(
                commandName,
                $"gRPC command '{commandName}' failed: {ex.Message}",
                ex);
        }
    }
}
