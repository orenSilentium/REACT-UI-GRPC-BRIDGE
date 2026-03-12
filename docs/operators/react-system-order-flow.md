# React SystemOrder source-to-JSON workflow

The `SystemOrder` route is the operator workflow for turning C# source into canonical JSON and sending that JSON to the gateway `InitOrder` endpoint.

## What the panel supports

- Paste raw C# source into the editor.
- Upload a `.cs` source file and load its text into the same editor.
- Parse the source into canonical JSON by calling `POST /api/system-order/parse`.
- Review parser diagnostics and parse errors directly in the panel.
- Submit the resulting canonical JSON through `POST /api/system-order/init`.

## Operator workflow

1. Open the `SystemOrder` route in the React operator console.
2. Paste source text or upload `Info\SystemOrder.cs` (or another valid C# source file).
3. Select **Parse source** and wait for parser completion.
4. Review the **Canonical JSON preview** and any diagnostics.
5. Select **Initialize order** to send the parsed JSON through the gateway.
6. Confirm the success message, or use the surfaced gateway error payload for remediation.

## Error and diagnostics behavior

- Empty source is rejected before network calls with an explicit UI message.
- Backend parser failures are shown without silent retries.
- Parser diagnostics are rendered as a visible list so warnings are not hidden.
- `InitOrder` remains blocked until a successful parse produces canonical JSON.
- Gateway failures (including `code` and `detail` payload fields) remain visible in the panel.
