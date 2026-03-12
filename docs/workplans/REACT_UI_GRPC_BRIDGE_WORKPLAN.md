# React UI for gRPC Control and SystemOrder JSON Bridge

**Run Label:** `run:20260312-182507-react-ui-grpc-real-execution`

## Problem and approach

Build a real operator-facing React UI that can read and control the `SubProccessInterface` gRPC server defined by `Info\greeter.proto`.

The browser must not talk to native gRPC directly. The production boundary is:

- React + TypeScript frontend for operator workflows
- ASP.NET Core gateway that owns the native gRPC client, streaming session, and control commands
- Roslyn-based SystemOrder source parser that converts C# source such as `Info\SystemOrder.cs` into a canonical JSON payload suitable for `InitOrder`

The plan below is execution-first. It avoids fake transport layers, fake server behavior, and placeholder UI shells that cannot be exercised through the real control path.

## Execution gates

1. **Transport boundary gate:** browser traffic reaches the gRPC server only through the ASP.NET Core gateway; no direct browser-native gRPC assumption is left in code or docs.
2. **Parser fidelity gate:** `Info\SystemOrder.cs` produces deterministic JSON with explicit handling for unresolved external symbols instead of silent guessing.
3. **Control coverage gate:** connect, reconnect, init order, task change, restart, toggle console, toggle RT messages, and connected-clients read path are all reachable through the real gateway and UI.
4. **Telemetry continuity gate:** heartbeat and signal streaming surface connected, stale, and disconnected states with observable operator feedback.
5. **Operator workflow gate:** an operator can paste or upload C# source, inspect the parsed JSON, initialize the system, and observe live status without leaving the UI.
6. **Live proof gate:** the full source-to-JSON-to-gRPC roundtrip is proven against a real gRPC server using `Info\SystemOrder.cs`.
7. **Independent validation gate:** the last bead must be executed by a different agent that did not complete any earlier bead in this run.

## Closure rules

- No fake gRPC server is allowed for final acceptance.
- No mock-only bridge service, placeholder control panel, or doc-only completion is allowed for any code bead.
- Beads close only after their listed tests pass and the resulting surface is reachable from the real runtime path.

## Phase 1 - Real runtime foundation

### Bead 1 - Create the executable runtime skeleton | Lane platform
- **Execution Mode:** execution
- **Goal:** Create the real project skeleton for the backend gateway and React frontend so later beads build on working runtime assets instead of placeholder docs.
- **Why now:** Every downstream implementation bead needs a compilable host, package manifests, and proto placement that reflect the final production boundary.
- **Design Ref:** ASP.NET Core gateway + React operator UI with native gRPC owned by the server tier
- **How (from design doc):** Create a .NET solution for the gateway, add the proto as a generated client input, scaffold the React TypeScript app, and wire the minimum startup/runtime configuration needed to build both surfaces without inventing fake business behavior.
- **Inputs:** `Info\README.md`, `Info\greeter.proto`
- **Target files:** `src\GrpcControl.sln`, `src\GrpcBridge.Api\GrpcBridge.Api.csproj`, `src\GrpcBridge.Api\Program.cs`, `ui\package.json`, `ui\src\main.tsx`
- **Acceptance:** The backend project builds, the frontend builds, proto generation is wired into the backend project, and the repo has a clear runtime entry point for both surfaces.
- **Outputs:** `src\GrpcControl.sln`, `src\GrpcBridge.Api\GrpcBridge.Api.csproj`, `src\GrpcBridge.Api\Program.cs`, `ui\package.json`, `ui\src\main.tsx`, `ui\src\App.tsx`, `docs\architecture\react-grpc-runtime.md`
- **Tests:** `dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj && npm --prefix ui run build`
- **Docs:** `docs\architecture\react-grpc-runtime.md`
- **Blockers:** none
- **Labels:** bead, lane-platform, runtime, execution

