using System.Net;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using SubProcessInterface.SelfTestServer.Services;
using SubProcessInterface.SelfTestServer.State;

var builder = WebApplication.CreateBuilder(args);
var runtimeOptions = ResolveRuntimeOptions(builder.Configuration);

builder.WebHost.ConfigureKestrel(options => ConfigureListenEndpoint(options, runtimeOptions));

builder.Services.AddGrpc();
builder.Services.AddSingleton(runtimeOptions);
builder.Services.AddSingleton<SelfTestRuntimeState>();
builder.Services.AddSingleton<SubProcessInterfaceService>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "SubProcessInterface.SelfTestServer",
    status = "ready",
    grpcProto = "Info\\greeter.proto",
    runtime = new
    {
        host = runtimeOptions.Host,
        port = runtimeOptions.Port
    }
}));

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/runtime", () => Results.Ok(new
{
    host = runtimeOptions.Host,
    port = runtimeOptions.Port,
    address = $"http://{runtimeOptions.Host}:{runtimeOptions.Port}"
}));

app.MapGrpcService<SubProcessInterfaceService>();
app.Run();

static SelfTestServerRuntimeOptions ResolveRuntimeOptions(IConfiguration configuration)
{
    var host = configuration["SelfTestServer:Host"];
    if (string.IsNullOrWhiteSpace(host))
    {
        host = "localhost";
    }

    var port = int.TryParse(configuration["SelfTestServer:Port"], out var parsedPort) && parsedPort > 0
        ? parsedPort
        : 7179;

    return new SelfTestServerRuntimeOptions(host.Trim(), port);
}

static void ConfigureListenEndpoint(KestrelServerOptions options, SelfTestServerRuntimeOptions runtimeOptions)
{
    if (IPAddress.TryParse(runtimeOptions.Host, out var ipAddress))
    {
        options.Listen(ipAddress, runtimeOptions.Port, listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http2;
        });
        return;
    }

    if (string.Equals(runtimeOptions.Host, "localhost", StringComparison.OrdinalIgnoreCase))
    {
        options.ListenLocalhost(runtimeOptions.Port, listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http2;
        });
        return;
    }

    options.ListenAnyIP(runtimeOptions.Port, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
}

public sealed record SelfTestServerRuntimeOptions(string Host, int Port);
