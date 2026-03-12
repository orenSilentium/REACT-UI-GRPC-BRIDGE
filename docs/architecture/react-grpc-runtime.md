# React + gRPC Bridge Runtime Skeleton

This bead establishes a runnable baseline for the two production surfaces:

- `src\GrpcBridge.Api` hosts the ASP.NET Core gateway runtime entry point.
- `ui\src\main.tsx` hosts the React TypeScript browser entry point.

## Backend skeleton (`src\GrpcBridge.Api`)

- `Program.cs` exposes a minimal runtime surface (`/`, `/health`, `/runtime`) so downstream beads can layer session management and command endpoints without changing host bootstrapping.
- `GrpcBridge.Api.csproj` includes `Info\greeter.proto` as the canonical protocol contract.
- gRPC C# client generation is wired behind `EnableGrpcClientGeneration=true` so this scaffold builds in offline environments while still defining the exact proto-generation path for later beads.

To turn on generated gRPC client code in environments with package restore available:

```powershell
dotnet build src\GrpcBridge.Api\GrpcBridge.Api.csproj -p:EnableGrpcClientGeneration=true
```

## Frontend skeleton (`ui`)

- `package.json` defines the `build` contract used by this bead.
- `src\main.tsx` wires the React root and fails explicitly if `#root` is missing.
- `src\App.tsx` provides an operator shell placeholder that documents gateway/proto entry references.

This is intentionally minimal and executable; later beads add API clients, command workflows, and telemetry UX on top of this structure.
