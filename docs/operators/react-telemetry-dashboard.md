# React telemetry dashboard

The Telemetry route in the React operator console is the browser-facing view for the heartbeat stream exposed by the ASP.NET Core gateway.

## What the dashboard shows

- A connection health card that makes the current stream state explicit: `Connected`, `Stale`, `Disconnected`, `Connecting`, or `Idle`.
- Heartbeat fields for task, speed, RPM, cycles, and system status.
- Signal summaries for the latest `refs`, `pErrs`, `vErrs`, and `spks` arrays delivered through the browser-safe stream.

The dashboard keeps missing data visible. If a heartbeat field or signal array has not been received yet, it is shown as `Unavailable` or `No samples received yet` instead of being hidden.

## Operator workflow

1. Open the `Telemetry` route.
2. Confirm the connection health card before relying on any field values.
3. Use `Pause telemetry` if you want to stop the browser stream without leaving the page.
4. Use `Reconnect stream` to force a fresh EventSource connection when the stream is stale or disconnected.

## Reading the states

- `Connected`: fresh heartbeat frames are arriving from the gateway.
- `Stale`: the stream is still open, but fresh frames have stopped arriving or the upstream runtime marked the heartbeat as stale.
- `Disconnected`: the gateway is not currently delivering heartbeat frames.
- `Connecting`: the browser is opening or reopening the stream.
- `Idle`: telemetry streaming is paused by the operator.

## Signal summaries

Each signal card includes:

- sample count
- latest value
- average
- minimum
- maximum
- a compact sparkline of the latest array payload

If a signal array is empty, the card still remains visible so operators can distinguish "no samples" from a healthy zero-valued signal.
