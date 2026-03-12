using Grpc.Core;
using SiloutMock.Services;
using SubProcessInterface.SelfTestServer.State;

namespace SubProcessInterface.SelfTestServer.Services;

public sealed class SubProcessInterfaceService : SubProccessInterface.SubProccessInterfaceBase
{
    private readonly SelfTestRuntimeState _runtimeState;
    private readonly ILogger<SubProcessInterfaceService> _logger;

    public SubProcessInterfaceService(
        SelfTestRuntimeState runtimeState,
        ILogger<SubProcessInterfaceService> logger)
    {
        _runtimeState = runtimeState ?? throw new ArgumentNullException(nameof(runtimeState));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task<GetConnectedClientsReply> GetConnectedClients(
        GetConnectedClientsRequest request,
        ServerCallContext context)
    {
        return Task.FromResult(_runtimeState.BuildConnectedClientsReply());
    }

    public override Task<Empty> InitOrder(InitOrderMsg request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.SystemOrderJson))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "SystemOrderJson payload is required."));
        }

        try
        {
            _runtimeState.ApplyInitOrder(request.SystemOrderJson);
        }
        catch (ArgumentException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }

        return Task.FromResult(new Empty { Msg = "InitOrder accepted" });
    }

    public override Task<Empty> ChangeTask(TaskChange request, ServerCallContext context)
    {
        if (request.Task < 0 || request.Time < 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Task and Time must be non-negative."));
        }

        _runtimeState.ApplyTaskChange(request.Task, request.Time);
        return Task.FromResult(new Empty { Msg = "ChangeTask accepted" });
    }

    public override Task<ReconnectReply> Reconnect(ReconnectRequest request, ServerCallContext context)
    {
        _runtimeState.ApplyReconnect();
        return Task.FromResult(new ReconnectReply());
    }

    public override Task<RestartReplay> Restart(RestartRequest request, ServerCallContext context)
    {
        _runtimeState.ApplyRestart();
        return Task.FromResult(new RestartReplay());
    }

    public override Task<ToggleConsoleMSG> ToggleConsole(ToggleConsoleMSG request, ServerCallContext context)
    {
        _runtimeState.SetConsoleVisibility(request.ShowConsole);
        return Task.FromResult(new ToggleConsoleMSG { ShowConsole = request.ShowConsole });
    }

    public override Task<RTMessageToggle> ToggleRT_Message(RTMessageToggle request, ServerCallContext context)
    {
        _runtimeState.SetRtMessagesEnabled(request.Enebled);
        return Task.FromResult(new RTMessageToggle { Enebled = request.Enebled });
    }

    public override async Task GetHeartBeat(
        HeartBeatRequest request,
        IServerStreamWriter<HeartBeat> responseStream,
        ServerCallContext context)
    {
        try
        {
            while (!context.CancellationToken.IsCancellationRequested)
            {
                var heartbeat = _runtimeState.CreateHeartbeat();
                await responseStream.WriteAsync(heartbeat).ConfigureAwait(false);
                await Task.Delay(_runtimeState.HeartbeatInterval, context.CancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("Heartbeat stream canceled by client.");
        }
    }
}
