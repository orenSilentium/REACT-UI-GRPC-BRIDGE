# React gRPC UI live proof evidence

## Session status (Copilot-S04, 2026-03-12, gap-closure run)

**Live gRPC proof: CLOSED.** The packet acceptance command now completes end-to-end against the repo-local `SubProcessInterface.SelfTestServer` when `localhost:7179` has no pre-existing listener.

**UI route reachability: CLOSED.** The repo-local Vite host serves `/connection`, `/system-order`, and `/telemetry`, and the live-proof script records all three routes as reachable when that host is active during the run.

---

## 1. UI host smoke proof

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173
```

Result: **PASSED**

| Route | Status |
|---|---|
| `/connection` | HTTP 200 |
| `/system-order` | HTTP 200 |
| `/telemetry` | HTTP 200 |

Observed summary:

```json
{
  "uiPort": 5173,
  "uiBaseUrl": "http://localhost:5173",
  "launcherMode": false,
  "serverStarted": true,
  "allRoutesPass": true
}
```

## 2. Exact packet acceptance command

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Result: **PASSED**

Observed summary:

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

Notes:

- The script auto-started the repo-local self-test server because `localhost:7179` had no live listener.
- The script verified `/api/runtime/target` before continuing.
- Because no UI host was running for this exact command, `uiRouteChecks` reported `0/3` reachable and emitted a warning only; the gRPC/source-to-JSON proof still completed successfully.

## 3. Runtime target and parser proof

Direct API evidence captured from a temporary live instance:

```json
{
  "runtimeTarget": {
    "host": "localhost",
    "port": 7179,
    "useTls": false,
    "address": "http://localhost:7179"
  },
  "parseEvidence": {
    "namespace": "nEnums.SystemOrderGeneric",
    "systemOrderTypeName": "SystemOrder"
  }
}
```

## 4. Combined live proof with UI host active

Preparation:

```powershell
npm --prefix ui run dev -- --host localhost --port 5173
```

Acceptance command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Result: **PASSED**

Observed summary:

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
  "heartbeatStatus": "Console visibility set to False",
  "uiRouteChecks": [
    {
      "Uri": "http://localhost:5173/connection",
      "Reachable": true,
      "StatusCode": 200,
      "Error": null
    },
    {
      "Uri": "http://localhost:5173/system-order",
      "Reachable": true,
      "StatusCode": 200,
      "Error": null
    },
    {
      "Uri": "http://localhost:5173/telemetry",
      "Reachable": true,
      "StatusCode": 200,
      "Error": null
    }
  ]
}
```

## 5. Final gate table

| Gate | Result | Notes |
|---|---|---|
| Repo-local self-test server startup | PASS | `selfTestServerStartedByScript = true` when no prior listener existed |
| Runtime target verification | PASS | `/api/runtime/target` returned `localhost:7179`, `useTls=false` |
| Source-to-JSON parse proof | PASS | namespace `nEnums.SystemOrderGeneric`, type `SystemOrder` |
| Gateway connect | PASS | session reached `connected` |
| `InitOrder` | PASS | request accepted |
| `ChangeTask` | PASS | request accepted |
| `ToggleConsole` | PASS | request accepted |
| Heartbeat capture | PASS | first payload reported `connection=connected`, `task=1`, `status="Console visibility set to False"` |
| UI host smoke proof | PASS | `/connection`, `/system-order`, `/telemetry` all HTTP 200 |
| Live script UI route checks with host active | PASS | all 3 routes reported reachable by `react-grpc-ui-live.ps1` |
