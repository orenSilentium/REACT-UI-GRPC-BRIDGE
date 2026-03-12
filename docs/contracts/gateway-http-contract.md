# Gateway HTTP Contract

This document defines the browser-facing HTTP APIs exposed by `GrpcBridge.Api` for SystemOrder parsing and gateway command/control.

## Error payload (shared)

Non-2xx responses use a consistent JSON payload:

```json
{
  "code": "machine_readable_error_code",
  "message": "Operator-facing summary",
  "detail": "Optional low-level context"
}
```

## SystemOrder endpoints

### `POST /api/system-order/parse`

Parse pasted C# source text into canonical JSON.

Request body:

```json
{
  "sourceText": "namespace Demo; public class Example { ... }",
  "sourcePath": "Info/SystemOrder.cs"
}
```

Response (`200 OK`):

```json
{
  "schemaJson": "{ ... canonical parser output json ... }",
  "diagnostics": []
}
```

Error codes:

- `parse_source_required` (`400`)
- `parse_invalid_input` (`400`)
- `parse_runtime_unavailable` (`500`)

### `POST /api/system-order/parse/upload`

Parse uploaded C# source file (`multipart/form-data`, form field `sourceFile`).

Response (`200 OK`) matches `/api/system-order/parse`.

Error codes:

- `parse_file_required` (`400`)
- `parse_file_read_failed` (`400`)
- `parse_invalid_input` (`400`)
- `parse_runtime_unavailable` (`500`)

### `POST /api/system-order/init`

Initialize the gateway runtime using canonical SystemOrder JSON.

Request body:

```json
{
  "systemOrderJson": "{ ... canonical parser output json ... }"
}
```

Response: `204 No Content`

Error codes:

- `init_order_json_required` (`400`)
- `session_not_connected` (`409`)
- `grpc_init_order_failed` (`502`)

## Connection endpoints

### `POST /api/connection/connect`

Open the gateway gRPC session.  
Response: `204 No Content`  
Error code: `grpc_connect_failed` (`502`)

### `POST /api/connection/disconnect`

Disconnect the gateway session.  
Response: `204 No Content`

### `GET /api/connection/status`

Response (`200 OK`):

```json
{
  "status": "connected",
  "address": "http://localhost:7179",
  "updatedAtUtc": "2026-03-12T17:00:00+00:00",
  "errorMessage": null,
  "connectedClientCount": 1
}
```

### `GET /api/connection/clients`

Response (`200 OK`):

```json
{
  "clients": [
    {
      "clientId": "alpha",
      "clientName": "Operator UI",
      "isMaster": true,
      "ipAddress": "127.0.0.1",
      "connectedAtUtc": 1710000100
    }
  ],
  "masterClientId": "alpha"
}
```

Error codes:

- `session_not_connected` (`409`)
- `grpc_get_connected_clients_failed` (`502`)

## Command endpoints

### `POST /api/commands/change-task`

Request body:

```json
{
  "task": 7,
  "time": 15
}
```

Response: `204 No Content`

Error codes:

- `request_required` (`400`)
- `invalid_change_task_values` (`400`)
- `session_not_connected` (`409`)
- `grpc_change_task_failed` (`502`)

### `POST /api/commands/reconnect`

Response: `204 No Content`

Error codes:

- `session_not_connected` (`409`)
- `grpc_reconnect_failed` (`502`)

### `POST /api/commands/restart`

Response: `204 No Content`

Error codes:

- `session_not_connected` (`409`)
- `grpc_restart_failed` (`502`)

### `POST /api/commands/toggle-console`

Request body:

```json
{
  "showConsole": true
}
```

Response: `204 No Content`

Error codes:

- `request_required` (`400`)
- `session_not_connected` (`409`)
- `grpc_toggle_console_failed` (`502`)

### `POST /api/commands/toggle-rt-messages`

Request body:

```json
{
  "enabled": true
}
```

Response: `204 No Content`

Error codes:

- `request_required` (`400`)
- `session_not_connected` (`409`)
- `grpc_toggle_rt_messages_failed` (`502`)
