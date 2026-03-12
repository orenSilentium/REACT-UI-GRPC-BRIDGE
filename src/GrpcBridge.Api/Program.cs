using GrpcBridge.Api.Endpoints;
using GrpcBridge.Api.Services;
using SystemOrder.SourceModel;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GatewayRuntimeOptions>(builder.Configuration.GetSection("Gateway"));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSingleton<HeartbeatStreamService>();
builder.Services.AddSingleton<SystemOrderSourceParser>();
builder.Services.AddSingleton<IGatewaySession>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var host = configuration["Gateway:Host"] ?? "localhost";
    var port = int.TryParse(configuration["Gateway:Port"], out var parsedPort) ? parsedPort : 7179;
    var useTls = bool.TryParse(configuration["Gateway:UseTls"], out var parsedTls) && parsedTls;

    return new SubProcessSession(new SubProcessSessionOptions
    {
        Host = host,
        Port = port,
        UseTls = useTls
    });
});

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "GrpcBridge.Api",
    status = "ready",
    grpcProto = "Info\\greeter.proto",
    uiEntryPoint = "ui\\src\\main.tsx"
}));

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/runtime", (IConfiguration configuration) =>
{
    var host = configuration["Gateway:Host"] ?? "localhost";
    var port = int.TryParse(configuration["Gateway:Port"], out var parsedPort) ? parsedPort : 7179;
    var useTls = bool.TryParse(configuration["Gateway:UseTls"], out var parsedTls) && parsedTls;
    var scheme = useTls ? "https" : "http";

    return Results.Ok(new GatewayRuntimeOptions
    {
        Host = host,
        Port = port,
        UseTls = useTls,
        Address = $"{scheme}://{host}:{port}"
    });
});

app.MapSystemOrderEndpoints();
app.MapCommandEndpoints();
app.MapStreamEndpoints();

app.Run();

internal sealed class GatewayRuntimeOptions
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 7179;
    public bool UseTls { get; init; }
    public string Address { get; init; } = "http://localhost:7179";
}
