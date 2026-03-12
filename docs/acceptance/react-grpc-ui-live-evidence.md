# React gRPC UI live proof evidence

## Session evidence — Copilot-S03 (bead react-ui-gap-003, gap-closure run, 2026-03-12)

**Live gRPC proof: COMPLETE ✅.** Full green proof recorded against the repo-local self-test server (`SubProcessInterface.SelfTestServer`) at `localhost:7179`. All 8 required proof gates passed.

---

### Self-test server and API startup

The acceptance script auto-started both the self-test server and `GrpcBridge.Api`:

- **Self-test gRPC server**: `src\SubProcessInterface.SelfTestServer` → `localhost:7179` (HTTP/2, gRPC)
- **GrpcBridge.Api**: `src\GrpcBridge.Api` → `http://localhost:5067`

---

### Acceptance script execution

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Full output:

```
==> No gRPC listener at http://localhost:7179. Starting the repo-local self-test server.
==> Self-test server is listening at http://localhost:7179.
==> Launching GrpcBridge.Api at http://localhost:5067.
==> Verifying runtime configuration.
==> Parsing 'Info/SystemOrder.cs' through the gateway.
==> Connecting the gateway session to the live gRPC server.
==> Submitting InitOrder with canonical JSON.
==> Exercising ChangeTask.
==> Exercising ToggleConsole.
==> Reading the browser-safe heartbeat stream.
==> Checking UI route reachability at http://localhost:5173.
WARNING: UI routes: 0/3 reachable at http://localhost:5173. Start the UI dev server with: npm --prefix ui run dev...
==> Live gateway proof completed.
```

Summary JSON:

```json
{
  "gatewayAddress": "http://localhost:7179",
  "apiBaseUrl": "http://localhost:5067",
  "uiBaseUrl": "http://localhost:5173",
  "systemOrderPath": "Info/SystemOrder.cs",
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

Exit code: **0** (success)

---

### Gate table

| Gate | Result | Notes |
|---|---|---|
| Self-test server started | ✅ PASS | Auto-started by script at `localhost:7179` |
| `grpcPortReachable` | ✅ PASS | TCP listener confirmed on port 7179 |
| `apiStartedByScript` | ✅ PASS | `GrpcBridge.Api` started at `http://localhost:5067` |
| `/api/runtime/target` endpoint | ✅ PASS | Returns `localhost:7179` matching requested target |
| `parserJsonVerified` | ✅ PASS | `nEnums.SystemOrderGeneric` / `SystemOrder` confirmed |
| `gatewayConnected` | ✅ PASS | Session status = `connected` |
| `initOrderAccepted` | ✅ PASS | HTTP 204 from `POST /api/system-order/init` |
| `changeTaskAccepted` | ✅ PASS | HTTP 204 from `POST /api/commands/change-task` (task=1, time=0) |
| `toggleConsoleAccepted` | ✅ PASS | HTTP 204 from `POST /api/commands/toggle-console` (showConsole=false) |
| `heartbeatReceived` | ✅ PASS | First heartbeat from `/api/stream/heartbeat` |
| `heartbeatConnection` | ✅ `"connected"` | `RealTimeStatus=2` → Active |
| `heartbeatTask` | ✅ `1` | Reflects ChangeTask call |
| `heartbeatStatus` | ✅ `"Console visibility set to False"` | Reflects ToggleConsole call |
| UI route reachability | ⚠️ SKIPPED | Dev server not running (expected; non-blocking warning) |

---

### Runtime target verification

`GET http://localhost:5067/api/runtime/target` response:

```json
{
  "host": "localhost",
  "port": 7179,
  "useTls": false,
  "address": "http://localhost:7179"
}
```

---

### Parser proof

`POST http://localhost:5067/api/system-order/parse` with `Info/SystemOrder.cs` source confirmed:

- `schema.namespace` = `"nEnums.SystemOrderGeneric"` ✅
- `schema.types` contains type named `"SystemOrder"` ✅

---

### Heartbeat snapshot

First heartbeat received from `/api/stream/heartbeat` SSE stream:

| Field | Value |
|---|---|
| `connectionState` | `"connected"` |
| `task` | `1` |
| `systemStatus` | `"Console visibility set to False"` |

---

### Build gate

```powershell
dotnet test src\GrpcBridge.Api\GrpcBridge.Api.csproj --verbosity quiet
```

Result: **Passed! Failed: 0, Passed: 27, Skipped: 0, Total: 27**

---

## Prior blocked session evidence (historical)

Previous runs (before bead react-ui-gap-005 delivered the self-test server) recorded:

- `grpcPortReachable`: false — no listener at `localhost:7179`
- `gatewayConnected`: false — 502 `grpc_connect_failed`
- All post-connect gates blocked

These were expected failures; the self-test server built in bead 005 resolves the blocker.

