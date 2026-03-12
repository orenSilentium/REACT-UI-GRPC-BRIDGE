# React UI gRPC Gap Closure, Self-Test Server, and Live Proof Rerun

**Run Label:** `run:20260312-212307-react-ui-grpc-gap-closure`

## Context

The prior run `20260312-182507-react-ui-grpc-real-execution` produced the gateway, parser, UI surface, and live-proof harness, but it left one execution blocker unresolved: the repo had no reachable `SubProccessInterface` server for end-to-end self-testing.

This follow-up run keeps the completed UI-host fixes and expands scope in one bounded way:

1. keep the repo-local operator launch path real and working
2. add a repo-local **self-test** `SubProccessInterface` server implementation that uses the real proto and real runtime path for self-testing
3. let the UI and gateway target either the default repo-local self-test server or another operator-provided address
4. rerun live proof against that real self-test server path
5. rerun IVB

The self-test server is an acceptance/runtime aid for this repo. It is not a claim that the full upstream production server has been reimplemented.

## Closure gates

1. **Repo-local UI host gate:** the repo must provide a real local UI host command; build-only placeholder checks are not enough.
2. **Launcher fidelity gate:** `scripts\run-react-grpc-ui.ps1` and the operator runbook must match the actual repo commands.
3. **Self-test server gate:** the repo must provide a real `SubProccessInterface` server process that binds to the proto contract and supports the command and telemetry subset required by the acceptance flow.
4. **Target configurability gate:** the operator path must allow selecting host, port, and TLS settings, while defaulting to the repo-local self-test server for self-testing.
5. **Live-proof gate:** bead 3 closes only if the acceptance script reports `grpcPortReachable`, `gatewayConnected`, `initOrderAccepted`, `changeTaskAccepted`, `toggleConsoleAccepted`, and `heartbeatReceived` as `true`.
6. **Fail-closed runtime gate:** if the selected gRPC target is unavailable or the self-test server does not satisfy the expected command/stream behavior, the live-proof bead must stay open or return to queue with fresh evidence.
7. **Independent validation gate:** the final bead must be executed by a different agent that did not complete any earlier bead in this run.

## Phase 1 - Repo-local launch path repair

### Bead 1 - Add a real repo-local UI host and route smoke proof | Lane ui-host
- **Execution Mode:** execution
- **Goal:** Replace the placeholder UI runtime contract with a real repo-local UI host that serves the operator routes.
- **Why now:** IVB found that the repo advertises a local UI `dev` path that does not exist, which means the operator startup contract is currently false.
- **Design Ref:** Repo-local React host for operator routes
- **How (from design doc):** Add a real UI host command for the checked-in React surface, wire any missing host configuration files, and add a deterministic smoke script that proves `/connection`, `/system-order`, and `/telemetry` are reachable from a repo-local UI process.
- **Inputs:** `ui\package.json`, `ui\src\App.tsx`, `ui\src\app\router.tsx`, `ui\src\components\OperatorShell.tsx`, `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Target files:** `ui\package.json`, `ui\vite.config.ts`, `ui\index.html`, `ui\tsconfig.json`, `tests\acceptance\verify-ui-host.ps1`
- **Acceptance:** The repo exposes a real UI host command, the UI process serves the operator routes locally, and the smoke script proves the route host without relying on a manual browser session.
- **Outputs:** `ui\package.json`, `ui\vite.config.ts`, `ui\index.html`, `ui\tsconfig.json`, `tests\acceptance\verify-ui-host.ps1`, `docs\operators\react-grpc-ui-runbook.md`
- **Tests:** `pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173`
- **Docs:** `docs\operators\react-grpc-ui-runbook.md`
- **Blockers:** none
- **Labels:** bead, lane-ui-host, react, execution

### Bead 2 - Align launcher, live checklist, and runbook with the real startup path | Lane operator
- **Execution Mode:** execution
- **Goal:** Make the launcher, runbook, and live-proof harness use the same real startup path and record UI route evidence consistently.
- **Why now:** Once the repo can host the UI locally, every operator-facing command and checklist must point to that exact path or the acceptance contract stays ambiguous.
- **Design Ref:** Unified startup and acceptance path for API + UI runtime
- **How (from design doc):** Update `scripts\run-react-grpc-ui.ps1`, `tests\acceptance\react-grpc-ui-live.ps1`, and the operator docs so they all reflect the actual repo-local UI host command, API launch behavior, and route-reachability checks.
- **Inputs:** Bead 1, `scripts\run-react-grpc-ui.ps1`, `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\operators\react-grpc-ui-runbook.md`, `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Target files:** `scripts\run-react-grpc-ui.ps1`, `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\operators\react-grpc-ui-runbook.md`
- **Acceptance:** The launcher starts the documented API and UI processes, the acceptance harness records route reachability through the real startup path, and the docs no longer advertise broken commands.
- **Outputs:** `scripts\run-react-grpc-ui.ps1`, `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\operators\react-grpc-ui-runbook.md`
- **Tests:** `pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UseLauncher -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173`
- **Docs:** `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\operators\react-grpc-ui-runbook.md`
- **Blockers:** Bead 1
- **Labels:** bead, lane-operator, runbook, execution