### Bead 2 - Implement the native gRPC gateway session core | Lane gateway
- **Execution Mode:** execution
- **Goal:** Build the server-side connection/session layer that owns the native `SubProccessInterface` client lifecycle and command execution.
- **Why now:** Real control and streaming behavior must be centralized before API or UI work can safely target it.
- **Design Ref:** Gateway-owned gRPC session and command orchestration
- **How (from design doc):** Generate the gRPC client from `Info\greeter.proto`, implement a session manager for connect/reconnect/disconnect state, and expose typed command methods for `ChangeTask`, `Reconnect`, `Restart`, `ToggleConsole`, `ToggleRT_Message`, and `GetConnectedClients` with explicit error propagation.
- **Inputs:** Bead 1, `Info\README.md`, `Info\greeter.proto`
- **Target files:** `src\GrpcBridge.Api\Services\SubProcessSession.cs`, `src\GrpcBridge.Api\Services\GrpcCommandClient.cs`, `src\GrpcBridge.Api\Models\ConnectionState.cs`, `src\GrpcBridge.Api.Tests\ConnectionStateTests.cs`
- **Acceptance:** The gateway can create and own a channel/session, surface connection state transitions, and expose real command-entry methods without hiding failures behind broad fallbacks.
- **Outputs:** `src\GrpcBridge.Api\Services\SubProcessSession.cs`, `src\GrpcBridge.Api\Services\GrpcCommandClient.cs`, `src\GrpcBridge.Api\Models\ConnectionState.cs`, `src\GrpcBridge.Api\Tests\ConnectionStateTests.cs`, `docs\architecture\grpc-session-lifecycle.md`
- **Tests:** `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj`
- **Docs:** `docs\architecture\grpc-session-lifecycle.md`
- **Blockers:** Bead 1
- **Labels:** bead, lane-gateway, grpc, execution

### Bead 3 - Build the SystemOrder source parser and canonical JSON model | Lane parser
- **Execution Mode:** execution
- **Goal:** Convert C# SystemOrder source into a deterministic JSON representation that the gateway can submit through `InitOrder`.
- **Why now:** The parser is the core bridge between the user-authored source file and the live control workflow.
- **Design Ref:** Roslyn-based C# source-to-JSON contract for SystemOrder and nested types
- **How (from design doc):** Implement a Roslyn parser that reads `Info\SystemOrder.cs`, captures properties, nested object shapes, defaults, and relevant attributes, and emits canonical JSON. When referenced external symbols cannot be resolved from the supplied sources, the parser must mark them explicitly instead of guessing.
- **Inputs:** Bead 1, `Info\SystemOrder.cs`
- **Target files:** `src\SystemOrder.SourceModel\SystemOrderSourceParser.cs`, `src\SystemOrder.SourceModel\Dtos\SystemOrderSchema.cs`, `src\SystemOrder.SourceModel.Tests\SystemOrderSourceParserTests.cs`, `src\SystemOrder.SourceModel.Tests\TestData\system-order.expected.json`
- **Acceptance:** Parsing `Info\SystemOrder.cs` yields deterministic JSON, nested types are preserved, default values are carried through where discoverable, and unresolved external enum/type references are represented explicitly.
- **Outputs:** `src\SystemOrder.SourceModel\SystemOrder.SourceModel.csproj`, `src\SystemOrder.SourceModel\SystemOrderSourceParser.cs`, `src\SystemOrder.SourceModel\Dtos\SystemOrderSchema.cs`, `src\SystemOrder.SourceModel.Tests\SystemOrder.SourceModel.Tests.csproj`, `src\SystemOrder.SourceModel.Tests\SystemOrderSourceParserTests.cs`, `src\SystemOrder.SourceModel.Tests\TestData\system-order.expected.json`, `docs\contracts\system-order-json-contract.md`
- **Tests:** `dotnet test src\SystemOrder.SourceModel.Tests\SystemOrder.SourceModel.Tests.csproj`
- **Docs:** `docs\contracts\system-order-json-contract.md`
- **Blockers:** Bead 1
- **Labels:** bead, lane-parser, roslyn, execution

### Bead 4 - Expose parse and control HTTP APIs through the gateway | Lane api
- **Execution Mode:** execution
- **Goal:** Publish the real browser-facing HTTP API for connection management, SystemOrder parsing, order initialization, and command execution.
- **Why now:** The frontend needs stable runtime endpoints, not direct access to backend internals.
- **Design Ref:** Browser contract for command and initialization workflows
- **How (from design doc):** Add backend endpoints for parsing uploaded or pasted C# source, initializing the system through `InitOrder`, changing task, reconnecting, restarting, toggling console visibility, toggling RT messages, and reading connected clients. Use typed request/response DTOs and consistent error payloads.
- **Inputs:** Beads 2, 3, `Info\README.md`, `Info\greeter.proto`, `Info\SystemOrder.cs`
- **Target files:** `src\GrpcBridge.Api\Endpoints\SystemOrderEndpoints.cs`, `src\GrpcBridge.Api\Endpoints\CommandEndpoints.cs`, `src\GrpcBridge.Api\Contracts\ConnectionContracts.cs`, `src\GrpcBridge.Api\Contracts\SystemOrderContracts.cs`
- **Acceptance:** Every required control path is callable through HTTP, `InitOrder` accepts parser output without manual reshaping, and error states are observable to the UI.
- **Outputs:** `src\GrpcBridge.Api\Endpoints\SystemOrderEndpoints.cs`, `src\GrpcBridge.Api\Endpoints\CommandEndpoints.cs`, `src\GrpcBridge.Api\Contracts\ConnectionContracts.cs`, `src\GrpcBridge.Api\Contracts\SystemOrderContracts.cs`, `src\GrpcBridge.Api\Tests\CommandEndpointsTests.cs`, `docs\contracts\gateway-http-contract.md`
- **Tests:** `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj`
- **Docs:** `docs\contracts\gateway-http-contract.md`
- **Blockers:** Beads 2, 3
- **Labels:** bead, lane-api, gateway, execution

