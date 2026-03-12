# CASS Memory Integration

## When to use CASS Memory (cm)

You have access to the **cm** MCP server which provides procedural memory across sessions.

Resolve the installed harness root once before using the commands below:
```powershell
 = if (
   -and
  (Test-Path (Join-Path  "scripts\ensure-services.ps1"))
) {
  [System.IO.Path]::GetFullPath()
} elseif (Test-Path (Join-Path C:\Users\oren "codex-harness\scripts\ensure-services.ps1")) {
  Join-Path C:\Users\oren "codex-harness"
} elseif (Test-Path ".codex-harness\config.json") {
  [string]((Get-Content ".codex-harness\config.json" -Raw | ConvertFrom-Json).harnessRoot)
} else {
  throw "Set CODEX_HARNESS_ROOT to your codex-harness install root."
}
```

## Recommended usage

- For substantive repo chat that is not a run/bead workflow, prefer read-only recall first:
```powershell
pwsh -NoProfile -File "\scripts\standalone-ccv3.ps1" -Action recall -WorkspaceRoot "<repo root>" -Task "<brief task summary>" -Json
```
- Use `start` + `checkpoint` only when you want standalone session state and handoff artifacts.

### Before starting non-trivial work
Call `cm_context` with a description of the task to retrieve relevant rules and session history:
```
cm context "<task description>" --json
```

### After completing work
Record the outcome with `cm_outcome`:
```
cm outcome --session "<session-id>" --outcome success --task "<what was done>" --json
```

### When a rule helps or hurts
Provide feedback with `cm_feedback`:
```
cm feedback --bulletId "<id>" --helpful --reason "why"
```

### To search past sessions
Use `memory_search` to find relevant history:
```
cm search "<query>" --json
```

## MCP Server
The cm MCP server runs on `http://127.0.0.1:8765/mcp` and exposes these tools:
- **cm_context**: Get relevant rules and history for a task
- **cm_feedback**: Record helpful/harmful feedback for a rule
- **cm_outcome**: Record a session outcome
- **memory_search**: Search playbook and session history
- **memory_reflect**: Trigger reflection on recent sessions

## Starting the server
The cm MCP server and other harness services start automatically via `ensure-services.ps1` at session begin (see AGENTS.md). If you need to manually restart:
```powershell
pwsh -NoProfile -File "\scripts\ensure-services.ps1"
```
