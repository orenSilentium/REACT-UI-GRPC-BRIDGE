# React UI + gRPC bridge local runbook

This runbook wires the React operator shell to `GrpcBridge.Api` and a real gRPC target without code edits.

## 1) Configure backend and UI settings

API runtime defaults live in:

- `src\GrpcBridge.Api\appsettings.json`
- `src\GrpcBridge.Api\appsettings.Development.json`

Edit the `Gateway` section (or use environment variables) for your live target:

- `Gateway:Host`
- `Gateway:Port`
- `Gateway:UseTls`
- `Gateway:HeartbeatStaleSeconds`
- `Gateway:HeartbeatReconnectDelaySeconds`

UI runtime defaults live in:

- `ui\.env.example`

Copy it to `.env.local` (or your preferred local env file) and set:

- `VITE_GATEWAY_BASE_URL` (example: `http://localhost:5067`)

## 2) Start the integrated runtime

From repository root:

```powershell
pwsh -NoProfile -File scripts\run-react-grpc-ui.ps1 -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
```

What this does:

- launches the repo-local `SubProcessInterface.SelfTestServer` on port 7179 (default, when running against localhost)
- launches `GrpcBridge.Api` with environment-driven `Gateway__*` settings
- binds the API to `http://localhost:5067`
- launches the React UI dev host with `VITE_GATEWAY_BASE_URL` set to the API origin

To use an external gRPC server instead of the self-test server, pass `-NoSelfTestServer`:

```powershell
pwsh -NoProfile -File scripts\run-react-grpc-ui.ps1 -GrpcHost my-server -GrpcPort 7179 -NoSelfTestServer
```

## 3) Manual start (two terminals)

Terminal A (backend):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5067"
$env:Gateway__Host = "localhost"
$env:Gateway__Port = "7179"
$env:Gateway__UseTls = "false"
dotnet run --project src\GrpcBridge.Api\GrpcBridge.Api.csproj
```

Terminal B (frontend):

```powershell
Set-Location ui
$env:VITE_GATEWAY_BASE_URL = "http://localhost:5067"
npm run dev -- --host localhost --port 5173
```

## 4) Runtime target selection (no restart required)

The gateway target (host, port, TLS) can be changed at runtime through the operator UI or directly:

```http
GET  /api/runtime/target          → returns { host, port, useTls, address }
PUT  /api/runtime/target          → body: { "host": "...", "port": 7179, "useTls": false }
```

The `GatewayTargetPanel` component on the `/connection` route provides a form for this. After applying a new target, the existing session is disconnected; click **Connect** to open a fresh session against the new address.

## 5) Verify operator workflows

After both processes are up, open `http://localhost:5173` and verify:

- `Connection` route loads runtime info from `/api/runtime/target` and the `GatewayTargetPanel` form shows the current address.
- `SystemOrder` route can parse source and call `InitOrder`.
- `Telemetry` route receives heartbeat/signal events from `/api/stream/heartbeat`.

## 6) CORS and stream wiring notes

- `Program.cs` applies CORS from `Cors:AllowedOrigins` so the UI origin can call API and SSE endpoints.
- `/api/stream/heartbeat` remains browser-safe SSE (`text/event-stream`) and uses gateway host/port from the same `Gateway` configuration block.

## 7) UI host smoke proof (no gRPC required)

A deterministic acceptance script starts the repo-local Vite dev server and proves that the three operator routes are reachable without a manual browser session. This script installs `node_modules` automatically on first run.

```powershell
pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173
```

The script:

- Runs `npm install` inside `ui\` if `node_modules` is absent.
- Launches the Vite dev server on the requested port.
- Probes `/connection`, `/system-order`, and `/telemetry` — all must return HTTP 2xx.
- Stops the dev server and reports `[PASS]` / `[FAIL]` per route.
- Exits with code 0 on full pass, non-zero on any failure.

To also validate the full startup path with the launcher (used by bead 2):

```powershell
pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UseLauncher -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
```

## 8) UI host configuration files

| File | Purpose |
|---|---|
| `ui\package.json` | Declares `dev` / `build` / `preview` scripts and all npm dependencies. |
| `ui\vite.config.ts` | Vite configuration: React plugin, default host `localhost`, port `5173`, `strictPort`. |
| `ui\index.html` | HTML entry point required by Vite; mounts the React root at `<div id="root">`. |
| `ui\tsconfig.json` | TypeScript compiler options scoped to the `src/` directory. |