### Bead 5 - Bridge heartbeat and signal streaming to the browser | Lane stream
- **Execution Mode:** execution
- **Goal:** Deliver real-time heartbeat and compact signal data from the gRPC server to the browser through a browser-safe streaming transport.
- **Why now:** Read-only monitoring is a first-class requirement, and it must be wired through the same production gateway as the control path.
- **Design Ref:** Gateway-owned streaming bridge for `GetHeartBeat` and signal updates
- **How (from design doc):** Implement a server-side streaming bridge that subscribes to the gRPC heartbeat stream, translates heartbeat payloads into browser DTOs, exposes streaming over a browser-safe transport such as SSE, and carries explicit stale/disconnected state when the server stream drops or pauses.
- **Inputs:** Bead 2, `Info\README.md`, `Info\greeter.proto`
- **Target files:** `src\GrpcBridge.Api\Services\HeartbeatStreamService.cs`, `src\GrpcBridge.Api\Endpoints\StreamEndpoints.cs`, `src\GrpcBridge.Api\Contracts\HeartbeatContracts.cs`, `src\GrpcBridge.Api\Tests\HeartbeatMappingTests.cs`
- **Acceptance:** The browser-facing stream surfaces heartbeat data, connected/stale/disconnected state, and enough signal information to support the operator dashboard without inventing fake telemetry.
- **Outputs:** `src\GrpcBridge.Api\Services\HeartbeatStreamService.cs`, `src\GrpcBridge.Api\Endpoints\StreamEndpoints.cs`, `src\GrpcBridge.Api\Contracts\HeartbeatContracts.cs`, `src\GrpcBridge.Api\Tests\HeartbeatMappingTests.cs`, `docs\architecture\heartbeat-stream-bridge.md`
- **Tests:** `dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj`
- **Docs:** `docs\architecture\heartbeat-stream-bridge.md`
- **Blockers:** Bead 2
- **Labels:** bead, lane-stream, telemetry, execution

### Bead 6 - Create the React shell and shared client foundation | Lane ui-core
- **Execution Mode:** execution
- **Goal:** Build the real React shell, route structure, and shared API/notification state that all operator features will sit on top of.
- **Why now:** The UI feature beads need a consistent runtime host, not isolated pages or placeholder components.
- **Design Ref:** Operator shell for connection, order, and telemetry workflows
- **How (from design doc):** Add the application shell, route layout, shared query and mutation utilities, error notification surface, and browser client modules for the gateway HTTP and stream contracts without introducing fake data sources.
- **Inputs:** Bead 1, `Info\README.md`
- **Target files:** `ui\src\App.tsx`, `ui\src\app\router.tsx`, `ui\src\app\queryClient.ts`, `ui\src\components\OperatorShell.tsx`, `ui\src\services\gatewayClient.ts`
- **Acceptance:** The React app has a real routed shell, shared API client foundation, and explicit loading/error state plumbing ready for feature-specific panels.
- **Outputs:** `ui\src\App.tsx`, `ui\src\app\router.tsx`, `ui\src\app\queryClient.ts`, `ui\src\components\OperatorShell.tsx`, `ui\src\services\gatewayClient.ts`, `ui\src\services\streamClient.ts`, `ui\README.md`
- **Tests:** `npm --prefix ui run test -- --run && npm --prefix ui run build`
- **Docs:** `ui\README.md`
- **Blockers:** Bead 1
- **Labels:** bead, lane-ui-core, react, execution

## Phase 2 - Operator workflows in parallel

