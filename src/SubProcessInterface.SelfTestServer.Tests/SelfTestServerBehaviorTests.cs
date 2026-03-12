using System.Net;
using System.Net.Sockets;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SiloutMock.Services;
using SubProcessInterface.SelfTestServer.Services;
using SubProcessInterface.SelfTestServer.State;
using Xunit;

namespace SubProcessInterface.SelfTestServer.Tests;

public sealed class SelfTestServerBehaviorTests : IClassFixture<SelfTestGrpcFixture>
{
    private readonly SelfTestGrpcFixture _fixture;

    public SelfTestServerBehaviorTests(SelfTestGrpcFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetConnectedClients_ReturnsExpectedMasterClient()
    {
        var reply = await _fixture.Client.GetConnectedClientsAsync(new GetConnectedClientsRequest()).ResponseAsync;

        Assert.Equal("self-test-master", reply.MasterClientId);
        var client = Assert.Single(reply.Clients);
        Assert.Equal("self-test-master", client.ClientId);
        Assert.True(client.IsMaster);
        Assert.False(string.IsNullOrWhiteSpace(client.IpAddress));
        Assert.True(client.ConnectedAtUtc > 0);
    }

    [Fact]
    public async Task InitOrderAndChangeTask_AreReflectedInHeartbeatFrames()
    {
        await _fixture.Client.InitOrderAsync(new InitOrderMsg
        {
            SystemOrderJson = "{\"namespace\":\"SelfTest\",\"types\":[]}"
        }).ResponseAsync;

        await _fixture.Client.ChangeTaskAsync(new TaskChange
        {
            Task = 4,
            Time = 12
        }).ResponseAsync;

        var heartbeat = await ReadSingleHeartbeatAsync(_fixture.Client);

        Assert.Equal(4, heartbeat.Task);
        Assert.Equal(52, heartbeat.Speed);
        Assert.Equal(2, heartbeat.RealTimeStatus);
        Assert.True(heartbeat.IsOfflineConnected);
        Assert.Equal("Task changed to 4 at 12", heartbeat.SystemStatus);
        Assert.NotEmpty(heartbeat.Signals.Refs);
        Assert.NotEmpty(heartbeat.Signals.Spks);
    }

    [Fact]
    public async Task ToggleCommandsAndLifecycleCommands_ReturnSuccessfulResponses()
    {
        var toggleConsole = await _fixture.Client.ToggleConsoleAsync(new ToggleConsoleMSG
        {
            ShowConsole = true
        }).ResponseAsync;
        Assert.True(toggleConsole.ShowConsole);

        var toggleRtMessages = await _fixture.Client.ToggleRT_MessageAsync(new RTMessageToggle
        {
            Enebled = false
        }).ResponseAsync;
        Assert.False(toggleRtMessages.Enebled);

        var reconnect = await _fixture.Client.ReconnectAsync(new ReconnectRequest()).ResponseAsync;
        Assert.NotNull(reconnect);

        var restart = await _fixture.Client.RestartAsync(new RestartRequest()).ResponseAsync;
        Assert.NotNull(restart);
    }

    [Fact]
    public async Task InitOrder_WithInvalidJson_ReturnsInvalidArgument()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(async () =>
            await _fixture.Client.InitOrderAsync(new InitOrderMsg
            {
                SystemOrderJson = "{ invalid json"
            }).ResponseAsync);

        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
    }

    private static async Task<HeartBeat> ReadSingleHeartbeatAsync(SubProccessInterface.SubProccessInterfaceClient client)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var call = client.GetHeartBeat(new HeartBeatRequest(), cancellationToken: cts.Token);
        var hasFrame = await call.ResponseStream.MoveNext(cts.Token);

        Assert.True(hasFrame);
        return call.ResponseStream.Current;
    }
}

public sealed class SelfTestGrpcFixture : IAsyncLifetime
{
    private WebApplication? _application;
    private GrpcChannel? _channel;

    public SubProccessInterface.SubProccessInterfaceClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var port = FindUnusedTcpPort();
        var runtimeOptions = new SelfTestServerRuntimeOptions("localhost", port);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, port, listenOptions =>
            {
                listenOptions.Protocols = HttpProtocols.Http2;
            });
        });

        builder.Services.AddGrpc();
        builder.Services.AddSingleton(runtimeOptions);
        builder.Services.AddSingleton<SelfTestRuntimeState>();
        builder.Services.AddSingleton<SubProcessInterfaceService>();

        _application = builder.Build();
        _application.MapGrpcService<SubProcessInterfaceService>();
        _application.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        await _application.StartAsync();

        _channel = GrpcChannel.ForAddress(
            $"http://127.0.0.1:{port}",
            new GrpcChannelOptions
            {
                HttpHandler = new SocketsHttpHandler
                {
                    EnableMultipleHttp2Connections = true
                }
            });

        Client = new SubProccessInterface.SubProccessInterfaceClient(_channel);
    }

    public async Task DisposeAsync()
    {
        _channel?.Dispose();

        if (_application is not null)
        {
            await _application.StopAsync();
            await _application.DisposeAsync();
        }
    }

    private static int FindUnusedTcpPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }
}
