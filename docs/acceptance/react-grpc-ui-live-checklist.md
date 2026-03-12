# React gRPC UI live proof checklist

This checklist defines the acceptance surface for bead `react-ui-gap-003`.

## Prerequisites

- A `SubProccessInterface` gRPC target is required at the chosen host and port. The default contract target is `localhost:7179`.
  - The acceptance script auto-starts the repo-local self-test server by default when `localhost:7179` has no existing listener and `src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj` is present.
  - To require an already-running external target instead, pass `-NoSelfTestServer`.
  - The repo-local self-test server can be started manually with:
    ```powershell
    dotnet run --project src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj
    ```
  - The integrated launcher starts it automatically when targeting localhost:
    ```powershell
    pwsh -NoProfile -File scripts\run-react-grpc-ui.ps1 -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
    ```
- `Info\SystemOrder.cs` is available so the proof can exercise the real source-to-JSON path.
- .NET 7 SDK is installed so `tests\acceptance\react-grpc-ui-live.ps1` can launch `src\GrpcBridge.Api`.
- A repo-local UI host is optional for the gRPC/source-to-JSON proof, but it is required if you want the live script itself to report `uiRouteChecks` as reachable. Start it with:

  ```powershell
  Set-Location ui
  npm run dev -- --host localhost --port 5173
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

- auto-starts the repo-local self-test server at the target port when no gRPC listener is present (unless `-NoSelfTestServer` is passed)
- reuses or launches `GrpcBridge.Api`
- verifies `/api/runtime/target` reflects the requested live gRPC target
- parses `Info\SystemOrder.cs` through `POST /api/system-order/parse`
- validates the canonical JSON contains namespace `nEnums.SystemOrderGeneric` and type `SystemOrder`
- connects the gateway session to the live gRPC server
- submits `InitOrder`
- exercises `ChangeTask`
- exercises `ToggleConsole`
- reads `/api/stream/heartbeat` until a real heartbeat payload arrives
- records route reachability checks for `/connection`, `/system-order`, and `/telemetry`

The script exits non-zero on any required live-proof failure.

If no UI host is already running, the script records route failures as warnings rather than failing the gRPC proof. Use `tests\acceptance\verify-ui-host.ps1` or pre-start the UI host to capture green route evidence.

## Target selection verification

The operator can override the gateway target at runtime without restarting the process:

1. `GET /api/runtime/target` — confirms the current defaults point to the self-test server (`localhost:7179`).
2. `PUT /api/runtime/target` with `{"host":"alternate","port":9000,"useTls":false}` — disconnects the current session and applies the new address.
3. After the PUT, the session status transitions to `Disconnected`; `GET /api/runtime/target` reflects the new address.
4. Calling `POST /api/connection/connect` with the new target is the confirmation that switchover works.

## Manual operator-surface confirmation

When a browser host is available, confirm these operator-visible checks after the script succeeds:

1. Open `/connection` and verify the `GatewayTargetPanel` shows the current target address and the runtime card shows a connected session.
2. Use the `GatewayTargetPanel` form to change the host/port and click **Apply** — confirm the session disconnects and the new address is reflected.
3. Open `/system-order`, load `Info\SystemOrder.cs`, verify the canonical JSON preview, and confirm the init success message.
4. Open `/telemetry` and verify the connection-health card plus live heartbeat/signal fields remain visible after the `InitOrder`, `ChangeTask`, and `ToggleConsole` calls.

## Evidence to capture in the final run

- exact script command
- whether the self-test server was launched by the script or reused
- reported gateway address and API base URL
- whether the API was launched by the script or reused
- runtime target response showing `localhost:7179`
- parse proof from the canonical JSON
- `InitOrder`, `ChangeTask`, and `ToggleConsole` results
- first heartbeat snapshot details
- route reachability results or manual UI observations for `Connection`, `SystemOrder`, and `Telemetry`
