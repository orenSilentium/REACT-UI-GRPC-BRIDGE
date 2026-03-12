param(
    [string]$GrpcHost = "localhost",
    [int]$GrpcPort = 7179,
    [switch]$GrpcUseTls,
    [int]$ApiPort = 5067,
    [int]$UiPort = 5173,
    [switch]$NoSelfTestServer
)

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$apiProjectPath = Join-Path $repoRoot "src\GrpcBridge.Api\GrpcBridge.Api.csproj"
$uiPackagePath = Join-Path $repoRoot "ui\package.json"
$selfTestProjectPath = Join-Path $repoRoot "src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj"

if (-not (Test-Path -LiteralPath $apiProjectPath -PathType Leaf)) {
    throw "Unable to find API project at '$apiProjectPath'. Run this script from the repository scripts folder."
}

if (-not (Test-Path -LiteralPath $uiPackagePath -PathType Leaf)) {
    throw "Unable to find UI package.json at '$uiPackagePath'."
}

$uiNodeModulesPath = Join-Path $repoRoot "ui\node_modules"
if (-not (Test-Path -LiteralPath $uiNodeModulesPath -PathType Container)) {
    Write-Host "Installing UI dependencies (npm install)..." -ForegroundColor DarkGray
    & npm --prefix (Join-Path $repoRoot "ui") install --silent
}

$gatewayScheme = if ($GrpcUseTls.IsPresent) { "https" } else { "http" }
$gatewayAddress = "{0}://{1}:{2}" -f $gatewayScheme, $GrpcHost, $GrpcPort
$apiAddress = "http://localhost:$ApiPort"
$uiAddress = "http://localhost:$UiPort"
$grpcUseTlsValue = if ($GrpcUseTls.IsPresent) { "true" } else { "false" }

Write-Host "Starting React + gRPC bridge runtime..." -ForegroundColor Cyan
Write-Host "Gateway target: $gatewayAddress" -ForegroundColor DarkGray
Write-Host "API address:    $apiAddress" -ForegroundColor DarkGray
Write-Host "UI address:     $uiAddress" -ForegroundColor DarkGray

$launchedProcesses = [System.Collections.Generic.List[PSCustomObject]]::new()

# Start the repo-local self-test server when the default gRPC target is used and no external
# server has been provided via -NoSelfTestServer.
if (-not $NoSelfTestServer.IsPresent -and $GrpcHost -eq "localhost" -and (Test-Path -LiteralPath $selfTestProjectPath -PathType Leaf)) {
    Write-Host "Starting repo-local self-test server on port $GrpcPort..." -ForegroundColor DarkGray

    $selfTestCommand = @"
Set-Location '$repoRoot'
`$env:ASPNETCORE_ENVIRONMENT = 'Development'
`$env:ASPNETCORE_URLS = 'http://localhost:$GrpcPort'
dotnet run --project 'src\SubProcessInterface.SelfTestServer\SubProcessInterface.SelfTestServer.csproj'
"@

    $selfTestProcess = Start-Process -FilePath "pwsh" -ArgumentList "-NoExit", "-Command", $selfTestCommand -PassThru
    $launchedProcesses.Add([PSCustomObject]@{ Name = "Self-test server"; PID = $selfTestProcess.Id; Address = "http://localhost:$GrpcPort" })
    Start-Sleep -Seconds 2
}

$apiCommand = @"
Set-Location '$repoRoot'
`$env:ASPNETCORE_ENVIRONMENT = 'Development'
`$env:ASPNETCORE_URLS = '$apiAddress'
`$env:Gateway__Host = '$GrpcHost'
`$env:Gateway__Port = '$GrpcPort'
`$env:Gateway__UseTls = '$grpcUseTlsValue'
dotnet run --project 'src\GrpcBridge.Api\GrpcBridge.Api.csproj'
"@

$uiCommand = @"
Set-Location '$repoRoot'
`$env:VITE_GATEWAY_BASE_URL = '$apiAddress'
npm --prefix ui run dev -- --host localhost --port $UiPort
"@

$apiProcess = Start-Process -FilePath "pwsh" -ArgumentList "-NoExit", "-Command", $apiCommand -PassThru
$launchedProcesses.Add([PSCustomObject]@{ Name = "API"; PID = $apiProcess.Id; Address = $apiAddress })
Start-Sleep -Seconds 2
$uiProcess = Start-Process -FilePath "pwsh" -ArgumentList "-NoExit", "-Command", $uiCommand -PassThru
$launchedProcesses.Add([PSCustomObject]@{ Name = "UI"; PID = $uiProcess.Id; Address = $uiAddress })

Write-Host ""
Write-Host "Launched processes:" -ForegroundColor Green
foreach ($p in $launchedProcesses) {
    Write-Host ("- {0} (PID {1}): {2}" -f $p.Name, $p.PID, $p.Address)
}
Write-Host ""
Write-Host "Use Stop-Process -Id <pid> to terminate any process." -ForegroundColor Yellow
Write-Host "To use an external gRPC target instead of the self-test server, pass -NoSelfTestServer." -ForegroundColor Yellow