## Phase 2 - Repo-local self-test runtime

### Bead 5 - Build a repo-local SubProccessInterface self-test server | Lane self-test-server
- **Execution Mode:** execution
- **Goal:** Add a real repo-local `SubProccessInterface` gRPC server that supports the subset of commands and streaming needed for self-testing the UI and gateway.
- **Why now:** The live-proof bead is blocked because the repo has no reachable upstream server. A repo-local self-test server removes that blocker while preserving the real gRPC transport and proto contract.
- **Design Ref:** Repo-local self-test server for `SubProccessInterface`
- **How (from design doc):** Implement a .NET gRPC server using `Info\greeter.proto` that supports `GetConnectedClients`, `InitOrder`, `ChangeTask`, `Reconnect`, `Restart`, `ToggleConsole`, `ToggleRT_Message`, and `GetHeartBeat` with deterministic in-memory state suitable for acceptance and operator self-testing.
- **Inputs:** `Info\README.md`, `Info\greeter.proto`, Beads 1, 2
- **Target files:** `src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj`, `src\SubProcessInterface.SelfTestServer\Program.cs`, `src\SubProcessInterface.SelfTestServer\Services\SubProcessInterfaceService.cs`, `tests\acceptance\verify-self-test-server.ps1`
- **Acceptance:** The self-test server starts locally, listens on the configured host/port, responds successfully to the gateway command subset, returns a connected-clients payload, accepts `InitOrder` JSON, and emits heartbeat frames that the gateway can stream to the browser.
- **Outputs:** `src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj`, `src\SubProcessInterface.SelfTestServer\Program.cs`, `src\SubProcessInterface.SelfTestServer\Services\SubProcessInterfaceService.cs`, `src\SubProcessInterface.SelfTestServer\State\SelfTestRuntimeState.cs`, `src\SubProcessInterface.SelfTestServer.Tests\SubProcessInterface.SelfTestServer.Tests.csproj`, `src\SubProcessInterface.SelfTestServer.Tests\SelfTestServerBehaviorTests.cs`, `tests\acceptance\verify-self-test-server.ps1`, `docs\architecture\self-test-subprocess-server.md`
- **Tests:** `dotnet test src\SubProcessInterface.SelfTestServer.Tests\SubProcessInterface.SelfTestServer.Tests.csproj && pwsh -NoProfile -File tests\acceptance\verify-self-test-server.ps1 -Host localhost -Port 7179`
- **Docs:** `docs\architecture\self-test-subprocess-server.md`
- **Blockers:** Beads 1, 2
- **Labels:** bead, lane-self-test-server, grpc, execution