### Bead 7 - Implement the React connection and control workspace | Lane ui-control
- **Execution Mode:** execution
- **Goal:** Let operators connect to the gateway, inspect connection state, manage clients, and invoke core control commands from the browser.
- **Why now:** The command path must be operator-usable, not merely backend-complete.
- **Design Ref:** Browser control workspace for connection and command flows
- **How (from design doc):** Add React panels for connect/disconnect status, connected-clients display, task changes, reconnect, restart, toggle console, and toggle RT messages, all backed by the real gateway contracts and explicit operator feedback.
- **Inputs:** Beads 4, 6
- **Target files:** `ui\src\features\connection\ConnectionPanel.tsx`, `ui\src\features\controls\ControlPanel.tsx`, `ui\src\features\clients\ClientsPanel.tsx`, `ui\src\features\connection\connectionApi.ts`
- **Acceptance:** Operators can perform the defined control actions from the UI, see success and failure states, and understand whether the session is connected, stale, or disconnected.
- **Outputs:** `ui\src\features\connection\ConnectionPanel.tsx`, `ui\src\features\controls\ControlPanel.tsx`, `ui\src\features\clients\ClientsPanel.tsx`, `ui\src\features\connection\connectionApi.ts`, `ui\src\features\connection\ConnectionPanel.test.tsx`, `docs\operators\react-control-workspace.md`
- **Tests:** `npm --prefix ui run test -- --run`
- **Docs:** `docs\operators\react-control-workspace.md`
- **Blockers:** Beads 4, 6
- **Labels:** bead, lane-ui-control, react, execution

### Bead 8 - Implement the React SystemOrder source-to-JSON workflow | Lane ui-order
- **Execution Mode:** execution
- **Goal:** Let operators paste or upload C# source, inspect the parsed JSON, and initialize the backend from that JSON without leaving the UI.
- **Why now:** This is the highest-value workflow that connects the source parser to actual system control.
- **Design Ref:** Source import, JSON review, and init-order workflow
- **How (from design doc):** Add a UI workflow for source upload or paste, parser invocation, JSON inspection, parse-error visibility, and `InitOrder` submission through the gateway using the canonical JSON contract.
- **Inputs:** Beads 3, 4, 6, `Info\SystemOrder.cs`
- **Target files:** `ui\src\features\systemOrder\SystemOrderImportPanel.tsx`, `ui\src\features\systemOrder\SystemOrderJsonView.tsx`, `ui\src\features\systemOrder\systemOrderApi.ts`, `ui\src\features\systemOrder\useSystemOrderParser.ts`
- **Acceptance:** An operator can load `Info\SystemOrder.cs`, review the resulting JSON, understand parse failures, and send an init request through the gateway with no manual file rewriting.
- **Outputs:** `ui\src\features\systemOrder\SystemOrderImportPanel.tsx`, `ui\src\features\systemOrder\SystemOrderJsonView.tsx`, `ui\src\features\systemOrder\systemOrderApi.ts`, `ui\src\features\systemOrder\useSystemOrderParser.ts`, `ui\src\features\systemOrder\SystemOrderImportPanel.test.tsx`, `docs\operators\react-system-order-flow.md`
- **Tests:** `npm --prefix ui run test -- --run`
- **Docs:** `docs\operators\react-system-order-flow.md`
- **Blockers:** Beads 3, 4, 6
- **Labels:** bead, lane-ui-order, react, execution

### Bead 9 - Implement the React telemetry dashboard | Lane ui-telemetry
- **Execution Mode:** execution
- **Goal:** Show live heartbeat and signal information with operator-friendly status, not raw transport output.
- **Why now:** Monitoring is the read half of the read/control brief and must prove the streaming path is useful.
- **Design Ref:** Browser telemetry dashboard for heartbeat and signal visibility
- **How (from design doc):** Add a dashboard that consumes the browser-safe stream, displays heartbeat fields and signal summaries, and makes connected, stale, and disconnected states explicit without hiding missing data.
- **Inputs:** Beads 5, 6
- **Target files:** `ui\src\features\telemetry\HeartbeatDashboard.tsx`, `ui\src\features\telemetry\SignalCharts.tsx`, `ui\src\features\telemetry\useHeartbeatStream.ts`, `ui\src\features\telemetry\telemetryModels.ts`
- **Acceptance:** The UI shows live telemetry, handles stream loss cleanly, and makes the system state understandable enough for operator control decisions.
- **Outputs:** `ui\src\features\telemetry\HeartbeatDashboard.tsx`, `ui\src\features\telemetry\SignalCharts.tsx`, `ui\src\features\telemetry\useHeartbeatStream.ts`, `ui\src\features\telemetry\HeartbeatDashboard.test.tsx`, `docs\operators\react-telemetry-dashboard.md`
- **Tests:** `npm --prefix ui run test -- --run && npm --prefix ui run build`
- **Docs:** `docs\operators\react-telemetry-dashboard.md`
- **Blockers:** Beads 5, 6
- **Labels:** bead, lane-ui-telemetry, react, execution

