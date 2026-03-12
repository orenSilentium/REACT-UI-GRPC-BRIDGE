using System.Text.Json;
using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Endpoints;
using GrpcBridge.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GrpcBridge.Api.Tests;

public sealed class RuntimeEndpointsTests
{
    [Fact]
    public async Task GetGatewayTarget_ReturnsCurrentTarget()
    {
        var manager = new FakeGatewayTargetManager("myhost", 9000, true);

        var result = RuntimeEndpoints.GetGatewayTarget(manager);
        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("myhost", payload.RootElement.GetProperty("host").GetString());
        Assert.Equal(9000, payload.RootElement.GetProperty("port").GetInt32());
        Assert.True(payload.RootElement.GetProperty("useTls").GetBoolean());
        Assert.Equal("https://myhost:9000", payload.RootElement.GetProperty("address").GetString());
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithValidPayload_UpdatesTargetAndReturnsUpdated()
    {
        var manager = new FakeGatewayTargetManager("localhost", 7179, false);

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            new UpdateGatewayTargetRequestDto("remotehost", 8080, false),
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Equal(("remotehost", 8080, false), manager.LastUpdate);

        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("remotehost", payload.RootElement.GetProperty("host").GetString());
        Assert.Equal(8080, payload.RootElement.GetProperty("port").GetInt32());
        Assert.Equal("http://remotehost:8080", payload.RootElement.GetProperty("address").GetString());
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithTlsEnabled_ReturnsHttpsAddress()
    {
        var manager = new FakeGatewayTargetManager("localhost", 7179, false);

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            new UpdateGatewayTargetRequestDto("secure.example.com", 443, true),
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("https://secure.example.com:443", payload.RootElement.GetProperty("address").GetString());
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithNullRequest_ReturnsBadRequest()
    {
        var manager = new FakeGatewayTargetManager();

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            null,
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("request_required", payload.RootElement.GetProperty("code").GetString());
        Assert.Null(manager.LastUpdate);
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithEmptyHost_ReturnsBadRequest()
    {
        var manager = new FakeGatewayTargetManager();

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            new UpdateGatewayTargetRequestDto("  ", 7179, false),
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("host_required", payload.RootElement.GetProperty("code").GetString());
        Assert.Null(manager.LastUpdate);
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithPortZero_ReturnsBadRequest()
    {
        var manager = new FakeGatewayTargetManager();

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            new UpdateGatewayTargetRequestDto("localhost", 0, false),
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("port_out_of_range", payload.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task UpdateGatewayTarget_WithPortAboveMax_ReturnsBadRequest()
    {
        var manager = new FakeGatewayTargetManager();

        var result = await RuntimeEndpoints.UpdateGatewayTargetAsync(
            new UpdateGatewayTargetRequestDto("localhost", 65536, false),
            manager,
            CancellationToken.None);

        var response = await ExecuteResultAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(response.Body);
        Assert.Equal("port_out_of_range", payload.RootElement.GetProperty("code").GetString());
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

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

    private sealed class FakeGatewayTargetManager : IGatewayTargetManager
    {
        private string _host;
        private int _port;
        private bool _useTls;

        public FakeGatewayTargetManager(string host = "localhost", int port = 7179, bool useTls = false)
        {
            _host = host;
            _port = port;
            _useTls = useTls;
        }

        public (string Host, int Port, bool UseTls)? LastUpdate { get; private set; }

        public GatewayTargetDto GetCurrentTarget()
            => GatewayTargetDto.Create(_host, _port, _useTls);

        public Task UpdateTargetAsync(string host, int port, bool useTls, CancellationToken cancellationToken = default)
        {
            LastUpdate = (host, port, useTls);
            _host = host;
            _port = port;
            _useTls = useTls;
            return Task.CompletedTask;
        }
    }
}
