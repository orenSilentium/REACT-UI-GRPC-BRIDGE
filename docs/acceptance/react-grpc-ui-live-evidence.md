# React gRPC UI live proof evidence

## Session status (Copilot-S01, 2026-03-12, gap-closure run)

**UI host gap: CLOSED** (bead react-ui-gap-001+002). `verify-ui-host.ps1` now starts the repo-local Vite dev server and proves all three operator routes return HTTP 200.

**Live gRPC proof: ENVIRONMENT-BLOCKED.** Port `localhost:7179` is not reachable. The acceptance harness was run with fresh evidence: parser verified, API launched, gRPC connect failed with `502 grpc_connect_failed`. Bead 3 must remain open until a real `SubProccessInterface` gRPC server is available.

> **Re-assignment note (2026-03-12T21:48 UTC+2):** Bead 3 was returned to queue and re-assigned to Copilot-S01. Re-confirmed `localhost:7179` TCP unreachable before any further test run. No environmental change; returning to queue again. No new test run needed — the evidence from the prior assignment stands.

---

## Session evidence — Copilot-S01 (bead react-ui-gap-003, gap-closure run, 2026-03-12)

### UI host smoke proof (beads 1+2 closure gate)

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173
```

Result: **PASSED** — all three operator routes served by the repo-local Vite dev server:

| Route | Status |
|---|---|
| `/connection` | HTTP 200 ✅ |
| `/system-order` | HTTP 200 ✅ |
| `/telemetry` | HTTP 200 ✅ |

### Live target probe

```
Port 7179 NOT REACHABLE (timeout)
```

No real `SubProccessInterface` gRPC server is listening at `localhost:7179`.

### Acceptance script execution

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Summary JSON emitted before failure:

```json
{
  "gatewayAddress": "http://localhost:7179",
  "apiBaseUrl": "http://localhost:5067",
  "uiBaseUrl": "http://localhost:5173",
  "systemOrderPath": "Info/SystemOrder.cs",
  "grpcPortReachable": false,
  "apiStartedByScript": true,
  "parserJsonVerified": true,
  "gatewayConnected": false,
  "initOrderAccepted": false,
  "changeTaskAccepted": false,
  "toggleConsoleAccepted": false,
  "heartbeatReceived": false
}
```

Error:

```
Request 'POST http://localhost:5067/api/connection/connect' returned unexpected status 502.
{"code":"grpc_connect_failed","message":"Failed to establish gateway connection.",
 "detail":"gRPC command 'GetConnectedClients' failed with status 'Unavailable': Error connecting to subchannel."}
```

### Gate table

| Gate | Result | Notes |
|---|---|---|
| UI host smoke proof (`verify-ui-host.ps1`) | ✅ PASS | All 3 routes HTTP 200 (beads 1+2 closed) |
| `grpcPortReachable` | ❌ BLOCKED | No listener at `localhost:7179` |
| `apiStartedByScript` | ✅ PASS | GrpcBridge.Api started at `http://localhost:5067` |
| `parserJsonVerified` | ✅ PASS | `nEnums.SystemOrderGeneric` / `SystemOrder` confirmed |
| `gatewayConnected` | ❌ BLOCKED | 502 `grpc_connect_failed` |
| `initOrderAccepted` | ❌ BLOCKED | requires connected session |
| `changeTaskAccepted` | ❌ BLOCKED | requires connected session |
| `toggleConsoleAccepted` | ❌ BLOCKED | requires connected session |
| `heartbeatReceived` | ❌ BLOCKED | requires live gRPC server |

---



### Build gate

Commands:

```powershell
dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj
npm --prefix ui run build
```

Results:

- `dotnet build` → **Build succeeded. 0 Warning(s), 0 Error(s)**
- `npm --prefix ui run build` → **React shell scaffold verified.**

### Unit test gate

Commands:

```powershell
dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj --no-build -verbosity:quiet
dotnet test src\SystemOrder.SourceModel.Tests\SystemOrder.SourceModel.Tests.csproj --no-build -verbosity:quiet
npm --prefix ui run test -- --run
```

Results:

- `GrpcBridge.Api` tests → **Passed! Failed: 0, Passed: 20, Skipped: 0, Total: 20**
- `SystemOrder.SourceModel.Tests` → **Passed! Failed: 0, Passed: 3, Skipped: 0, Total: 3**
- UI shell tests → **UI shell foundation files verified.**

### Live target probe

Command:

```powershell
Test-NetConnection -ComputerName localhost -Port 7179 | Select-Object TcpTestSucceeded
```

Result: `TcpTestSucceeded` was `False`. No live gRPC listener present at `localhost:7179`.

### Acceptance script execution

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Observed summary JSON emitted by the script before failure:

