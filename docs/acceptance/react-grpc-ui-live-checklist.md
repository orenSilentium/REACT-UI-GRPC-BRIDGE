# React gRPC UI live proof checklist

This checklist defines the acceptance surface for bead `react-ui-real-011`.

## Prerequisites

- A real `SubProccessInterface` gRPC server is reachable at the chosen host and port. The default contract target is `localhost:7179`.
- `Info\SystemOrder.cs` is available so the proof can exercise the real source-to-JSON path.
- .NET 7 SDK is installed so `tests\acceptance\react-grpc-ui-live.ps1` can launch `src\GrpcBridge.Api`.
- A repo-local UI host is available. Start it with:

  ```powershell
  npm --prefix ui run dev -- --host localhost --port 5173
  ```

  Or use the integrated launcher:

  ```powershell
  pwsh -NoProfile -File scripts\run-react-grpc-ui.ps1 -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
  ```

  Smoke-test route reachability independently with:

  ```powershell
  pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173
  ```

## Automated acceptance command

Run:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

## What the script proves

- reuses or launches `GrpcBridge.Api`
- verifies `/runtime` reflects the requested live gRPC target
- parses `Info\SystemOrder.cs` through `POST /api/system-order/parse`
- validates the canonical JSON contains namespace `nEnums.SystemOrderGeneric` and type `SystemOrder`
- connects the gateway session to the live gRPC server
- submits `InitOrder`
- exercises `ChangeTask`
- exercises `ToggleConsole`
- reads `/api/stream/heartbeat` until a real heartbeat payload arrives
- records route reachability checks for `/connection`, `/system-order`, and `/telemetry`

The script exits non-zero on any required live-proof failure.

> **Note (gap-closure run 20260312-212307):** The UI host gap is closed — `verify-ui-host.ps1` proves all three routes return HTTP 200 from the repo-local Vite dev server. The live gRPC proof remains blocked until a real `SubProccessInterface` server is reachable at the target host and port.

## Manual operator-surface confirmation

When a browser host is available, confirm these operator-visible checks after the script succeeds:

1. Open `/connection` and verify the runtime card shows the configured target plus a connected session.
2. Open `/system-order`, load `Info\SystemOrder.cs`, verify the canonical JSON preview, and confirm the init success message.
3. Open `/telemetry` and verify the connection-health card plus live heartbeat/signal fields remain visible after the `InitOrder`, `ChangeTask`, and `ToggleConsole` calls.

## Evidence to capture in the final run

- exact script command
- reported gateway address and API base URL
- whether the API was launched by the script or reused
- parse proof from the canonical JSON
- `InitOrder`, `ChangeTask`, and `ToggleConsole` results
- first heartbeat snapshot details
- route reachability results or manual UI observations for `Connection`, `SystemOrder`, and `Telemetry`