### Bead 6 - Add target selection and default self-test wiring across API and UI | Lane target-selection
- **Execution Mode:** execution
- **Goal:** Let operators select the target server address while defaulting the repo to the self-test server for local acceptance.
- **Why now:** The self-test server only solves the blocker if the real runtime path can target it by default and still allow switching to another host/port when needed.
- **Design Ref:** Configurable gateway target with repo-local self-test default
- **How (from design doc):** Extend the gateway and UI runtime flow so host, port, and TLS settings can be viewed and changed through the operator path, with defaults pointing at the repo-local self-test server and launch scripts starting that server automatically for local use.
- **Inputs:** Beads 1, 2, 5, `src\GrpcBridge.Api\Program.cs`, `ui\src\features\connection\ConnectionPanel.tsx`, `scripts\run-react-grpc-ui.ps1`
- **Target files:** `src\GrpcBridge.Api\Endpoints\RuntimeEndpoints.cs`, `src\GrpcBridge.Api\Contracts\RuntimeContracts.cs`, `ui\src\features\connection\GatewayTargetPanel.tsx`, `ui\src\features\connection\connectionApi.ts`, `scripts\run-react-grpc-ui.ps1`
- **Acceptance:** The local launcher starts the self-test server plus API plus UI, the runtime defaults point to the self-test server, and operators can override the target address without code edits.
- **Outputs:** `src\GrpcBridge.Api\Endpoints\RuntimeEndpoints.cs`, `src\GrpcBridge.Api\Contracts\RuntimeContracts.cs`, `src\GrpcBridge.Api\Tests\RuntimeEndpointsTests.cs`, `ui\src\features\connection\GatewayTargetPanel.tsx`, `ui\src\features\connection\GatewayTargetPanel.test.tsx`, `ui\src\features\connection\connectionApi.ts`, `scripts\run-react-grpc-ui.ps1`, `docs\operators\react-grpc-ui-runbook.md`, `docs\acceptance\react-grpc-ui-live-checklist.md`
- **Tests:** `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj && npm --prefix ui run test -- --run && pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UseLauncher -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173`
- **Docs:** `docs\operators\react-grpc-ui-runbook.md`, `docs\acceptance\react-grpc-ui-live-checklist.md`
- **Blockers:** Beads 2, 5
- **Labels:** bead, lane-target-selection, runtime, execution

## Phase 3 - Real live proof rerun

### Bead 3 - Rerun the full live source-to-JSON-to-gRPC proof | Lane live-proof
- **Execution Mode:** execution
- **Goal:** Produce a real green end-to-end proof against a reachable `SubProccessInterface` target.
- **Why now:** The previous run proved the parser and gateway path but could not prove the live gRPC roundtrip because no server was reachable. The self-test server and target-selection wiring now provide a repo-local default target for this proof.
- **Design Ref:** Full live acceptance of the operator UI, gateway, parser, and selected gRPC server
- **How (from design doc):** Run the acceptance harness against the repo-local self-test server by default, or another operator-selected target if provided; verify parse-to-JSON, connect the gateway, submit `InitOrder`, execute `ChangeTask` and `ToggleConsole`, capture the first heartbeat payload, and record UI route reachability from the real local host.
- **Inputs:** Beads 1, 2, 5, 6, `Info\README.md`, `Info\greeter.proto`, `Info\SystemOrder.cs`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Target files:** `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Acceptance:** The acceptance script exits green and records `grpcPortReachable=true`, `gatewayConnected=true`, `initOrderAccepted=true`, `changeTaskAccepted=true`, `toggleConsoleAccepted=true`, `heartbeatReceived=true`, plus route checks or operator observations for `/connection`, `/system-order`, and `/telemetry`.
- **Outputs:** `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Tests:** `pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs`
- **Docs:** `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Blockers:** Beads 1, 2, 5, 6
- **Labels:** bead, lane-live-proof, acceptance, execution

## Phase 4 - Independent validation

### Bead 4 - Independent validation of the gap-closure rerun | Lane ivb
- **Execution Mode:** execution
- **Goal:** Re-validate the repaired launch path, the self-test server, the target-selection path, and the live gRPC proof before final closure.
- **Why now:** The prior IVB found the exact remaining gaps, so this run must end with a fresh validator checking that they are actually closed.
- **Design Ref:** Independent validation of repo-local startup repair and live proof completion
- **How (from design doc):** This bead must be executed by a different agent and must not have run any prior bead in this run. Re-read the updated runbook, launcher, self-test server docs, target-selection behavior, and live-proof evidence; then rerun the closure checks and reopen bead 3, 5, or 6 if the startup path, self-test server, or live gRPC proof is incomplete.
- **Inputs:** Bead 3, Bead 5, Bead 6, `docs\operators\react-grpc-ui-runbook.md`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`, `docs\architecture\self-test-subprocess-server.md`, `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Target files:** `docs\validation\IVB_REACT_UI_GRPC_GAP_CLOSURE_REPORT.md`
- **Acceptance:** The validator either records a clean closure with rerun evidence or explicitly reopens the unresolved bead.
- **Outputs:** `docs\validation\IVB_REACT_UI_GRPC_GAP_CLOSURE_REPORT.md`
- **Tests:** `doc-only, no test`
- **Docs:** `docs\validation\IVB_REACT_UI_GRPC_GAP_CLOSURE_REPORT.md`
- **Blockers:** Beads 3, 5, 6
- **Labels:** bead, ivb, independent-validation, lane-ivb, execution
