param(
    [string]$GrpcHost = "localhost",
    [int]$GrpcPort = 7179,
    [switch]$GrpcUseTls,
    [int]$ApiPort = 5067,
    [string]$ApiBaseUrl = "",
    [string]$UiBaseUrl = "http://localhost:5173",
    [string]$SystemOrderPath = "Info\SystemOrder.cs",
    [string]$SelfTestServerProject = "src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj",
    [switch]$NoSelfTestServer,
    [int]$StartupTimeoutSeconds = 45,
    [int]$SelfTestStartupTimeoutSeconds = 30,
    [int]$HeartbeatTimeoutSeconds = 20,
    [int]$TaskValue = 1,
    [int]$TaskTime = 0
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

function Resolve-PathUnderRepo {
    param(
        [string]$RepoRoot,
        [string]$PathValue
    )

    if ([System.IO.Path]::IsPathRooted($PathValue)) {
        return [System.IO.Path]::GetFullPath($PathValue)
    }

    return [System.IO.Path]::GetFullPath((Join-Path $RepoRoot $PathValue))
}

function ConvertTo-RepoRelativePath {
    param(
        [string]$RepoRoot,
        [string]$AbsolutePath
    )

    return [System.IO.Path]::GetRelativePath($RepoRoot, $AbsolutePath).Replace("\", "/")
}

function Get-TrimmedBaseUrl {
    param([string]$Value)

    return $Value.TrimEnd("/")
}

function Test-TcpPort {
    param(
        [string]$HostName,
        [int]$Port,
        [int]$TimeoutMilliseconds = 1500
    )

    $client = [System.Net.Sockets.TcpClient]::new()

    try {
        $asyncResult = $client.BeginConnect($HostName, $Port, $null, $null)
        if (-not $asyncResult.AsyncWaitHandle.WaitOne($TimeoutMilliseconds, $false)) {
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

function Invoke-ApiRequest {
    param(
        [string]$Uri,
        [string]$Method = "GET",
        $Body = $null,
        [int[]]$ExpectedStatus = @(200),
        [switch]$AllowEmpty
    )

    $requestParams = @{
        Uri                = $Uri
        Method             = $Method
        Headers            = @{ Accept = "application/json" }
        SkipHttpErrorCheck = $true
    }

    if ($null -ne $Body) {
        $requestParams.ContentType = "application/json"
        $requestParams.Body = $Body | ConvertTo-Json -Depth 25
    }

    $response = Invoke-WebRequest @requestParams
    $statusCode = [int]$response.StatusCode

    if ($ExpectedStatus -notcontains $statusCode) {
        $details = if ([string]::IsNullOrWhiteSpace($response.Content)) {
            ""
        }
        else {
            "`n$($response.Content.Trim())"
        }

        throw "Request '$Method $Uri' returned unexpected status $statusCode.$details"
    }

    if ($AllowEmpty.IsPresent -or [string]::IsNullOrWhiteSpace($response.Content)) {
        return $null
    }

    return $response.Content | ConvertFrom-Json -Depth 25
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

function Start-ApiProcess {
    param(
        [string]$RepoRoot,
        [string]$ApiBaseUrlValue,
        [string]$GrpcHostValue,
        [int]$GrpcPortValue,
        [bool]$UseTlsValue
    )

    $stdoutPath = Join-Path $env:TEMP ("react-grpc-ui-live-api-{0}.stdout.log" -f [Guid]::NewGuid().ToString("N"))
    $stderrPath = Join-Path $env:TEMP ("react-grpc-ui-live-api-{0}.stderr.log" -f [Guid]::NewGuid().ToString("N"))
    $grpcUseTlsValue = if ($UseTlsValue) { "true" } else { "false" }
    $previousEnvironment = @{
        ASPNETCORE_ENVIRONMENT = $env:ASPNETCORE_ENVIRONMENT
        ASPNETCORE_URLS        = $env:ASPNETCORE_URLS
        Gateway__Host         = $env:Gateway__Host
        Gateway__Port         = $env:Gateway__Port
        Gateway__UseTls       = $env:Gateway__UseTls
    }

    try {
        $env:ASPNETCORE_ENVIRONMENT = "Development"
        $env:ASPNETCORE_URLS = $ApiBaseUrlValue
        $env:Gateway__Host = $GrpcHostValue
        $env:Gateway__Port = "$GrpcPortValue"
        $env:Gateway__UseTls = $grpcUseTlsValue

        $process = Start-Process -FilePath "dotnet" `
            -ArgumentList "run", "--project", "src\GrpcBridge.Api\GrpcBridge.Api.csproj" `
            -WorkingDirectory $RepoRoot `
            -PassThru `
            -RedirectStandardOutput $stdoutPath `
            -RedirectStandardError $stderrPath
    }
    finally {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment.ASPNETCORE_ENVIRONMENT
        $env:ASPNETCORE_URLS = $previousEnvironment.ASPNETCORE_URLS
        $env:Gateway__Host = $previousEnvironment.Gateway__Host
        $env:Gateway__Port = $previousEnvironment.Gateway__Port
        $env:Gateway__UseTls = $previousEnvironment.Gateway__UseTls
    }

    return [pscustomobject]@{
        Process    = $process
        StdoutPath = $stdoutPath
        StderrPath = $stderrPath
    }
}

function Start-SelfTestServerProcess {
    param(
        [string]$RepoRoot,
        [string]$ProjectPath,
        [string]$HostValue,
        [int]$PortValue
    )

    $stdoutPath = Join-Path $env:TEMP ("react-grpc-ui-live-selftestserver-{0}.stdout.log" -f [Guid]::NewGuid().ToString("N"))
    $stderrPath = Join-Path $env:TEMP ("react-grpc-ui-live-selftestserver-{0}.stderr.log" -f [Guid]::NewGuid().ToString("N"))
    $previousEnvironment = @{
        ASPNETCORE_ENVIRONMENT  = $env:ASPNETCORE_ENVIRONMENT
        SelfTestServer__Host    = $env:SelfTestServer__Host
        SelfTestServer__Port    = $env:SelfTestServer__Port
    }

    try {
        $env:ASPNETCORE_ENVIRONMENT = "Development"
        $env:SelfTestServer__Host = $HostValue
        $env:SelfTestServer__Port = "$PortValue"

        $process = Start-Process -FilePath "dotnet" `
            -ArgumentList "run", "--project", $ProjectPath `
            -WorkingDirectory $RepoRoot `
            -PassThru `
            -RedirectStandardOutput $stdoutPath `
            -RedirectStandardError $stderrPath
    }
    finally {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment.ASPNETCORE_ENVIRONMENT
        $env:SelfTestServer__Host = $previousEnvironment.SelfTestServer__Host
        $env:SelfTestServer__Port = $previousEnvironment.SelfTestServer__Port
    }

    return [pscustomobject]@{
        Process    = $process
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

function Get-LogTail {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return ""
    }

    return (Get-Content -LiteralPath $Path -Tail 40) -join [Environment]::NewLine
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
        throw "SSE request '$Uri' failed with status $([int]$response.StatusCode)."
    }

    $stream = $response.Content.ReadAsStream()
    $reader = [System.IO.StreamReader]::new($stream)
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $currentEvent = "message"
    $statusPayload = $null
    $signalPayload = $null

    try {
        while ($stopwatch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
            if ($reader.EndOfStream) {
                Start-Sleep -Milliseconds 100
                continue
            }

            $line = $reader.ReadLine()

            if ($null -eq $line) {
                Start-Sleep -Milliseconds 50
                continue
            }

            if ([string]::IsNullOrWhiteSpace($line)) {
                $currentEvent = "message"
                continue
            }

            if ($line.StartsWith("event:")) {
                $currentEvent = $line.Substring(6).Trim()
                continue
            }

            if (-not $line.StartsWith("data:")) {
                continue
            }

            $payloadText = $line.Substring(5).Trim()
            if ([string]::IsNullOrWhiteSpace($payloadText)) {
                continue
            }

            $payload = $payloadText | ConvertFrom-Json -Depth 25

            switch ($currentEvent) {
                "status" {
                    $statusPayload = $payload
                }
                "signals" {
                    $signalPayload = $payload
                }
                default {
                    return [pscustomobject]@{
                        Heartbeat = $payload
                        Status    = $statusPayload
                        Signals   = $signalPayload
                    }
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

    throw "Timed out waiting for a heartbeat event from '$Uri'."
}

function Test-UiRoute {
    param([string]$Uri)

    try {
        $response = Invoke-WebRequest -Uri $Uri -Method GET -SkipHttpErrorCheck
        $statusCode = [int]$response.StatusCode
        return [pscustomobject]@{
            Uri         = $Uri
            Reachable   = $statusCode -ge 200 -and $statusCode -lt 400
            StatusCode  = $statusCode
            Error       = $null
        }
    }
    catch {
        return [pscustomobject]@{
            Uri         = $Uri
            Reachable   = $false
            StatusCode  = $null
            Error       = $_.Exception.Message
        }
    }
}

$repoRoot = Resolve-RepoRoot
$resolvedSystemOrderPath = Resolve-PathUnderRepo -RepoRoot $repoRoot -PathValue $SystemOrderPath

if (-not (Test-Path -LiteralPath $resolvedSystemOrderPath -PathType Leaf)) {
    throw "SystemOrder source file '$resolvedSystemOrderPath' was not found."
}

$resolvedApiBaseUrl = if ([string]::IsNullOrWhiteSpace($ApiBaseUrl)) {
    "http://localhost:$ApiPort"
}
else {
    Get-TrimmedBaseUrl -Value $ApiBaseUrl
}

$resolvedUiBaseUrl = Get-TrimmedBaseUrl -Value $UiBaseUrl
$healthUrl = "$resolvedApiBaseUrl/health"
$runtimeTargetUrl = "$resolvedApiBaseUrl/api/runtime/target"
$heartbeatUrl = "$resolvedApiBaseUrl/api/stream/heartbeat"
$gatewayScheme = if ($GrpcUseTls.IsPresent) { "https" } else { "http" }
$gatewayAddress = "{0}://{1}:{2}" -f $gatewayScheme, $GrpcHost, $GrpcPort
$sourceText = Get-Content -LiteralPath $resolvedSystemOrderPath -Raw
$relativeSystemOrderPath = ConvertTo-RepoRelativePath -RepoRoot $repoRoot -AbsolutePath $resolvedSystemOrderPath

$summary = [ordered]@{
    gatewayAddress                = $gatewayAddress
    apiBaseUrl                    = $resolvedApiBaseUrl
    uiBaseUrl                     = $resolvedUiBaseUrl
    systemOrderPath               = $relativeSystemOrderPath
    grpcPortReachable             = $false
    selfTestServerStartedByScript = $false
    apiStartedByScript            = $false
    parserJsonVerified            = $false
    gatewayConnected              = $false
    initOrderAccepted             = $false
    changeTaskAccepted            = $false
    toggleConsoleAccepted         = $false
    heartbeatReceived             = $false
    heartbeatConnection           = $null
    heartbeatTask                 = $null
    heartbeatStatus               = $null
    uiRouteChecks                 = @()
}

$spawnedApi = $null
$spawnedSelfTestServer = $null

try {
    $summary.grpcPortReachable = Test-TcpPort -Host $GrpcHost -Port $GrpcPort

    if ($summary.grpcPortReachable) {
        Write-Step "Detected a live gRPC target at $gatewayAddress."
    }
    elseif (-not $NoSelfTestServer.IsPresent) {
        $resolvedSelfTestProject = Resolve-PathUnderRepo -RepoRoot $repoRoot -PathValue $SelfTestServerProject
        if (Test-Path -LiteralPath $resolvedSelfTestProject -PathType Leaf) {
            Write-Step "No gRPC listener at $gatewayAddress. Starting the repo-local self-test server."
            $spawnedSelfTestServer = Start-SelfTestServerProcess `
                -RepoRoot $repoRoot `
                -ProjectPath $SelfTestServerProject `
                -HostValue $GrpcHost `
                -PortValue $GrpcPort

            $summary.selfTestServerStartedByScript = $true

            $deadline = [DateTimeOffset]::UtcNow.AddSeconds($SelfTestStartupTimeoutSeconds)
            while ([DateTimeOffset]::UtcNow -lt $deadline) {
                if (Test-TcpPort -Host $GrpcHost -Port $GrpcPort) {
                    $summary.grpcPortReachable = $true
                    break
                }
                Start-Sleep -Milliseconds 500
            }

            if (-not $summary.grpcPortReachable) {
                $selfTestStdout = Get-LogTail -Path $spawnedSelfTestServer.StdoutPath
                $selfTestStderr = Get-LogTail -Path $spawnedSelfTestServer.StderrPath
                throw "Self-test server did not open port $GrpcPort within $SelfTestStartupTimeoutSeconds seconds.`nSTDOUT:`n$selfTestStdout`nSTDERR:`n$selfTestStderr"
            }

            Write-Step "Self-test server is listening at $gatewayAddress."
        }
        else {
            Write-Warning "No TCP listener responded at $gatewayAddress and self-test server project '$resolvedSelfTestProject' was not found. The live proof will fail when it needs a real gRPC connection."
        }
    }
    else {
        Write-Warning "No TCP listener responded at $gatewayAddress. The script will continue through API startup and parse validation, but the live proof will fail once it needs a real gRPC connection."
    }

    if (-not (Wait-ForHttpReady -Uri $healthUrl -TimeoutSeconds 2)) {
        Write-Step "Launching GrpcBridge.Api at $resolvedApiBaseUrl."
        $spawnedApi = Start-ApiProcess `
            -RepoRoot $repoRoot `
            -ApiBaseUrlValue $resolvedApiBaseUrl `
            -GrpcHostValue $GrpcHost `
            -GrpcPortValue $GrpcPort `
            -UseTlsValue $GrpcUseTls.IsPresent

        $summary.apiStartedByScript = $true

        if (-not (Wait-ForHttpReady -Uri $healthUrl -TimeoutSeconds $StartupTimeoutSeconds)) {
            $stdoutTail = Get-LogTail -Path $spawnedApi.StdoutPath
            $stderrTail = Get-LogTail -Path $spawnedApi.StderrPath
            throw "GrpcBridge.Api did not become ready at $healthUrl within $StartupTimeoutSeconds seconds.`nSTDOUT:`n$stdoutTail`nSTDERR:`n$stderrTail"
        }
    }
    else {
        Write-Step "Reusing an already-running API at $resolvedApiBaseUrl."
    }

    Write-Step "Verifying runtime configuration."
    $runtime = Invoke-ApiRequest -Uri $runtimeTargetUrl -Method GET

    if ($runtime.host -ne $GrpcHost -or [int]$runtime.port -ne $GrpcPort -or [bool]$runtime.useTls -ne $GrpcUseTls.IsPresent) {
        throw "Runtime target endpoint reported '$($runtime.address)' instead of the requested gateway target '$gatewayAddress'."
    }

    Write-Step "Parsing '$relativeSystemOrderPath' through the gateway."
    $parseResponse = Invoke-ApiRequest `
        -Uri "$resolvedApiBaseUrl/api/system-order/parse" `
        -Method POST `
        -Body @{
            sourceText = $sourceText
            sourcePath = $relativeSystemOrderPath
        }

    $schema = $parseResponse.schemaJson | ConvertFrom-Json -Depth 50
    $systemOrderType = $schema.types | Where-Object { $_.name -eq "SystemOrder" } | Select-Object -First 1

    if ($schema.namespace -ne "nEnums.SystemOrderGeneric" -or $null -eq $systemOrderType) {
        throw "Canonical SystemOrder JSON did not include the expected namespace/type pair."
    }

    $summary.parserJsonVerified = $true

    Write-Step "Connecting the gateway session to the live gRPC server."
    Invoke-ApiRequest `
        -Uri "$resolvedApiBaseUrl/api/connection/connect" `
        -Method POST `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty

    $connectionStatus = Invoke-ApiRequest -Uri "$resolvedApiBaseUrl/api/connection/status" -Method GET

    if ($connectionStatus.status -ne "connected") {
        throw "Gateway connection status after connect was '$($connectionStatus.status)' instead of 'connected'."
    }

    $summary.gatewayConnected = $true

    Write-Step "Submitting InitOrder with canonical JSON."
    Invoke-ApiRequest `
        -Uri "$resolvedApiBaseUrl/api/system-order/init" `
        -Method POST `
        -Body @{ systemOrderJson = $parseResponse.schemaJson } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty

    $summary.initOrderAccepted = $true

    Write-Step "Exercising ChangeTask."
    Invoke-ApiRequest `
        -Uri "$resolvedApiBaseUrl/api/commands/change-task" `
        -Method POST `
        -Body @{
            task = $TaskValue
            time = $TaskTime
        } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty

    $summary.changeTaskAccepted = $true

    Write-Step "Exercising ToggleConsole."
    Invoke-ApiRequest `
        -Uri "$resolvedApiBaseUrl/api/commands/toggle-console" `
        -Method POST `
        -Body @{ showConsole = $false } `
        -ExpectedStatus @(200, 202, 204) `
        -AllowEmpty

    $summary.toggleConsoleAccepted = $true

    Write-Step "Reading the browser-safe heartbeat stream."
    $heartbeatEvent = Read-HeartbeatEvent -Uri $heartbeatUrl -TimeoutSeconds $HeartbeatTimeoutSeconds
    $heartbeat = $heartbeatEvent.Heartbeat

    if ($null -eq $heartbeat -or -not ($heartbeat.PSObject.Properties.Name -contains "connectionState")) {
        throw "Heartbeat stream did not produce a valid heartbeat payload."
    }

    $summary.heartbeatReceived = $true
    $summary.heartbeatConnection = $heartbeat.connectionState
    $summary.heartbeatTask = $heartbeat.task
    $summary.heartbeatStatus = $heartbeat.systemStatus

    Write-Step "Checking UI route reachability at $resolvedUiBaseUrl."
    foreach ($route in @("/connection", "/system-order", "/telemetry")) {
        $summary.uiRouteChecks += Test-UiRoute -Uri ("{0}{1}" -f $resolvedUiBaseUrl, $route)
    }

    $reachableUiRoutes = @($summary.uiRouteChecks | Where-Object { $_.Reachable })
    if ($reachableUiRoutes.Count -lt 3) {
        Write-Warning ("UI routes: {0}/3 reachable at $resolvedUiBaseUrl. Start the UI dev server with: Set-Location ui; npm run dev -- --host localhost --port 5173. Use verify-ui-host.ps1 to smoke-test routes independently." -f $reachableUiRoutes.Count)
    }
    else {
        Write-Step "All 3 UI routes are reachable at $resolvedUiBaseUrl."
    }

    Write-Step "Live gateway proof completed."
    $summary | ConvertTo-Json -Depth 25
}
catch {
    $summary | ConvertTo-Json -Depth 25 | Write-Host
    throw
}
finally {
    if ($null -ne $spawnedApi) {
        Stop-SpawnedProcess -Process $spawnedApi.Process
    }

    if ($null -ne $spawnedSelfTestServer) {
        Stop-SpawnedProcess -Process $spawnedSelfTestServer.Process
    }
}
