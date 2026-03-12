using GrpcBridge.Api.Contracts;

namespace GrpcBridge.Api.Services;

/// <summary>
/// Allows reading and updating the gateway target (host, port, TLS) at runtime without restarting
/// the process. Changing the target disconnects the current session so the next Connect call will
/// use the updated address.
/// </summary>
public interface IGatewayTargetManager
{
    GatewayTargetDto GetCurrentTarget();

    Task UpdateTargetAsync(string host, int port, bool useTls, CancellationToken cancellationToken = default);
}
