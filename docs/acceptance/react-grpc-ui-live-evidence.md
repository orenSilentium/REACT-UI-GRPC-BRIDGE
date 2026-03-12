# React gRPC UI live proof evidence

## Session status

Blocked by environment at execution time.

## What was verified in this session

### Baseline repository validation

Command:

```powershell
dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj && npm --prefix ui run build
```

Result:

- `dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj` passed
- `npm --prefix ui run build` passed

### Live target probe

Command:

```powershell
Test-NetConnection -ComputerName localhost -Port 7179 | Select-Object ComputerName,RemotePort,TcpTestSucceeded
```

Result:

- `TcpTestSucceeded` was `False`
- No live gRPC listener was present at the contract target `localhost:7179`

### Acceptance script execution

Command:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Observed result in this session:

- the script launched `GrpcBridge.Api` successfully at `http://localhost:5067`
- `/runtime` reported the requested live target
- `POST /api/system-order/parse` succeeded and verified the expected `nEnums.SystemOrderGeneric` / `SystemOrder` canonical JSON payload
- `POST /api/connection/connect` failed with HTTP `502` and gateway code `grpc_connect_failed`
- the gateway error detail reported `Unavailable` while trying to connect to the upstream gRPC target

That run confirms the acceptance harness is wired correctly through the real gateway path and that the current blocker is the missing live server, not the parser or HTTP bridge.

### Repo-local runtime search

Findings:

- The workspace contains the gateway client, parser, React shell, and operator docs.
- The workspace does not contain a repo-local `SubProccessInterface` server implementation or server launch script.
- `scripts\run-react-grpc-ui.ps1` expects a pre-existing live gRPC target and calls `npm --prefix ui run dev`, but `ui\package.json` currently does not define a `dev` script.

## Acceptance harness delivered by this bead

`tests\acceptance\react-grpc-ui-live.ps1` now:

- launches or reuses `GrpcBridge.Api`
- verifies the `/runtime` contract against the requested live gRPC host and port
- parses `Info\SystemOrder.cs` into canonical JSON and asserts the expected namespace/type payload
- drives `Connect`, `InitOrder`, `ChangeTask`, and `ToggleConsole` through the real HTTP gateway
- reads the browser-safe heartbeat stream from `/api/stream/heartbeat`
- records optional UI route reachability checks when a browser host already exists
- fails loudly with a non-zero exit if the live gRPC proof cannot be completed

## Remaining command for a real green proof

Once a real gRPC server and a browser host are available, run:

```powershell
pwsh -NoProfile -File tests\acceptance\react-grpc-ui-live.ps1 -GrpcHost localhost -GrpcPort 7179 -SystemOrderPath Info\SystemOrder.cs
```

Then record:

- runtime response excerpt showing the requested gateway address
- canonical JSON excerpt showing `nEnums.SystemOrderGeneric` and `SystemOrder`
- successful `InitOrder`, `ChangeTask`, and `ToggleConsole` calls
- first heartbeat snapshot values from `/api/stream/heartbeat`
- route results or operator observations for `/connection`, `/system-order`, and `/telemetry`
