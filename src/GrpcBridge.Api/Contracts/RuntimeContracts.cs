namespace GrpcBridge.Api.Contracts;

public sealed record GatewayTargetDto(string Host, int Port, bool UseTls, string Address)
{
    public static GatewayTargetDto Create(string host, int port, bool useTls)
    {
        var scheme = useTls ? "https" : "http";
        return new GatewayTargetDto(host, port, useTls, $"{scheme}://{host}:{port}");
    }
}

public sealed record UpdateGatewayTargetRequestDto(string Host, int Port, bool UseTls);
