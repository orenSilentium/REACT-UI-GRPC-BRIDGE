# Heartbeat stream bridge

## Purpose

`GrpcBridge.Api` now exposes a browser-safe heartbeat stream by bridging the gRPC `GetHeartBeat` server stream to Server-Sent Events (SSE) at:

- `/api/stream/heartbeat`

This allows the React operator shell to subscribe with `EventSource` without requiring direct gRPC support in the browser.

## Data contracts

`src\GrpcBridge.Api\Contracts\HeartbeatContracts.cs` defines DTOs emitted over SSE:

- `HeartbeatSnapshotDto` for core runtime telemetry.
- `SignalArraySetDto` for signal arrays (`refs`, `pErrs`, `vErrs`, `spks`).
- `StreamStatusUpdateDto` for explicit stream state transitions.

Connection states are normalized to:

- `connected`
- `stale`
- `disconnected`

## Stream behavior

`HeartbeatStreamService` is responsible for the gRPC subscription and translation layer:

1. Connects to the configured gateway target (`Gateway:Host`, `Gateway:Port`, `Gateway:UseTls`).
2. Subscribes to `GetHeartBeat`.
3. Emits SSE events:
   - `heartbeat` with `HeartbeatSnapshotDto`
   - `signals` with `SignalArraySetDto`
   - `status` with `StreamStatusUpdateDto` when the stream is stale/disconnected
4. Marks the stream `stale` if no frames arrive within `Gateway:HeartbeatStaleSeconds` (default `5`).
5. Marks the stream `disconnected` when the stream ends or transport errors occur, then retries after `Gateway:HeartbeatReconnectDelaySeconds` (default `1`).

## Endpoint wiring

- `StreamEndpoints.MapStreamEndpoints` registers `/api/stream/heartbeat`.
- `Program.cs` registers `HeartbeatStreamService` in DI and maps stream endpoints.

## Verification

Behavior and mapping are covered by:

- `src\GrpcBridge.Api\Tests\HeartbeatMappingTests.cs`

The tests validate DTO field projection, signal-array conversion, and connection-state normalization logic used by the stream bridge.