## Phase 3 - Integration and live proof

### Bead 10 - Wire the integrated runtime, configuration, and operator runbook | Lane integration
- **Execution Mode:** execution
- **Goal:** Join the backend and frontend into one runnable operator surface with stable configuration and documented startup flow.
- **Why now:** Separate verticals are not enough; the repo must offer one coherent path to run the gateway and UI together.
- **Design Ref:** Integrated runtime path for local operator use
- **How (from design doc):** Finalize environment-driven configuration for gRPC host, ports, and timeouts, add a repo-level launch script, complete CORS and stream wiring, and document the exact local run flow for backend and frontend.
- **Inputs:** Beads 4, 5, 7, 8, 9
- **Target files:** `src\GrpcBridge.Api\appsettings.json`, `src\GrpcBridge.Api\appsettings.Development.json`, `ui\.env.example`, `scripts\run-react-grpc-ui.ps1`, `docs\operators\react-grpc-ui-runbook.md`
- **Acceptance:** A developer can start the full stack from the repo, configure the real gRPC target without code edits, and reach the connection, order, and telemetry workflows from one operator shell.
- **Outputs:** `src\GrpcBridge.Api\appsettings.json`, `src\GrpcBridge.Api\appsettings.Development.json`, `ui\.env.example`, `scripts\run-react-grpc-ui.ps1`, `docs\operators\react-grpc-ui-runbook.md`
- **Tests:** `dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj && npm --prefix ui run build`
- **Docs:** `docs\operators\react-grpc-ui-runbook.md`
- **Blockers:** Beads 4, 5, 7, 8, 9
- **Labels:** bead, lane-integration, runtime, execution

### Bead 11 - Prove the live source-to-JSON-to-gRPC workflow | Lane live-proof
- **Execution Mode:** execution
- **Goal:** Prove the full end-to-end path against a real gRPC server with the sample `SystemOrder` source.
- **Why now:** This is the strongest gate that confirms the design and implementation are real, not merely locally compilable.
- **Design Ref:** Live end-to-end acceptance of the browser, gateway, parser, and gRPC system
- **How (from design doc):** Run the backend and UI against the real gRPC server, use `Info\SystemOrder.cs` as the source input, verify parse-to-JSON output, call `InitOrder`, exercise task change and at least one control command, and confirm that live telemetry remains visible through the operator surface.
- **Inputs:** Beads 2, 3, 4, 5, 7, 8, 9, 10, `Info\SystemOrder.cs`
- **Target files:** `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Acceptance:** The acceptance script and evidence show a real server connection, successful source parsing, successful init-order submission, at least one successful task or control mutation, and a live heartbeat visible in the UI.
- **Outputs:** `tests\acceptance\react-grpc-ui-live.ps1`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Tests:** `pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs`
- **Docs:** `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Blockers:** Beads 2, 3, 4, 5, 7, 8, 9, 10
- **Labels:** bead, lane-live-proof, acceptance, execution

## Phase 4 - Independent validation

### Bead 12 - Independent validation of the live bridge workflow | Lane ivb
- **Execution Mode:** execution
- **Goal:** Independently validate the completed operator workflow and reopen anything that does not meet the gates above.
- **Why now:** The run must close with fresh validation from an agent that did not complete any prior bead.
- **Design Ref:** Independent validation of the live React UI + gateway + parser delivery
- **How (from design doc):** This bead must be executed by a different agent and must not have run any prior bead in this run. Re-read `Info\README.md`, `Info\greeter.proto`, `Info\SystemOrder.cs`, the final operator docs, and the live-proof evidence; then rerun the live acceptance flow, verify the no-fake-runtime rule, and reopen any bead whose outputs or acceptance evidence are incomplete.
- **Inputs:** Bead 11, `Info\README.md`, `Info\greeter.proto`, `Info\SystemOrder.cs`, `docs\operators\react-grpc-ui-runbook.md`, `docs\acceptance\react-grpc-ui-live-checklist.md`, `docs\acceptance\react-grpc-ui-live-evidence.md`
- **Target files:** `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Acceptance:** The validator either records a clean pass with re-run evidence or reopens the exact beads that failed a named execution gate.
- **Outputs:** `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Tests:** `doc-only, no test`
- **Docs:** `docs\validation\IVB_REACT_UI_GRPC_EXECUTION_REPORT.md`
- **Blockers:** Bead 11
- **Labels:** bead, ivb, independent-validation, lane-ivb, execution
