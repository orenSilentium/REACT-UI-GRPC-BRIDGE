# Self-test SubProccessInterface server

## Purpose

`SubProcessInterface.SelfTestServer` is a repo-local gRPC runtime used to unblock live gateway and UI verification when the upstream server is unavailable.

It is intentionally scoped for acceptance and operator self-testing. It preserves the real transport (`Info\greeter.proto`) and required command/heartbeat behavior without claiming full upstream parity.

## Runtime shape

- Project: `src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj`
- Proto source: `Info\greeter.proto`
- Default endpoint: `http://localhost:7179` (HTTP/2, h2c)
- Health endpoints:
  - `GET /health`
  - `GET /runtime`
- gRPC service implementation: `SubProcessInterfaceService`
- In-memory state model: `SelfTestRuntimeState`

Runtime binding is configurable through:

- `SelfTestServer__Host` (default `localhost`)
- `SelfTestServer__Port` (default `7179`)

## Supported command subset

The implementation covers the subset required by this run:

- `GetConnectedClients`
- `InitOrder`
- `ChangeTask`
- `Reconnect`
- `Restart`
- `ToggleConsole`
- `ToggleRT_Message`
- `GetHeartBeat` (streaming)

`SelfTestRuntimeState` keeps deterministic in-memory state:

- one stable master client (`self-test-master`)
- last accepted `InitOrder` payload
- task/time values from `ChangeTask`
- reconnect and restart counters
- toggle flags for console and RT messages

Each heartbeat frame includes:

- task, speed, rpm, cycles/counter
- `SystemStatus` text reflecting the latest accepted command
- signal arrays derived from current state
- connection fields (`RealTimeStatus=2`, `IsOfflineConnected=true`)

## Verification surfaces

### Unit/integration tests

`src\SubProcessInterface.SelfTestServer.Tests\SelfTestServerBehaviorTests.cs` hosts the service in-process and verifies:

- connected-clients payload contract
- init-order + change-task effects in heartbeat frames
- reconnect/restart/toggle command responses
- invalid JSON rejection for `InitOrder`

### Acceptance script

`tests\acceptance\verify-self-test-server.ps1` validates the end-to-end bridge path:

1. start (or reuse) the self-test server
2. start (or reuse) `GrpcBridge.Api` pointed at the selected host/port
3. verify connect + command endpoints and connected clients
4. read one heartbeat payload through `/api/stream/heartbeat`

The script exits non-zero if any gate fails.

## Commands

Run bead test contract:

`dotnet test src\SubProcessInterface.SelfTestServer.Tests\SubProcessInterface.SelfTestServer.Tests.csproj`

`pwsh -NoProfile -File tests\acceptance\verify-self-test-server.ps1 -Host localhost -Port 7179`
