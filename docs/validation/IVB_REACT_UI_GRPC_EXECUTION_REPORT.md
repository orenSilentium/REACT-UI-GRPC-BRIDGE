# IVB React UI gRPC Execution Report

**Run ID:** `20260312-182507-react-ui-grpc-real-execution`  
**Issue:** `react-ui-real-012`  
**Validator:** `Copilot-S12` / slot `S12`  
**Gate report:** `.codex-harness\runs\20260312-182507-react-ui-grpc-real-execution\artifacts\react-ui-real-012\ivb-gate-report.json`

## Validation Commands Executed

- `dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj` -> passed, 0 warnings / 0 errors.
- `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj --no-build -verbosity:quiet` -> passed, 20/20.
- `dotnet test src\SystemOrder.SourceModel.Tests\SystemOrder.SourceModel.Tests.csproj --no-build -verbosity:quiet` -> passed, 3/3.
- `npm --prefix ui run build` -> passed (`React shell scaffold verified.`).
- `npm --prefix ui run test -- --run` -> passed (`UI shell foundation files verified.`).
- `Test-NetConnection -ComputerName localhost -Port 7179 | Select-Object ComputerName, RemotePort, TcpTestSucceeded` -> `TcpTestSucceeded = False`.
- `npm --prefix ui run dev -- --host localhost --port 5173` -> failed with `npm error Missing script: "dev"`.
- `pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs` -> failed at `POST http://localhost:5067/api/connection/connect` with HTTP `502` / `grpc_connect_failed` after proving runtime configuration and parser JSON.

## Findings

- **Status:** **Pass**  
  **Gate / area:** No-fake-runtime rule  
  **Evidence:** `src\GrpcBridge.Api\Endpoints\CommandEndpoints.cs` returns `502 grpc_connect_failed` when the gRPC bridge cannot connect, and `src\GrpcBridge.Api\Services\SubProcessSession.cs` only marks the session connected after a real `GetConnectedClients` call succeeds. The IVB rerun reproduced that exact failure mode instead of falling back to any local or mock runtime.

- **Status:** **Open gap**  
  **Gate / area:** `react-ui-real-011` live-proof acceptance  
  **Evidence:** The acceptance rerun emitted `grpcPortReachable: false`, `parserJsonVerified: true`, `gatewayConnected: false`, `initOrderAccepted: false`, `changeTaskAccepted: false`, `toggleConsoleAccepted: false`, and `heartbeatReceived: false`. The failure was `Request 'POST http://localhost:5067/api/connection/connect' returned unexpected status 502` with `grpc_connect_failed` / `GetConnectedClients` `Unavailable`.

- **Status:** **Open gap**  
  **Gate / area:** `react-ui-real-010` operator runbook completeness  
  **Evidence:** `docs\operators\react-grpc-ui-runbook.md` and `scripts\run-react-grpc-ui.ps1` both direct operators to `npm --prefix ui run dev -- --host localhost --port 5173`, but `ui\package.json` does not define a `dev` script. The IVB rerun reproduced the exact failure: `npm error Missing script: "dev"`.

## Root-Cause Analysis

The underlying bridge implementation does fail closed against the real gRPC dependency, which satisfies the no-fake-runtime requirement. The blocker for bead `react-ui-real-011` is environmental and contractual: no real `SubProccessInterface` server was listening on `localhost:7179`, so the required live connection, control mutations, heartbeat stream, and UI telemetry proof never occurred.

A separate documentation and product gap remains in bead `react-ui-real-010`: the repo does not currently provide the UI dev command that the runbook and launcher script advertise. That means the bead-10 acceptance statement (`start the full stack from the repo ... from one operator shell`) is not currently met by the checked-in operator path, even before the missing live gRPC server is addressed.

## Immediate Follow-Up Actions

1. Reopen `react-ui-real-010` and fix the operator launch path: either add a real repo-local UI `dev` command plus any missing wiring, or correct the runbook and launcher script to state the external UI-host prerequisite explicitly and remove the broken command.
2. Reopen `react-ui-real-011` and rerun the live proof only once a real `SubProccessInterface` gRPC server is reachable at the target host and port.
3. After those remediations, rerun IVB bead `react-ui-real-012` to capture a fresh acceptance rerun and final closure decision.