```json
{
  "gatewayAddress": "http://localhost:7179",
  "apiBaseUrl": "http://localhost:5067",
  "uiBaseUrl": "http://localhost:5173",
  "systemOrderPath": "Info/SystemOrder.cs",
  "grpcPortReachable": false,
  "apiStartedByScript": true,
  "parserJsonVerified": true,
  "gatewayConnected": false,
  "initOrderAccepted": false,
  "changeTaskAccepted": false,
  "toggleConsoleAccepted": false,
  "heartbeatReceived": false
}
```

Error thrown:

```
Request 'POST http://localhost:5067/api/connection/connect' returned unexpected status 502.
{"code":"grpc_connect_failed","message":"Failed to establish gateway connection.",
 "detail":"gRPC command 'GetConnectedClients' failed with status 'Unavailable': Error connecting to subchannel."}
```

### Proven gates in this session

| Gate | Result | Notes |
|---|---|---|
| `dotnet build` | ✅ PASS | 0 warnings, 0 errors |
| `dotnet test` GrpcBridge.Api | ✅ PASS | 20/20 |
| `dotnet test` SystemOrder.SourceModel.Tests | ✅ PASS | 3/3 |
| `npm run build` | ✅ PASS | scaffold verified |
| `npm run test` | ✅ PASS | shell files verified |
| API launch (`GrpcBridge.Api`) | ✅ PASS | started at `http://localhost:5067` |
| `/runtime` endpoint | ✅ PASS | returned `localhost:7179` as gateway target |
| Parser (`POST /api/system-order/parse`) | ✅ PASS | `nEnums.SystemOrderGeneric` / `SystemOrder` confirmed |
| `POST /api/connection/connect` | ❌ BLOCKED | `502` — no live gRPC server at `localhost:7179` |
| `InitOrder`, `ChangeTask`, `ToggleConsole` | ❌ BLOCKED | require connected session |
| Heartbeat stream (`/api/stream/heartbeat`) | ❌ BLOCKED | requires live gRPC server |
| UI route reachability | ❌ BLOCKED | requires running UI host and connected session |

### Repo-local runtime search

- The workspace contains the gateway client, parser, React shell, and operator docs.
- The workspace does not contain a repo-local `SubProccessInterface` server implementation or server launch script.
- The `SubProccessInterface` gRPC server is an external system described in `Info/greeter.proto`; no server binary is in this repo.
- `scripts\run-react-grpc-ui.ps1` expects a pre-existing live gRPC target.
- `ui\package.json` does not define a `dev` script; the UI build check uses a scaffold verification node script.

---

## Acceptance harness summary

`tests\acceptance\react-grpc-ui-live.ps1`:

- Launches or reuses `GrpcBridge.Api`
- Verifies the `/runtime` contract against the requested live gRPC host and port
- Parses `Info\SystemOrder.cs` into canonical JSON and asserts the expected `nEnums.SystemOrderGeneric` / `SystemOrder` payload
- Drives `Connect`, `InitOrder`, `ChangeTask`, and `ToggleConsole` through the real HTTP gateway
- Reads the browser-safe heartbeat stream from `/api/stream/heartbeat`
- Records optional UI route reachability checks when a browser host already exists
- Fails loudly with a non-zero exit if the live gRPC proof cannot be completed

## Required command for a full green proof

When a real `SubProccessInterface` gRPC server is running at `localhost:7179`, run:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Expected full-pass summary JSON:

```json
{
  "grpcPortReachable": true,
  "apiStartedByScript": true,
  "parserJsonVerified": true,
  "gatewayConnected": true,
  "initOrderAccepted": true,
  "changeTaskAccepted": true,
  "toggleConsoleAccepted": true,
  "heartbeatReceived": true,
  "heartbeatConnection": "Connected",
  "heartbeatTask": <task_int>,
  "heartbeatStatus": "<system_status_string>"
}
```

Record additionally:
- runtime response excerpt showing the requested gateway address
- canonical JSON excerpt confirming `nEnums.SystemOrderGeneric` and `SystemOrder`
- successful `InitOrder`, `ChangeTask`, and `ToggleConsole` calls
- first heartbeat snapshot values from `/api/stream/heartbeat`
- route results or operator observations for `/connection`, `/system-order`, and `/telemetry`

---

## Prior session evidence (from earlier bead assignment)

### Acceptance script execution (prior session)

The prior agent ran the same acceptance script and observed:

- the script launched `GrpcBridge.Api` successfully at `http://localhost:5067`
- `/runtime` reported the requested live target
- `POST /api/system-order/parse` succeeded and verified the expected `nEnums.SystemOrderGeneric` / `SystemOrder` canonical JSON payload
- `POST /api/connection/connect` failed with HTTP `502` and gateway code `grpc_connect_failed`
- the gateway error detail reported `Unavailable` while trying to connect to the upstream gRPC target

Both sessions confirm: the acceptance harness is wired correctly through the real gateway path. The blocker is the missing live `SubProccessInterface` gRPC server, not the parser or HTTP bridge.
