# gRPC Bridge React UI

This UI project hosts the operator-facing React shell for the browser workflow that targets the ASP.NET Core gateway.

## Foundation delivered in bead `react-ui-real-006`

- Routed shell scaffold for operator workspaces:
  - `Connection` (`/connection`)
  - `SystemOrder` (`/system-order`)
  - `Telemetry` (`/telemetry`)
- Shared query and mutation helpers in `src/app/queryClient.ts` for explicit loading and error states.
- Shared HTTP gateway client in `src/services/gatewayClient.ts` for runtime, command, and SystemOrder endpoint contracts.
- Shared SSE stream client in `src/services/streamClient.ts` for heartbeat/signal event handling.
- App shell in `src/components/OperatorShell.tsx` with:
  - gateway runtime load and refresh
  - stream subscription controls
  - error notification surface

## Runtime configuration

By default, browser API calls target `window.location.origin`.

To override the gateway host at runtime, define:

```ts
window.__GRPC_BRIDGE_GATEWAY_BASE_URL = "http://localhost:5067";
```

Both `gatewayClient` and `streamClient` consume the same base URL source so feature panels use a single gateway origin.

## Verification commands

```bash
npm --prefix ui run test -- --run
npm --prefix ui run build
```
