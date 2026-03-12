# IVB React UI gRPC Gap Closure Report

**Run ID:** `20260312-212307-react-ui-grpc-gap-closure`  
**Issue:** `react-ui-gap-004`  
**Validator:** `Copilot-S05` / slot `S05`  
**Gate report:** `.codex-harness\runs\20260312-212307-react-ui-grpc-gap-closure\artifacts\react-ui-gap-004\ivb-gate-report.json`

Independent validation of the repaired repo-local startup path, the repo-local `SubProcessInterface` self-test server, the runtime target-selection path, and the live source-to-JSON-to-gRPC proof.

## Validation Commands Executed

- Re-read and cross-checked these packet-named surfaces against the current implementation: `docs\operators\react-grpc-ui-runbook.md`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`, `docs\architecture\self-test-subprocess-server.md`, `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`, `scripts\run-react-grpc-ui.ps1`, `tests\acceptance\react-grpc-ui-live.ps1`, `tests\acceptance\verify-self-test-server.ps1`, `src\GrpcBridge.Api\Endpoints\RuntimeEndpoints.cs`, `src\GrpcBridge.Api\Contracts\RuntimeContracts.cs`, `src\GrpcBridge.Api\appsettings.json`, `src\GrpcBridge.Api\appsettings.Development.json`, `ui\src\features\connection\GatewayTargetPanel.tsx`, and `ui\src\features\connection\connectionApi.ts`.
- `dotnet test src\SubProcessInterface.SelfTestServer.Tests\SubProcessInterface.SelfTestServer.Tests.csproj --verbosity minimal` -> passed (`4/4`).
- `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj --verbosity minimal` -> passed (`27/27`), including `RuntimeEndpointsTests` for runtime target `GET/PUT`, host/port validation, and TLS address formatting.
- `npm --prefix ui run test -- --run` -> passed (`UI shell foundation files verified.`).
- `pwsh -NoProfile -File tests\acceptance\verify-self-test-server.ps1 -Host localhost -Port 7179` -> passed with `selfTestServerStartedByScript=true`, `apiStartedByScript=true`, `grpcPortReachable=true`, `gatewayConnected=true`, `connectedClientsReturned=true`, `initOrderAccepted=true`, `changeTaskAccepted=true`, `reconnectAccepted=true`, `restartAccepted=true`, `toggleConsoleAccepted=true`, `toggleRtMessagesAccepted=true`, and `heartbeatReceived=true`.
- `pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UseLauncher -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173` -> passed with `/connection`, `/system-order`, and `/telemetry` all returning HTTP `200`.
- `pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs` -> passed with `grpcPortReachable=true`, `selfTestServerStartedByScript=true`, `apiStartedByScript=true`, `parserJsonVerified=true`, `gatewayConnected=true`, `initOrderAccepted=true`, `changeTaskAccepted=true`, `toggleConsoleAccepted=true`, and `heartbeatReceived=true`.

## Findings

- **Status:** **Pass**  
  **Gate / area:** Repo-local startup path and launcher fidelity  
  **Evidence:** `scripts\run-react-grpc-ui.ps1`, the operator runbook, and the live checklist all describe the same startup contract. The fresh `verify-ui-host.ps1 -UseLauncher` rerun proved the launcher path serves `/connection`, `/system-order`, and `/telemetry` with HTTP `200`.

- **Status:** **Pass**  
  **Gate / area:** Repo-local self-test server  
  **Evidence:** `verify-self-test-server.ps1` passed green on a fresh rerun, proving the server boots locally, the API can connect through the real gRPC contract, command endpoints succeed, connected clients are returned, and heartbeat streaming reaches the browser-safe SSE bridge.

- **Status:** **Pass**  
  **Gate / area:** Target configurability and default wiring  
  **Evidence:** `src\GrpcBridge.Api\appsettings.json` and `appsettings.Development.json` default the gateway to `localhost:7179`; `RuntimeEndpointsTests` passed in the fresh `GrpcBridge.Api` test run; `RuntimeEndpoints.cs`, `connectionApi.ts`, and `GatewayTargetPanel.tsx` expose the `GET/PUT /api/runtime/target` override path without code edits.

- **Status:** **Pass**  
  **Gate / area:** Live source-to-JSON-to-gRPC proof  
  **Evidence:** The exact packet acceptance command passed on a fresh rerun, proving parser JSON generation, gateway connection, `InitOrder`, `ChangeTask`, `ToggleConsole`, and heartbeat capture against the repo-local self-test server.

- **Status:** **Pass**  
  **Gate / area:** UI route evidence in relation to the exact live-proof command  
  **Evidence:** The exact `react-grpc-ui-live.ps1` rerun emitted the documented `uiRouteChecks 0/3` warning because no UI host was prestarted for that specific command. This is consistent with the checklist and evidence docs, and the route requirement was independently satisfied by the green launcher-based UI host proof.

## Root-Cause Analysis

The previously open gaps are closed. The repo now has a real repo-local self-test gRPC server, a launcher that can start the local acceptance stack, runtime defaults that target the self-test server, and a live-proof script that succeeds against a reachable local gRPC target.

The only warning observed on the fresh rerun was the expected UI-route warning from the exact `react-grpc-ui-live.ps1` command when the UI host is not already running. That warning is non-blocking by design and is already covered by the separate launcher-based route proof, so it does not indicate a reopened startup or live-proof defect.

## Immediate Follow-Up Actions

1. Close `react-ui-gap-004` with no reopen.
2. Do not reopen `react-ui-gap-003`, `react-ui-gap-005`, or `react-ui-gap-006`; the fresh validation evidence supports full closure.
