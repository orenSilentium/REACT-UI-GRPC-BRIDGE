# REACT-UI-GRPC-BRIDGE

React operator UI + ASP.NET Core gateway for reading and controlling a `SubProccessInterface` gRPC runtime, with `SystemOrder.cs` source-to-JSON conversion and a repo-local self-test server for demo and acceptance.

## What this repo includes

- React UI with three operator routes:
  - `Connection`
  - `SystemOrder`
  - `Telemetry`
- ASP.NET Core gateway that owns the native gRPC client
- Roslyn-based parser that converts `Info\SystemOrder.cs`-style C# source into canonical JSON
- Repo-local `SubProcessInterface.SelfTestServer` for self-testing on `localhost:7179`
- Acceptance scripts for UI hosting and end-to-end demo proof

## Quick demo

From repository root:

```powershell
pwsh -NoProfile -File scripts\run-react-grpc-ui.ps1 -GrpcHost localhost -GrpcPort 7179 -ApiPort 5067 -UiPort 5173
```

This starts:

- self-test gRPC server on `localhost:7179`
- API on `http://localhost:5067`
- UI on `http://localhost:5173`

Then open:

- `http://localhost:5173/connection`
- `http://localhost:5173/system-order`
- `http://localhost:5173/telemetry`

## Demo flow

### 1. Connection

- open `/connection`
- confirm the gateway target shows `localhost:7179`
- click **Connect**
- expect the session state to become connected and client data to appear

### 2. SystemOrder

- open `/system-order`
- upload `Info\SystemOrder.cs` or paste its contents
- click **Parse source**
- review the canonical JSON preview
- click **Initialize order**
- expect a success notification

### 3. Telemetry

- open `/telemetry`
- expect heartbeat state, task/system values, and signal summaries
- go back to `/connection`, run **ChangeTask**, then return to `/telemetry`
- expect heartbeat/task values to update

## Runtime target selection

The UI and gateway default to the repo-local self-test server for local demos.

You can switch to another gRPC target at runtime from the `Connection` route using the target form:

- host
- port
- TLS on/off

After applying a new target, reconnect the session.

## Validation scripts

UI host smoke test:

```powershell
pwsh -NoProfile -File tests\acceptance\verify-ui-host.ps1 -UiPort 5173
```

Full live proof:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

## Key docs

- `docs\operators\react-grpc-ui-runbook.md`
- `docs\operators\react-control-workspace.md`
- `docs\operators\react-system-order-flow.md`
- `docs\operators\react-telemetry-dashboard.md`
- `docs\acceptance\react-grpc-ui-live-checklist.md`
- `docs\architecture\self-test-subprocess-server.md`
