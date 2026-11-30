param(
    # Port of the reference server (default 18080 = application.properties server.port).
    [int]$Port = 18080,

    # Start in the background and return (the process id is printed). Default: run in this window, stop with Ctrl+C.
    [switch]$Background,

    # Print the java command only.
    [switch]$WhatIf,

    [string]$SettingsPath = (Join-Path $PSScriptRoot '..\popup-frameWork\Popup\appsettings.json'),
    [string]$JarPath = (Join-Path $PSScriptRoot '..\wpf-api-reference\target\wpf-api-reference-0.1.0.jar'),
    [string]$JavaHome = $env:JAVA_HOME
)

# Runs wpf-api-reference (DB-less reference server) with the SAME API paths as the WPF agent:
# reads PopupApi.QueryPath, PopupApi.ResultPath and PopupApi.Auth.LoginPath from popup-frameWork/Popup/appsettings.json
# and passes them as --reference.query-path / --reference.result-path / --reference.login-path.
# No Java rebuild is needed when the paths change. Guide: wpf-api-reference/README.md "WPF appsettings paths".

$ErrorActionPreference = 'Stop'

$SettingsPath = (Resolve-Path $SettingsPath).Path
$text = [IO.File]::ReadAllText($SettingsPath)

# Same line patterns as set-wpf-api-target.ps1 (top-level PopupApi keys = 4 spaces, Auth keys = 6 spaces).
function Read-Setting([string]$pattern, [string]$name, [string]$fallback) {
    $found = [regex]::Matches($text, $pattern)
    if ($found.Count -eq 0) { Write-Host "  $name not in appsettings -> default $fallback"; return $fallback }
    if ($found.Count -gt 1) { throw "$name found more than once in $SettingsPath." }
    $value = $found[0].Groups[1].Value.Trim().TrimEnd('/')
    if ($value.Length -eq 0) { return $fallback }
    if (-not $value.StartsWith('/')) { $value = '/' + $value }
    return $value
}

$queryPath  = Read-Setting '(?m)^    "QueryPath":\s*"([^"]*)"'  'QueryPath'  '/p/api/wpf/popups'
$resultPath = Read-Setting '(?m)^    "ResultPath":\s*"([^"]*)"' 'ResultPath' '/p/api/wpf/popups/results'
$loginPath  = Read-Setting '(?m)^      "LoginPath":\s*"([^"]*)"' 'LoginPath' '/p/api/wpf/auth/login'

if (-not (Test-Path $JarPath)) {
    throw "Jar not found: $JarPath`nBuild it first in wpf-api-reference: mvn package (see wpf-api-reference/README.md)."
}
$JarPath = (Resolve-Path $JarPath).Path

# Java 17+: -JavaHome, JAVA_HOME, C:\Program Files\Java\jdk-17*, then java on PATH.
$java = $null
foreach ($homeDir in @($JavaHome) + @(Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-1[7-9]*' -ErrorAction SilentlyContinue | Sort-Object Name -Descending | ForEach-Object FullName) + @(Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-2*' -ErrorAction SilentlyContinue | ForEach-Object FullName)) {
    if ($homeDir -and (Test-Path (Join-Path $homeDir 'bin\java.exe'))) { $java = Join-Path $homeDir 'bin\java.exe'; break }
}
if (-not $java) { $java = (Get-Command java -ErrorAction SilentlyContinue).Source }
if (-not $java) { throw 'java.exe (17+) not found. Set JAVA_HOME or pass -JavaHome.' }

$arguments = @('-jar', $JarPath, "--server.port=$Port",
    "--reference.query-path=$queryPath", "--reference.result-path=$resultPath", "--reference.login-path=$loginPath")

Write-Host "Settings : $SettingsPath"
Write-Host "Java     : $java"
Write-Host "Paths    : query=$queryPath  result=$resultPath  login=$loginPath"
Write-Host "URL      : http://127.0.0.1:$Port  (use this as Base URL in API Demo, without /p)"
if ($WhatIf) { Write-Host ("WhatIf: `"$java`" " + ($arguments -join ' ')); return }

if ($Background) {
    $process = Start-Process -FilePath $java -ArgumentList $arguments -PassThru -WindowStyle Hidden
    Write-Host "Started in background. PID $($process.Id). Stop: Stop-Process -Id $($process.Id)"
    return
}
Write-Host 'Running. Stop with Ctrl+C.'
& $java @arguments
