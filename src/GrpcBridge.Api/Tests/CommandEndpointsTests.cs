using System.Text.Json;
using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Endpoints;
using GrpcBridge.Api.Models;
using GrpcBridge.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using SiloutMock.Services;
using SystemOrder.SourceModel;
using Xunit;

namespace GrpcBridge.Api.Tests;

public sealed class CommandEndpointsTests
{
    [Fact]
    public async Task ParseSystemOrder_WithValidSource_ReturnsSchemaJsonAndDiagnostics()
    {
        const string sourceText = "namespace Demo; public class Example { public int Count { get; set; } }";
        var parser = new SystemOrderSourceParser();

        var result = SystemOrderEndpoints.ParseSystemOrderAsync(
            new ParseSystemOrderRequestDto(sourceText, "Example.cs"),
            parser);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        var schemaJson = payload.RootElement.GetProperty("schemaJson").GetString();
        Assert.NotNull(schemaJson);
        Assert.Contains("\"types\"", schemaJson, StringComparison.Ordinal);
        Assert.Equal(0, payload.RootElement.GetProperty("diagnostics").GetArrayLength());
    }

    [Fact]
    public async Task ParseSystemOrder_WithMissingSource_ReturnsBadRequestErrorPayload()
    {
        var parser = new SystemOrderSourceParser();

        var result = SystemOrderEndpoints.ParseSystemOrderAsync(
            new ParseSystemOrderRequestDto(" ", null),
            parser);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("parse_source_required", payload.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task InitOrder_ForwardsCanonicalJsonToGatewaySession()
    {
        var fakeSession = new FakeGatewaySession();
        var payload = "{\"types\":[]}";

        var result = await SystemOrderEndpoints.InitOrderAsync(
            new InitOrderRequestDto(payload),
            fakeSession,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.Equal(payload, fakeSession.LastInitOrderJson);
    }

    [Fact]
    public async Task ChangeTask_WithValidPayload_CallsGatewaySession()
    {
        var fakeSession = new FakeGatewaySession();

        var result = await CommandEndpoints.ChangeTaskAsync(
            new ChangeTaskRequestDto(7, 15),
            fakeSession,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.Equal((7, 15), fakeSession.LastChangeTask);
    }

    [Fact]
    public async Task ChangeTask_WithNegativeValues_ReturnsBadRequest()
    {
        var fakeSession = new FakeGatewaySession();

        var result = await CommandEndpoints.ChangeTaskAsync(
            new ChangeTaskRequestDto(-1, 3),
            fakeSession,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("invalid_change_task_values", payload.RootElement.GetProperty("code").GetString());
        Assert.Null(fakeSession.LastChangeTask);
    }

    [Fact]
    public async Task GetConnectedClients_ReturnsMappedResponseContract()
    {
        var fakeSession = new FakeGatewaySession
        {
            ConnectedClientsReply = new GetConnectedClientsReply
            {
                MasterClientId = "alpha"
            }
        };
        fakeSession.ConnectedClientsReply.Clients.Add(new ConnectedClient
        {
            ClientId = "alpha",
            ClientName = "Operator UI",
            IsMaster = true,
            IpAddress = "127.0.0.1",
            ConnectedAtUtc = 1710000100
        });

        var result = await CommandEndpoints.GetConnectedClientsAsync(fakeSession, CancellationToken.None);
        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("alpha", payload.RootElement.GetProperty("masterClientId").GetString());
        var clients = payload.RootElement.GetProperty("clients");
        var client = Assert.Single(clients.EnumerateArray());
        Assert.Equal(1710000100, client.GetProperty("connectedAtUtc").GetInt64());
    }

    [Fact]
    public async Task Reconnect_WhenSessionIsNotConnected_ReturnsConflictError()
    {
        var fakeSession = new FakeGatewaySession
        {
            ThrowReconnectInvalidOperation = true
        };

        var result = await CommandEndpoints.ReconnectAsync(fakeSession, CancellationToken.None);
        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status409Conflict, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("session_not_connected", payload.RootElement.GetProperty("code").GetString());
    }

    private static async Task<(int StatusCode, string Body)> ExecuteResultAsync(IResult result)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.ConfigureHttpJsonOptions(static _ => { });

        var context = new DefaultHttpContext();
        context.RequestServices = services.BuildServiceProvider();
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);
        context.Response.Body.Seek(0, SeekOrigin.Begin);

        using var reader = new StreamReader(context.Response.Body);
        var responseBody = await reader.ReadToEndAsync();
        return (context.Response.StatusCode, responseBody);
    }

    private sealed class FakeGatewaySession : IGatewaySession
    {
        public ConnectionState State { get; private set; } = ConnectionState.Disconnected("http://localhost:7179");

        public string? LastInitOrderJson { get; private set; }

        public (int Task, int Time)? LastChangeTask { get; private set; }

        public bool ThrowReconnectInvalidOperation { get; init; }

        public GetConnectedClientsReply ConnectedClientsReply { get; init; } = new();

        public Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            State = State.ToConnecting().ToConnected();
            return Task.CompletedTask;
        }

        public Task ReconnectAsync(CancellationToken cancellationToken = default)
        {
            if (ThrowReconnectInvalidOperation)
            {
                throw new InvalidOperationException("Session is not connected. Call ConnectAsync first.");
            }

            State = State.Status == SessionConnectionStatus.Disconnected
                ? State.ToConnecting().ToConnected()
                : State.ToReconnecting().ToConnected();

            return Task.CompletedTask;
        }

        public Task DisconnectAsync(string? reason = null)
        {
            State = State.ToDisconnected(reason);
            return Task.CompletedTask;
        }

        public Task<Empty> InitOrderAsync(string systemOrderJson, CancellationToken cancellationToken = default)
        {
            LastInitOrderJson = systemOrderJson;
            return Task.FromResult(new Empty());
        }

        public Task<Empty> ChangeTaskAsync(int task, int time, CancellationToken cancellationToken = default)
        {
            LastChangeTask = (task, time);
            return Task.FromResult(new Empty());
        }

        public Task<RestartReplay> RestartAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RestartReplay());
        }

        public Task<ToggleConsoleMSG> ToggleConsoleAsync(bool showConsole, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ToggleConsoleMSG { ShowConsole = showConsole });
        }

        public Task<RTMessageToggle> ToggleRtMessageAsync(bool enabled, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RTMessageToggle { Enebled = enabled });
        }

        public Task<GetConnectedClientsReply> GetConnectedClientsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ConnectedClientsReply);
        }
    }
}
