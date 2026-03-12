using System.Text.Json;
using SiloutMock.Services;

namespace SubProcessInterface.SelfTestServer.State;

public sealed class SelfTestRuntimeState
{
    private const int RealtimeStateConnected = 2;

    private readonly object _gate = new();
    private readonly ConnectedClient _masterClient;

    private string _lastInitOrderJson = "{}";
    private int _currentTask;
    private int _lastTaskTime;
    private bool _showConsole;
    private bool _rtMessagesEnabled = true;
    private int _restartCount;
    private int _reconnectCount;
    private int _heartbeatCounter;
    private string _statusText = "Ready";

    public SelfTestRuntimeState(SelfTestServerRuntimeOptions runtimeOptions)
    {
        ArgumentNullException.ThrowIfNull(runtimeOptions);

        _masterClient = new ConnectedClient
        {
            ClientId = "self-test-master",
            ClientName = "Repo Self-Test Server",
            IsMaster = true,
            IpAddress = runtimeOptions.Host,
            ConnectedAtUtc = ToUnixSeconds(DateTimeOffset.UtcNow)
        };
    }

    public TimeSpan HeartbeatInterval => TimeSpan.FromMilliseconds(250);

    public void ApplyInitOrder(string systemOrderJson)
    {
        if (string.IsNullOrWhiteSpace(systemOrderJson))
        {
            throw new ArgumentException("SystemOrderJson payload is required.", nameof(systemOrderJson));
        }

        try
        {
            JsonDocument.Parse(systemOrderJson).Dispose();
        }
        catch (JsonException ex)
        {
            throw new ArgumentException($"SystemOrderJson payload is not valid JSON: {ex.Message}", nameof(systemOrderJson));
        }

        lock (_gate)
        {
            _lastInitOrderJson = systemOrderJson;
            _statusText = "InitOrder accepted";
        }
    }

    public void ApplyTaskChange(int task, int time)
    {
        lock (_gate)
        {
            _currentTask = task;
            _lastTaskTime = time;
            _statusText = $"Task changed to {_currentTask} at {_lastTaskTime}";
        }
    }

    public void ApplyReconnect()
    {
        lock (_gate)
        {
            _reconnectCount++;
            _statusText = $"Reconnect acknowledged ({_reconnectCount})";
        }
    }

    public void ApplyRestart()
    {
        lock (_gate)
        {
            _restartCount++;
            _currentTask = 0;
            _lastTaskTime = 0;
            _statusText = $"Restart acknowledged ({_restartCount})";
        }
    }

    public void SetConsoleVisibility(bool showConsole)
    {
        lock (_gate)
        {
            _showConsole = showConsole;
            _statusText = $"Console visibility set to {_showConsole}";
        }
    }

    public void SetRtMessagesEnabled(bool enabled)
    {
        lock (_gate)
        {
            _rtMessagesEnabled = enabled;
            _statusText = $"RT messages enabled: {_rtMessagesEnabled}";
        }
    }

    public GetConnectedClientsReply BuildConnectedClientsReply()
    {
        lock (_gate)
        {
            var reply = new GetConnectedClientsReply
            {
                MasterClientId = _masterClient.ClientId
            };

            reply.Clients.Add(CloneClient(_masterClient));
            return reply;
        }
    }

    public HeartBeat CreateHeartbeat()
    {
        lock (_gate)
        {
            _heartbeatCounter++;
            var now = DateTimeOffset.UtcNow;
            var cycle = _heartbeatCounter;
            var speed = (_currentTask * 10) + _lastTaskTime;

            var signals = new Signals();
            signals.Refs.Add(new Refs { Value = _currentTask });
            signals.Refs.Add(new Refs { Value = _lastTaskTime });
            signals.PErrs.Add(new P_Errs { Value = _restartCount });
            signals.VErrs.Add(new V_Errs { Value = _reconnectCount });
            signals.Spks.Add(new Spks { Value = _showConsole ? 1 : 0 });
            signals.Spks.Add(new Spks { Value = _rtMessagesEnabled ? 1 : 0 });

            return new HeartBeat
            {
                Signals = signals,
                Task = _currentTask,
                Speed = speed,
                RPM = 1200f + (_currentTask * 100f) + cycle,
                Budgetlevel = 0.75f,
                SystemStatus = _statusText,
                Counter = cycle,
                Cycles = cycle,
                IsOfflineConnected = true,
                LastHardwareDataUtc = ToUnixSeconds(now),
                RealTimeStatus = RealtimeStateConnected
            };
        }
    }

    private static ConnectedClient CloneClient(ConnectedClient source)
    {
        return new ConnectedClient
        {
            ClientId = source.ClientId,
            ClientName = source.ClientName,
            IsMaster = source.IsMaster,
            IpAddress = source.IpAddress,
            ConnectedAtUtc = source.ConnectedAtUtc
        };
    }

    private static long ToUnixSeconds(DateTimeOffset timestamp)
    {
        return timestamp.ToUnixTimeSeconds();
    }
}
