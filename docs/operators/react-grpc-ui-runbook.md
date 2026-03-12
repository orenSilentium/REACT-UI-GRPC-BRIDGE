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

- launches `GrpcBridge.Api` with environment-driven `Gateway__*` settings
- binds the API to `http://localhost:5067`
- launches the React UI dev host with `VITE_GATEWAY_BASE_URL` set to the API origin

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
$env:VITE_GATEWAY_BASE_URL = "http://localhost:5067"
npm --prefix ui run dev -- --host localhost --port 5173
```

## 4) Verify operator workflows

After both processes are up, open `http://localhost:5173` and verify:

- `Connection` route loads runtime info from `/runtime` and connection controls are enabled.
- `SystemOrder` route can parse source and call `InitOrder`.
- `Telemetry` route receives heartbeat/signal events from `/api/stream/heartbeat`.

## 5) CORS and stream wiring notes

- `Program.cs` applies CORS from `Cors:AllowedOrigins` so the UI origin can call API and SSE endpoints.
- `/api/stream/heartbeat` remains browser-safe SSE (`text/event-stream`) and uses gateway host/port from the same `Gateway` configuration block.
