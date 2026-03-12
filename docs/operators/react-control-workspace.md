# React connection and control workspace

The `Connection` route in the React operator console is the browser surface for gateway session control and command execution.

## Workspace panels

- **Connection session panel**
  - shows current gateway session state (`Connected`, `Disconnected`, `Faulted`, etc.)
  - displays gateway address, client count, and latest status timestamp
  - exposes `Connect`, `Disconnect`, and `Refresh status`

- **Control commands panel**
  - sends `ChangeTask` with `task` + `time`
  - exposes `Reconnect` and `Restart`
  - toggles runtime console visibility
  - toggles RT message flow

- **Connected clients panel**
  - reads `/api/connection/clients`
  - shows master-client marker, client metadata, and connection timestamp

## Operator workflow

1. Open the `Connection` route.
2. Check the **Connection session** panel and connect if needed.
3. Use **Control commands** to send operational actions.
4. Confirm the **Connected clients** list after reconnects or task changes.
5. Use notifications at the top of the shell to inspect command success/failure feedback.

## Error handling model

- All command failures surface through the shared gateway error payload (`code`, `message`, `detail`).
- UI panels keep both success and failure feedback visible instead of silently resetting controls.
- Client and status panels preserve explicit loading and empty states so operators can tell the difference between:
  - no connected clients
  - transport error
  - status not yet loaded
