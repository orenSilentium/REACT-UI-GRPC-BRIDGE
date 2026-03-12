param(
    [int]$UiPort = 5173,
    [switch]$UseLauncher,
    [string]$GrpcHost = "localhost",
    [int]$GrpcPort = 7179,
    [int]$ApiPort = 5067,
    [int]$StartupTimeoutSeconds = 90
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Resolve-RepoRoot {
    return [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
}

function Wait-ForHttpReady {
    param([string]$Uri, [int]$TimeoutSeconds)
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTimeOffset]::UtcNow -lt $deadline) {
        try {
            $resp = Invoke-WebRequest -Uri $Uri -Method GET -UseBasicParsing -SkipHttpErrorCheck -TimeoutSec 3 -ErrorAction Stop
            if ([int]$resp.StatusCode -lt 500) { return $true }
        }
        catch { }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

function Test-UiRoute {
    param([string]$BaseUrl, [string]$Route)
    $uri = "$BaseUrl$Route"
    try {
        $resp = Invoke-WebRequest -Uri $uri -Method GET -UseBasicParsing -SkipHttpErrorCheck -TimeoutSec 10 -ErrorAction Stop
        $code = [int]$resp.StatusCode
        return [pscustomobject]@{
            Route      = $Route
            Uri        = $uri
            StatusCode = $code
            Reachable  = ($code -ge 200 -and $code -lt 400)
            Error      = $null
        }
    }
    catch {
        return [pscustomobject]@{
            Route      = $Route
            Uri        = $uri
            StatusCode = $null
            Reachable  = $false
            Error      = $_.Exception.Message
        }
    }
}

$repoRoot = Resolve-RepoRoot
$uiDir    = Join-Path $repoRoot "ui"
$baseUrl  = "http://localhost:$UiPort"

Write-Step "Verifying UI directory at '$uiDir'."
if (-not (Test-Path $uiDir -PathType Container)) {
    throw "UI directory '$uiDir' was not found."
}
if (-not (Test-Path (Join-Path $uiDir "package.json") -PathType Leaf)) {
    throw "ui\package.json not found. Cannot start UI host."
}

# Ensure npm dependencies are installed
if (-not (Test-Path (Join-Path $uiDir "node_modules") -PathType Container)) {
    Write-Step "Installing UI dependencies (npm install)..."
    $npmOutput = & npm --prefix $uiDir install 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "npm install failed (exit $LASTEXITCODE):`n$npmOutput"
    }
}

$viteRelBin = "node_modules\vite\bin\vite.js"
if (-not (Test-Path (Join-Path $uiDir $viteRelBin) -PathType Leaf)) {
    throw "Vite binary not found at '$viteRelBin' under '$uiDir'. Ensure vite is listed in devDependencies and npm install succeeded."
}

$summary = [ordered]@{
    uiPort         = $UiPort
    uiBaseUrl      = $baseUrl
    launcherMode   = $UseLauncher.IsPresent
    serverStarted  = $false
    routeChecks    = @()
    allRoutesPass  = $false
}

$devProc = $null
$devJob  = $null

if ($UseLauncher.IsPresent) {
    Write-Step "Starting UI via launcher path (npm run dev, same as scripts\run-react-grpc-ui.ps1)..."
    $devJob = Start-Job -ScriptBlock {
        param([string]$uiRoot, [int]$port, [string]$apiBase)
        Set-Location $uiRoot
        $env:VITE_GATEWAY_BASE_URL = $apiBase
        npm run dev -- --host localhost --port $port 2>&1
    } -ArgumentList $uiDir, $UiPort, ("http://localhost:{0}" -f $ApiPort)
} else {
    Write-Step "Launching Vite dev server on port $UiPort..."
    $devProc = Start-Process -FilePath "node" `
        -ArgumentList $viteRelBin, "--port", $UiPort, "--host", "localhost", "--strictPort", "--logLevel", "warn" `
        -WorkingDirectory $uiDir `
        -PassThru `
        -WindowStyle Hidden
    if ($null -eq $devProc) {
        throw "Failed to start Vite dev server process."
    }
}

try {
    Write-Step "Waiting for dev server at $baseUrl (up to $StartupTimeoutSeconds s)..."
    $ready = Wait-ForHttpReady -Uri "$baseUrl/" -TimeoutSeconds $StartupTimeoutSeconds
    if (-not $ready) {
        throw "Vite dev server did not respond at $baseUrl within $StartupTimeoutSeconds seconds."
    }

    $summary.serverStarted = $true
    Write-Step "Dev server is ready. Probing operator routes..."

    $routeChecks = @(@("/connection", "/system-order", "/telemetry") | ForEach-Object {
        Test-UiRoute -BaseUrl $baseUrl -Route $_
    })

    $summary.routeChecks = $routeChecks

    foreach ($r in $routeChecks) {
        $icon   = if ($r.Reachable) { "[PASS]" } else { "[FAIL]" }
        $detail = if ($r.Error) { " ($($r.Error))" } else { " => HTTP $($r.StatusCode)" }
        Write-Host "$icon  $($r.Route)$detail"
    }

    $failed              = @($routeChecks | Where-Object { -not $_.Reachable })
    $allPass             = $failed.Count -eq 0
    $summary.allRoutesPass = $allPass

    $summary | ConvertTo-Json -Depth 10

    if (-not $allPass) {
        throw "One or more operator routes were not reachable. UI host smoke proof FAILED."
    }

    Write-Step "UI host smoke proof PASSED. Routes /connection, /system-order, /telemetry are all reachable."
}
finally {
    if ($null -ne $devJob) {
        Stop-Job -Job $devJob -ErrorAction SilentlyContinue
        Remove-Job -Job $devJob -Force -ErrorAction SilentlyContinue
    }
    elseif ($null -ne $devProc -and -not $devProc.HasExited) {
        Write-Step "Stopping Vite dev server (PID $($devProc.Id))..."
        Stop-Process -Id $devProc.Id -Force -ErrorAction SilentlyContinue
    }

    # Safety net: kill any remaining listener on the UI port (catches job child processes)
    $portConn = @(Get-NetTCPConnection -LocalPort $UiPort -ErrorAction SilentlyContinue)
    if ($portConn.Count -gt 0) {
        $portPids = @($portConn | Select-Object -ExpandProperty OwningProcess -Unique | Where-Object { $_ -gt 4 })
        foreach ($portPid in $portPids) {
            Stop-Process -Id $portPid -Force -ErrorAction SilentlyContinue
        }
    }
}
