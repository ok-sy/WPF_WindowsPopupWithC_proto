param(
    # Preset name in wpf-api-targets.json (Local = this PC's Git server, Closed = closed network).
    [ValidateSet('Local', 'Closed')]
    [string]$Target,

    # Optional overrides. A value given here wins over the preset value.
    [string]$BaseUrl,
    [string]$QueryPath,
    [string]$ResultPath,
    [string]$LoginPath,
    [string]$SsoUrl,

    # Print the current values only (no change).
    [switch]$Show,

    # Print what would change without writing the file.
    [switch]$WhatIf,

    [string]$SettingsPath = (Join-Path $PSScriptRoot '..\popup-frameWork\Popup\appsettings.json'),
    [string]$PresetPath = (Join-Path $PSScriptRoot 'wpf-api-targets.json')
)

# Sets the WPF agent server address and API paths in popup-frameWork/Popup/appsettings.json
# (PopupApi.BaseUrl, PopupApi.QueryPath, PopupApi.ResultPath, PopupApi.Auth.LoginPath, PopupApi.Auth.SsoUrl).
# Only the value of each line is replaced, so the comments and layout of appsettings.json are kept.
# Release builds embed appsettings.json, so run this script BEFORE building the closed-network EXE.
# Guide: popup-frameWork/README.md "4-1. API address and paths (Local / Closed)".

$ErrorActionPreference = 'Stop'

# key -> line pattern. Top-level PopupApi keys use 4 spaces, Auth keys use 6 spaces.
# DemoApiTargets keeps BaseUrl/LoginPath inline ({ "BaseUrl": ... }), so it never matches these line patterns.
$fields = [ordered]@{
    BaseUrl    = '(?m)^(    "BaseUrl":\s*")([^"]*)(")'
    QueryPath  = '(?m)^(    "QueryPath":\s*")([^"]*)(")'
    ResultPath = '(?m)^(    "ResultPath":\s*")([^"]*)(")'
    LoginPath  = '(?m)^(      "LoginPath":\s*")([^"]*)(")'
    SsoUrl     = '(?m)^(      "SsoUrl":\s*")([^"]*)(")'
}
$required = @('BaseUrl', 'QueryPath', 'ResultPath')

$SettingsPath = (Resolve-Path $SettingsPath).Path
$text = [IO.File]::ReadAllText($SettingsPath)

function Get-Current([string]$name) {
    $found = [regex]::Matches($text, $fields[$name])
    if ($found.Count -ne 1) {
        throw "$name line not found exactly once in $SettingsPath (found $($found.Count)). Add `"$name`" under PopupApi as in the repository appsettings.json."
    }
    return $found[0].Groups[2].Value
}

function Format-Path([string]$value) {
    $value = $value.Trim().TrimEnd('/')
    if ($value.Length -gt 0 -and -not $value.StartsWith('/')) { $value = '/' + $value }
    return $value
}

Write-Host "Settings: $SettingsPath"
if ($Show -or -not ($Target -or $BaseUrl -or $QueryPath -or $ResultPath -or $LoginPath -or $SsoUrl)) {
    foreach ($name in $fields.Keys) { Write-Host ("  {0,-10} = {1}" -f $name, (Get-Current $name)) }
    if (-not $Show) { Write-Host "Use -Target Local|Closed or a value parameter (e.g. -BaseUrl) to change." }
    return
}

# 1) preset values, 2) explicit parameters
$wanted = @{}
if ($Target) {
    $presets = Get-Content -Raw -Encoding UTF8 $PresetPath | ConvertFrom-Json
    $preset = $presets.$Target
    if (-not $preset) { throw "Preset '$Target' not found in $PresetPath." }
    foreach ($name in $fields.Keys) {
        $value = [string]$preset.$name
        if ($value.Trim().Length -gt 0) { $wanted[$name] = $value.Trim() }
    }
}
foreach ($name in $fields.Keys) {
    $given = Get-Variable -Name $name -ValueOnly
    if ($PSBoundParameters.ContainsKey($name)) { $wanted[$name] = $given.Trim() }
}
foreach ($name in @('QueryPath', 'ResultPath', 'LoginPath')) {
    if ($wanted.ContainsKey($name)) { $wanted[$name] = Format-Path $wanted[$name] }
}
if ($wanted.ContainsKey('BaseUrl')) { $wanted['BaseUrl'] = $wanted['BaseUrl'].TrimEnd('/') }

# A target switch must not leave the previous environment's address in place.
if ($Target) {
    $missing = $required | Where-Object { -not $wanted.ContainsKey($_) -or $wanted[$_].Length -eq 0 }
    if ($missing) {
        throw "Preset '$Target' has empty value(s): $($missing -join ', '). Fill them in $PresetPath (once) or pass them as parameters."
    }
}
if ($wanted.ContainsKey('BaseUrl') -and $wanted['BaseUrl'] -notmatch '^https?://') {
    throw "BaseUrl must start with http:// or https:// : $($wanted['BaseUrl'])"
}

$changed = 0
foreach ($name in $fields.Keys) {
    $current = Get-Current $name
    if (-not $wanted.ContainsKey($name)) {
        $note = if ($Target) { "kept - empty in preset '$Target', fill it if this environment differs" } else { 'kept' }
        Write-Host ("  {0,-10} = {1}  ({2})" -f $name, $current, $note)
        continue
    }
    $value = $wanted[$name]
    if ($value -eq $current) {
        Write-Host ("  {0,-10} = {1}  (same)" -f $name, $current)
        continue
    }
    Write-Host ("  {0,-10} : {1}  ->  {2}" -f $name, $current, $value)
    $escaped = $value.Replace('\', '\\').Replace('"', '\"').Replace('$', '$$')
    $text = [regex]::Replace($text, $fields[$name], '${1}' + $escaped + '${3}')
    $changed++
}

if ($changed -eq 0) { Write-Host 'No change.'; return }
if ($WhatIf) { Write-Host "WhatIf: $changed value(s) would change. File not written."; return }

# Keep UTF-8 without BOM and the original line endings.
[IO.File]::WriteAllText($SettingsPath, $text, (New-Object Text.UTF8Encoding $false))
Write-Host "Updated $changed value(s). Rebuild the EXE (Release embeds appsettings.json), e.g. scripts\build-wpf-offline.ps1 -SingleFile"
