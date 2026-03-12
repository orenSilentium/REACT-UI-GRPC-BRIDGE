namespace GrpcBridge.Api.Contracts;

public static class HeartbeatConnectionStates
{
    public const string Connected = "connected";
    public const string Stale = "stale";
    public const string Disconnected = "disconnected";
}

public sealed record SignalArraySetDto(
    IReadOnlyList<float> Refs,
    IReadOnlyList<float> PErrs,
    IReadOnlyList<float> VErrs,
    IReadOnlyList<float> Spks);

public sealed record HeartbeatSnapshotDto(
    int Task,
    int Speed,
    float Rpm,
    int Cycles,
    string SystemStatus,
    string ConnectionState,
    SignalArraySetDto Signals);

public sealed record StreamStatusUpdateDto(
    string ConnectionState,
    string? Detail = null);
