# IVB React UI gRPC Gap Closure Report

**Run ID:** `20260312-212307-react-ui-grpc-gap-closure`  
**Issue:** `react-ui-gap-004`  
**Validator:** `Copilot-S05` / slot `S05`

## Scope

Independent validation of the repaired repo-local startup path, the repo-local `SubProcessInterface` self-test server, the runtime target-selection path, and the live source-to-JSON-to-gRPC proof.

## Fresh validation performed

### Static cross-check

Re-read and cross-checked these packet-named surfaces against the current implementation:

- `docs\operators\react-grpc-ui-runbook.md`
- `docs\acceptance\react-grpc-ui-live-checklist.md`
- `docs\acceptance\react-grpc-ui-live-evidence.md`
- `docs\architecture\self-test-subprocess-server.md`
- `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- `scripts\run-react-grpc-ui.ps1`
- `tests\acceptance\react-grpc-ui-live.ps1`
- `tests\acceptance\verify-self-test-server.ps1`
- `src\GrpcBridge.Api\Endpoints\RuntimeEndpoints.cs`
- `src\GrpcBridge.Api\Contracts\RuntimeContracts.cs`
- `src\GrpcBridge.Api\appsettings.json`
- `src\GrpcBridge.Api\appsettings.Development.json`
- `ui\src\features\connection\GatewayTargetPanel.tsx`
- `ui\src\features\connection\connectionApi.ts`

Findings from the static review:

- The launcher now auto-starts the repo-local self-test server when targeting `localhost` and supports external targets with `-NoSelfTestServer`.
- Runtime defaults point to `localhost:7179` in both API settings files.
- Runtime target selection is exposed through `GET/PUT /api/runtime/target` and surfaced in the UI by `GatewayTargetPanel`.
- The live-proof checklist and evidence are aligned with the implemented acceptance behavior, including the documented non-failing route warning when the UI host is not prestarted.

### Fresh command evidence

1. Self-test server tests

   ```powershell
   dotnet test src\SubProcessInterface.SelfTestServer.Tests\SubProcessInterface.SelfTestServer.Tests.csproj --verbosity minimal
   ```

   Result: **PASSED** (`4/4`)

2. API/runtime tests

   ```powershell
   dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj --verbosity minimal
   ```

   Result: **PASSED** (`27/27`)

   Relevant IVB note: this suite includes `RuntimeEndpointsTests`, which verifies the runtime target `GET/PUT` surface, host/port validation, and TLS address formatting.

3. UI foundation test contract

   ```powershell
   npm --prefix ui run test -- --run
   ```

   Result: **PASSED**

4. Self-test server acceptance path

   ```powershell
   pwsh -NoProfile -File tests\acceptance\verify-self-test-server.ps1 -Host localhost -Port 7179
   ```

   Result: **PASSED**

   Fresh summary:

   ```json
   {
     "selfTestServerStartedByScript": true,
     "apiStartedByScript": true,
     "grpcPortReachable": true,
     "gatewayConnected": true,
     "connectedClientsReturned": true,
     "initOrderAccepted": true,
     "changeTaskAccepted": true,
     "reconnectAccepted": true,
     "restartAccepted": true,
     "toggleConsoleAccepted": true,
     "toggleRtMessagesAccepted": true,
     "heartbeatReceived": true
   }
   ```

5. Real launcher path and UI route proof

   ```powershell
   pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UseLauncher -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
   ```

   Result: **PASSED**

   Fresh summary:

   ```json
   {
     "launcherMode": true,
     "serverStarted": true,
     "allRoutesPass": true,
     "routeChecks": [
       { "Route": "/connection", "StatusCode": 200, "Reachable": true },
       { "Route": "/system-order", "StatusCode": 200, "Reachable": true },
       { "Route": "/telemetry", "StatusCode": 200, "Reachable": true }
     ]
   }
   ```

6. Exact live proof acceptance command

   ```powershell
   pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
   ```

   Result: **PASSED**

   Fresh summary:

   ```json
   {
     "grpcPortReachable": true,
     "selfTestServerStartedByScript": true,
     "apiStartedByScript": true,
     "parserJsonVerified": true,
     "gatewayConnected": true,
     "initOrderAccepted": true,
     "changeTaskAccepted": true,
     "toggleConsoleAccepted": true,
     "heartbeatReceived": true,
     "heartbeatConnection": "connected",
     "heartbeatTask": 1,
     "heartbeatStatus": "Console visibility set to False"
   }
   ```

   The exact packet command emitted the documented warning that `uiRouteChecks` were `0/3` because no UI host was prestarted for that specific run. This did **not** fail the live gRPC proof, and the route requirement was independently satisfied by the green launcher-based UI host proof above.

## Gate-by-gate decision

| Gate | Decision | Evidence |
|---|---|---|
| Repo-local UI host gate | PASS | `verify-ui-host.ps1 -UseLauncher` returned HTTP 200 for `/connection`, `/system-order`, and `/telemetry` |
| Launcher fidelity gate | PASS | `scripts\run-react-grpc-ui.ps1`, runbook, checklist, and launcher acceptance all align |
| Self-test server gate | PASS | `verify-self-test-server.ps1` passed with all command/heartbeat flags true |
| Target configurability gate | PASS | Runtime defaults point to `localhost:7179`; `RuntimeEndpointsTests` passed; `GatewayTargetPanel` and `connectionApi.ts` expose the override path |
| Live-proof gate | PASS | `react-grpc-ui-live.ps1` passed with `grpcPortReachable`, `gatewayConnected`, `initOrderAccepted`, `changeTaskAccepted`, `toggleConsoleAccepted`, and `heartbeatReceived` all true |
| Fail-closed runtime gate | PASS | No fake fallback was observed; the live proof used the repo-local self-test server and the API/runtime target path remains explicit |

## Closure decision

**Close bead `react-ui-gap-004` with no reopen.**

I found no remaining startup-path, self-test-server, target-selection, or live-proof gap that requires reopening bead `react-ui-gap-003`, `react-ui-gap-005`, or `react-ui-gap-006`.
