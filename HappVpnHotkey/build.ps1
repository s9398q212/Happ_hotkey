# Builds HappVpnHotkey.exe with the C# compiler that ships with Windows.
# Run:  powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'csc.exe not found. .NET Framework 4.x is required (it is included with Windows 10/11).'
}

$icon = Join-Path $root 'happ.ico'
if (-not (Test-Path $icon)) {
    & (Join-Path $root 'make-icon.ps1')
}

$source = Join-Path $root 'HappVpnHotkey.cs'
$manifest = Join-Path $root 'app.manifest'
$output = Join-Path $root 'HappVpnHotkey.exe'

if (Get-Process HappVpnHotkey -ErrorAction SilentlyContinue) {
    throw 'HappVpnHotkey.exe is running. Exit it from the tray menu (Выход) before rebuilding.'
}

if (Test-Path $output) {
    Remove-Item $output -Force
}

& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
    "/win32icon:$icon" "/win32manifest:$manifest" "/out:$output" $source

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE."
}

$info = Get-Item $output
Write-Host ("Built: {0} ({1:N0} bytes)" -f $info.FullName, $info.Length)
