param(
    [Alias("Host")]
    [string]$GrpcHost = "localhost",
    [int]$Port = 7179,
    [int]$ApiPort = 5067,
    [int]$StartupTimeoutSeconds = 45,
    [int]$HeartbeatTimeoutSeconds = 20
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

function Resolve-RepoRoot {
    return [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
}

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Wait-ForHttpReady {
    param(
        [string]$Uri,
        [int]$TimeoutSeconds
    )

    $deadline = [DateTimeOffset]::UtcNow.AddSeconds($TimeoutSeconds)

    while ([DateTimeOffset]::UtcNow -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $Uri -Method GET -SkipHttpErrorCheck
            if ([int]$response.StatusCode -eq 200) {
                return $true
            }
        }
        catch {
        }

        Start-Sleep -Milliseconds 500
    }

    return $false
}

function Test-TcpPort {
    param(
        [string]$HostName,
        [int]$TcpPort
    )

    $client = [System.Net.Sockets.TcpClient]::new()
    try {
        $asyncResult = $client.BeginConnect($HostName, $TcpPort, $null, $null)
        if (-not $asyncResult.AsyncWaitHandle.WaitOne(1500, $false)) {
            return $false
        }

        $client.EndConnect($asyncResult)
        return $client.Connected
    }
    catch {
        return $false
    }
    finally {
        $client.Dispose()
    }
}

function Start-DotnetProject {
    param(
        [string]$RepoRoot,
        [string]$ProjectPath,
        [hashtable]$Environment
    )

    $stdoutPath = Join-Path $env:TEMP ("verify-self-test-{0}.stdout.log" -f [Guid]::NewGuid().ToString("N"))
    $stderrPath = Join-Path $env:TEMP ("verify-self-test-{0}.stderr.log" -f [Guid]::NewGuid().ToString("N"))

    $saved = @{}
    foreach ($key in $Environment.Keys) {
        $saved[$key] = [Environment]::GetEnvironmentVariable($key, "Process")
        [Environment]::SetEnvironmentVariable($key, [string]$Environment[$key], "Process")
    }

    try {
        $process = Start-Process -FilePath "dotnet" `
            -ArgumentList "run", "--project", $ProjectPath `
            -WorkingDirectory $RepoRoot `
            -PassThru `
            -RedirectStandardOutput $stdoutPath `
            -RedirectStandardError $stderrPath
    }
    finally {
        foreach ($key in $Environment.Keys) {
            [Environment]::SetEnvironmentVariable($key, $saved[$key], "Process")
        }
    }

    return [pscustomobject]@{
        Process = $process
        StdoutPath = $stdoutPath
        StderrPath = $stderrPath
    }
}

function Stop-SpawnedProcess {
    param([System.Diagnostics.Process]$Process)

    if ($null -eq $Process) {
        return
    }

    if (-not $Process.HasExited) {
        Stop-Process -Id $Process.Id
        $Process.WaitForExit()
    }
}

function Invoke-ApiRequest {
    param(
        [string]$Uri,
        [string]$Method = "GET",
        $Body = $null,
        [int[]]$ExpectedStatus = @(200),
        [switch]$AllowEmpty
    )

    $request = @{
        Uri = $Uri
        Method = $Method
        Headers = @{ Accept = "application/json" }
        SkipHttpErrorCheck = $true
    }

    if ($null -ne $Body) {
        $request.ContentType = "application/json"
        $request.Body = $Body | ConvertTo-Json -Depth 25
    }

    $response = Invoke-WebRequest @request
    $statusCode = [int]$response.StatusCode
    if ($ExpectedStatus -notcontains $statusCode) {
        throw "Request '$Method $Uri' returned unexpected status $statusCode."
    }

    if ($AllowEmpty.IsPresent -or [string]::IsNullOrWhiteSpace($response.Content)) {
        return $null
    }

    return $response.Content | ConvertFrom-Json -Depth 25
}

function Read-HeartbeatEvent {
    param(
        [string]$Uri,
        [int]$TimeoutSeconds
    )

    $client = [System.Net.Http.HttpClient]::new()
    $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSeconds + 5)
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, $Uri)
    $request.Headers.Accept.ParseAdd("text/event-stream")

    $response = $client.Send($request, [System.Net.Http.HttpCompletionOption]::ResponseHeadersRead)
    if (-not $response.IsSuccessStatusCode) {
        throw "Failed to open heartbeat stream at '$Uri' with status $([int]$response.StatusCode)."
    }

    $stream = $response.Content.ReadAsStream()
    $reader = [System.IO.StreamReader]::new($stream)
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $eventName = "message"

    try {
        while ($watch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
            if ($reader.EndOfStream) {
                Start-Sleep -Milliseconds 100
                continue
            }

            $line = $reader.ReadLine()
            if ($null -eq $line) {
                Start-Sleep -Milliseconds 100
                continue
            }

            if ([string]::IsNullOrWhiteSpace($line)) {
                $eventName = "message"
                continue
            }

            if ($line.StartsWith("event:")) {
                $eventName = $line.Substring(6).Trim()
                continue
            }

            if (-not $line.StartsWith("data:")) {
                continue
            }

            if ($eventName -eq "heartbeat" -or $eventName -eq "message") {
                $json = $line.Substring(5).Trim()
                if (-not [string]::IsNullOrWhiteSpace($json)) {
                    return $json | ConvertFrom-Json -Depth 25
                }
            }
        }
    }
    finally {
        $reader.Dispose()
        $stream.Dispose()
        $response.Dispose()
        $client.Dispose()
    }

    throw "Timed out waiting for heartbeat payload from '$Uri'."
}

function Get-LogTail {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return ""
    }

    return (Get-Content -LiteralPath $Path -Tail 40) -join [Environment]::NewLine
}

$repoRoot = Resolve-RepoRoot
$apiBaseUrl = "http://localhost:$ApiPort"
$apiHealthUrl = "$apiBaseUrl/health"
$heartbeatUrl = "$apiBaseUrl/api/stream/heartbeat"

$summary = [ordered]@{
    host = $GrpcHost
    port = $Port
    apiBaseUrl = $apiBaseUrl
    selfTestServerStartedByScript = $false
    apiStartedByScript = $false
    grpcPortReachable = $false
    gatewayConnected = $false
    connectedClientsReturned = $false
    initOrderAccepted = $false
    changeTaskAccepted = $false
    reconnectAccepted = $false
    restartAccepted = $false
    toggleConsoleAccepted = $false
    toggleRtMessagesAccepted = $false
    heartbeatReceived = $false
}

$selfTestServer = $null
$apiProcess = $null

try {
    if (-not (Test-TcpPort -HostName $GrpcHost -TcpPort $Port)) {
        Write-Step "Starting self-test server at $GrpcHost`:$Port."
        $selfTestServer = Start-DotnetProject `
            -RepoRoot $repoRoot `
            -ProjectPath "src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj" `
            -Environment @{
                "SelfTestServer__Host" = $GrpcHost
                "SelfTestServer__Port" = "$Port"
                "ASPNETCORE_ENVIRONMENT" = "Development"
            }
        $summary.selfTestServerStartedByScript = $true
    }
    else {
        Write-Step "Reusing running gRPC endpoint at $GrpcHost`:$Port."
    }

    $deadline = [DateTimeOffset]::UtcNow.AddSeconds($StartupTimeoutSeconds)
    while ([DateTimeOffset]::UtcNow -lt $deadline) {
        if (Test-TcpPort -HostName $GrpcHost -TcpPort $Port) {
            $summary.grpcPortReachable = $true
            break
        }

        Start-Sleep -Milliseconds 500
    }

    if (-not $summary.grpcPortReachable) {
        throw "Self-test server did not expose TCP endpoint $GrpcHost`:$Port within timeout."
    }

    if (-not (Wait-ForHttpReady -Uri $apiHealthUrl -TimeoutSeconds 2)) {
        Write-Step "Starting GrpcBridge.Api at $apiBaseUrl."
        $apiProcess = Start-DotnetProject `
            -RepoRoot $repoRoot `
            -ProjectPath "src\GrpcBridge.Api\GrpcBridge.Api.csproj" `
            -Environment @{
                "ASPNETCORE_ENVIRONMENT" = "Development"
                "ASPNETCORE_URLS" = $apiBaseUrl
                "Gateway__Host" = $GrpcHost
                "Gateway__Port" = "$Port"
                "Gateway__UseTls" = "false"
            }
        $summary.apiStartedByScript = $true
    }
    else {
        Write-Step "Reusing running GrpcBridge.Api at $apiBaseUrl."
    }

    if (-not (Wait-ForHttpReady -Uri $apiHealthUrl -TimeoutSeconds $StartupTimeoutSeconds)) {
        $apiStdOut = if ($apiProcess) { Get-LogTail -Path $apiProcess.StdoutPath } else { "" }
        $apiStdErr = if ($apiProcess) { Get-LogTail -Path $apiProcess.StderrPath } else { "" }
        throw "GrpcBridge.Api did not become ready. STDOUT:`n$apiStdOut`nSTDERR:`n$apiStdErr"
    }

    Write-Step "Connecting gateway session."
    Invoke-ApiRequest -Uri "$apiBaseUrl/api/connection/connect" -Method POST -ExpectedStatus @(200, 202, 204) -AllowEmpty
    $status = Invoke-ApiRequest -Uri "$apiBaseUrl/api/connection/status" -Method GET
    $summary.gatewayConnected = $status.status -eq "connected"

    Write-Step "Reading connected clients."
    $clients = Invoke-ApiRequest -Uri "$apiBaseUrl/api/connection/clients" -Method GET
    $summary.connectedClientsReturned = ($clients.clients.Count -ge 1) -and -not [string]::IsNullOrWhiteSpace([string]$clients.masterClientId)

    Write-Step "Exercising InitOrder."
    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/system-order/init" `
        -Method POST `
        -Body @{ systemOrderJson = '{"namespace":"SelfTest","types":[]}' } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.initOrderAccepted = $true

    Write-Step "Exercising ChangeTask."
    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/commands/change-task" `
        -Method POST `
        -Body @{ task = 3; time = 9 } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.changeTaskAccepted = $true

    Write-Step "Exercising Reconnect."
    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/commands/reconnect" `
        -Method POST `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.reconnectAccepted = $true

    Write-Step "Exercising Restart."
    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/commands/restart" `
        -Method POST `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.restartAccepted = $true

    Write-Step "Exercising ToggleConsole and ToggleRT_Message."
    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/commands/toggle-console" `
        -Method POST `
        -Body @{ showConsole = $false } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.toggleConsoleAccepted = $true

    Invoke-ApiRequest `
        -Uri "$apiBaseUrl/api/commands/toggle-rt-messages" `
        -Method POST `
        -Body @{ enabled = $true } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty
    $summary.toggleRtMessagesAccepted = $true

    Write-Step "Reading one heartbeat payload from SSE bridge."
    $heartbeat = Read-HeartbeatEvent -Uri $heartbeatUrl -TimeoutSeconds $HeartbeatTimeoutSeconds
    $summary.heartbeatReceived = $null -ne $heartbeat -and ($heartbeat.PSObject.Properties.Name -contains "connectionState")

    $requiredFlags = @(
        "grpcPortReachable",
        "gatewayConnected",
        "connectedClientsReturned",
        "initOrderAccepted",
        "changeTaskAccepted",
        "reconnectAccepted",
        "restartAccepted",
        "toggleConsoleAccepted",
        "toggleRtMessagesAccepted",
        "heartbeatReceived"
    )

    $failed = @($requiredFlags | Where-Object { -not [bool]$summary[$_] })
    if ($failed.Count -gt 0) {
        throw "Self-test verification failed. Missing checks: $($failed -join ', ')"
    }

    Write-Step "Self-test server verification completed."
    $summary | ConvertTo-Json -Depth 25
}
catch {
    $summary | ConvertTo-Json -Depth 25 | Write-Host
    throw
}
finally {
    if ($apiProcess) {
        Stop-SpawnedProcess -Process $apiProcess.Process
    }

    if ($selfTestServer) {
        Stop-SpawnedProcess -Process $selfTestServer.Process
    }
}
