using GrpcBridge.Api.Endpoints;
using GrpcBridge.Api.Services;
using SystemOrder.SourceModel;

const string OperatorUiCorsPolicy = "OperatorUi";

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GatewayRuntimeOptions>(builder.Configuration.GetSection("Gateway"));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        OperatorUiCorsPolicy,
        policy =>
        {
            var corsOptions = ResolveCorsRuntimeOptions(builder.Configuration);
            policy.WithOrigins(corsOptions.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});
builder.Services.AddSingleton<HeartbeatStreamService>();
builder.Services.AddSingleton<SystemOrderSourceParser>();
builder.Services.AddSingleton<ReconfigurableGatewaySession>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var gatewayRuntime = ResolveGatewayRuntimeOptions(configuration);
    return new ReconfigurableGatewaySession(gatewayRuntime.Host, gatewayRuntime.Port, gatewayRuntime.UseTls);
});
builder.Services.AddSingleton<IGatewaySession>(sp => sp.GetRequiredService<ReconfigurableGatewaySession>());
builder.Services.AddSingleton<IGatewayTargetManager>(sp => sp.GetRequiredService<ReconfigurableGatewaySession>());

var app = builder.Build();
app.UseCors(OperatorUiCorsPolicy);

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
    return Results.Ok(ResolveGatewayRuntimeOptions(configuration));
});

app.MapSystemOrderEndpoints();
app.MapCommandEndpoints();
app.MapStreamEndpoints();
app.MapRuntimeEndpoints();

app.Run();

static GatewayRuntimeOptions ResolveGatewayRuntimeOptions(IConfiguration configuration)
{
    var host = configuration["Gateway:Host"] ?? "localhost";
    var port = int.TryParse(configuration["Gateway:Port"], out var parsedPort) ? parsedPort : 7179;
    var useTls = bool.TryParse(configuration["Gateway:UseTls"], out var parsedTls) && parsedTls;
    var scheme = useTls ? "https" : "http";
    var heartbeatStaleSeconds = double.TryParse(configuration["Gateway:HeartbeatStaleSeconds"], out var parsedStaleSeconds) && parsedStaleSeconds > 0
        ? parsedStaleSeconds
        : 5;
    var heartbeatReconnectDelaySeconds = double.TryParse(configuration["Gateway:HeartbeatReconnectDelaySeconds"], out var parsedReconnectSeconds) && parsedReconnectSeconds > 0
        ? parsedReconnectSeconds
        : 1;

    return new GatewayRuntimeOptions
    {
        Host = host,
        Port = port,
        UseTls = useTls,
        Address = $"{scheme}://{host}:{port}",
        HeartbeatStaleSeconds = heartbeatStaleSeconds,
        HeartbeatReconnectDelaySeconds = heartbeatReconnectDelaySeconds
    };
}

static CorsRuntimeOptions ResolveCorsRuntimeOptions(IConfiguration configuration)
{
    var configuredOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    var allowedOrigins = configuredOrigins
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(origin => origin.Trim().TrimEnd('/'))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    if (allowedOrigins.Length == 0)
    {
        allowedOrigins = new[]
        {
            "http://localhost:5173",
            "http://127.0.0.1:5173"
        };
    }

    return new CorsRuntimeOptions
    {
        AllowedOrigins = allowedOrigins
    };
}

internal sealed class GatewayRuntimeOptions
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 7179;
    public bool UseTls { get; init; }
    public string Address { get; init; } = "http://localhost:7179";
    public double HeartbeatStaleSeconds { get; init; } = 5;
    public double HeartbeatReconnectDelaySeconds { get; init; } = 1;
}

internal sealed class CorsRuntimeOptions
{
    public string[] AllowedOrigins { get; init; } = Array.Empty<string>();
}
