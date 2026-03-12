using GrpcBridge.Api.Contracts;
using GrpcBridge.Api.Services;
using SiloutMock.Services;
using Xunit;

namespace GrpcBridge.Api.Tests;

public sealed class HeartbeatMappingTests
{
    [Fact]
    public void MapHeartbeat_ConvertsCoreFieldsAndSignalArrays()
    {
        var heartbeat = new HeartBeat
        {
            Task = 3,
            Speed = 55,
            RPM = 1620.25f,
            Cycles = 91,
            SystemStatus = "Nominal",
            RealTimeStatus = 2,
            Signals = new Signals()
        };
        heartbeat.Signals.Refs.Add(new Refs { Value = 1.5f });
        heartbeat.Signals.PErrs.Add(new P_Errs { Value = 2.5f });
        heartbeat.Signals.VErrs.Add(new V_Errs { Value = 3.5f });
        heartbeat.Signals.Spks.Add(new Spks { Value = 4.5f });

        var dto = HeartbeatStreamService.MapHeartbeat(heartbeat);

        Assert.Equal(heartbeat.Task, dto.Task);
        Assert.Equal(heartbeat.Speed, dto.Speed);
        Assert.Equal(heartbeat.RPM, dto.Rpm);
        Assert.Equal(heartbeat.Cycles, dto.Cycles);
        Assert.Equal(heartbeat.SystemStatus, dto.SystemStatus);
        Assert.Equal(HeartbeatConnectionStates.Connected, dto.ConnectionState);
        Assert.Equal(new[] { 1.5f }, dto.Signals.Refs);
        Assert.Equal(new[] { 2.5f }, dto.Signals.PErrs);
        Assert.Equal(new[] { 3.5f }, dto.Signals.VErrs);
        Assert.Equal(new[] { 4.5f }, dto.Signals.Spks);
    }

    [Theory]
    [InlineData(2, false, HeartbeatConnectionStates.Connected)]
    [InlineData(1, false, HeartbeatConnectionStates.Stale)]
    [InlineData(0, true, HeartbeatConnectionStates.Disconnected)]
    [InlineData(17, true, HeartbeatConnectionStates.Connected)]
    [InlineData(17, false, HeartbeatConnectionStates.Disconnected)]
    public void MapConnectionState_UsesRealtimeStateWithOfflineFallback(
        int realTimeStatus,
        bool isOfflineConnected,
        string expected)
    {
        var heartbeat = new HeartBeat
        {
            RealTimeStatus = realTimeStatus,
            IsOfflineConnected = isOfflineConnected
        };

        var state = HeartbeatStreamService.MapConnectionState(heartbeat);

        Assert.Equal(expected, state);
    }

    [Fact]
    public void MapHeartbeat_WithNullArgument_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => HeartbeatStreamService.MapHeartbeat(null!));
    }
}
