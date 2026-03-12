using GrpcBridge.Api.Models;
using Xunit;

namespace GrpcBridge.Api.Tests;

public sealed class ConnectionStateTests
{
    [Fact]
    public void Disconnected_StartsWithExpectedDefaults()
    {
        var state = ConnectionState.Disconnected("http://localhost:7179");

        Assert.Equal(SessionConnectionStatus.Disconnected, state.Status);
        Assert.Equal("http://localhost:7179", state.Address);
        Assert.Empty(state.ConnectedClients);
        Assert.False(state.IsConnected);
    }

    [Fact]
    public void ToConnected_FromConnecting_StoresClientSnapshot()
    {
        var initial = ConnectionState.Disconnected("http://localhost:7179");
        var connecting = initial.ToConnecting();
        var clients = new[]
        {
            new ConnectedClientState("client-1", "Main UI", true, "127.0.0.1", DateTimeOffset.UtcNow)
        };

        var connected = connecting.ToConnected(clients);

        Assert.Equal(SessionConnectionStatus.Connected, connected.Status);
        Assert.True(connected.IsConnected);
        Assert.Single(connected.ConnectedClients);
    }

    [Fact]
    public void ToConnected_FromDisconnected_Throws()
    {
        var disconnected = ConnectionState.Disconnected("http://localhost:7179");

        var exception = Assert.Throws<InvalidOperationException>(() => disconnected.ToConnected());

        Assert.Contains("Cannot transition", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ToReconnecting_FromConnected_Transitions()
    {
        var connected = ConnectionState.Disconnected("http://localhost:7179")
            .ToConnecting()
            .ToConnected();

        var reconnecting = connected.ToReconnecting();

        Assert.Equal(SessionConnectionStatus.Reconnecting, reconnecting.Status);
    }

    [Fact]
    public void ToDisconnected_ClearsConnectedClients()
    {
        var connected = ConnectionState.Disconnected("http://localhost:7179")
            .ToConnecting()
            .ToConnected(new[]
            {
                new ConnectedClientState("client-1", "Main UI", true, "127.0.0.1", DateTimeOffset.UtcNow)
            });

        var disconnected = connected.ToDisconnected("User requested disconnect.");

        Assert.Equal(SessionConnectionStatus.Disconnected, disconnected.Status);
        Assert.Empty(disconnected.ConnectedClients);
        Assert.Equal("User requested disconnect.", disconnected.ErrorMessage);
    }

    [Fact]
    public void ToFaulted_RequiresMessage()
    {
        var connected = ConnectionState.Disconnected("http://localhost:7179")
            .ToConnecting()
            .ToConnected();

        Assert.Throws<ArgumentException>(() => connected.ToFaulted(" "));
    }
}
