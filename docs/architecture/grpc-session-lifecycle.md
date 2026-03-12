# gRPC Session Lifecycle for Gateway Core

This document defines the native gRPC gateway session core implemented in bead `react-ui-real-002`.

## Scope

The gateway core owns connection lifecycle state and typed command execution against `Info\greeter.proto` via generated C# gRPC client classes.

- Connection model: `src\GrpcBridge.Api\Models\ConnectionState.cs`
- Session manager: `src\GrpcBridge.Api\Services\SubProcessSession.cs`
- Command client wrapper: `src\GrpcBridge.Api\Services\GrpcCommandClient.cs`

## Generated gRPC client contract

`src\GrpcBridge.Api\GrpcBridge.Api.csproj` now enables client generation from `Info\greeter.proto` by default:

- `Grpc.Tools` generates `Greeter.cs` and `GreeterGrpc.cs`
- Namespace emitted by proto option: `SiloutMock.Services`
- Service client type: `SubProccessInterface.SubProccessInterfaceClient`

This keeps command calls aligned to the source proto and avoids hand-written transport contracts.

## Session lifecycle model

`ConnectionState` is a state machine with explicit transitions:

- `Disconnected` -> `Connecting`
- `Connecting` -> `Connected`
- `Connected` -> `Reconnecting`
- `Reconnecting` -> `Connected`
- Any state -> `Disconnected` (explicit disconnect)
- Any state -> `Faulted` (error path)

Invalid transitions throw `InvalidOperationException` to prevent silent state corruption.

## Command surface and error propagation

`GrpcCommandClient` exposes typed async methods for the required commands:

- `ChangeTaskAsync(int task, int time)`
- `ReconnectAsync()`
- `RestartAsync()`
- `ToggleConsoleAsync(bool showConsole)`
- `ToggleRtMessageAsync(bool enabled)`
- `GetConnectedClientsAsync()`

Each command wraps gRPC failures in `GrpcCommandException` with:

- command name
- original gRPC status/detail (when available)
- original exception as `InnerException`

No command failure is swallowed or converted into a fake success value.

## Session manager behavior

`SubProcessSession` coordinates the transport lifecycle:

- `ConnectAsync()` creates a gRPC channel, verifies connectivity by calling `GetConnectedClients`, and transitions to `Connected`.
- `ReconnectAsync()` transitions through `Reconnecting`, calls `Reconnect`, refreshes client snapshots, then returns to `Connected`.
- `DisconnectAsync()` disposes the channel and transitions to `Disconnected`.

All lifecycle entry points are serialized with a gate (`SemaphoreSlim`) and state updates are protected with a lock, so concurrent callers cannot race the state machine.

## Test coverage

`src\GrpcBridge.Api\Tests\ConnectionStateTests.cs` verifies:

- default disconnected state
- valid transitions (`Connecting`, `Connected`, `Reconnecting`, `Disconnected`)
- invalid transition enforcement
- fault transition guards
- client snapshot reset on disconnect
