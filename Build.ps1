$ErrorActionPreference = "Stop"
dotnet build -c Release --no-incremental
$dllPath = Join-Path $PSScriptRoot "bin\Release\net472\RavenfieldHarmonyOptimizer.dll"
$pluginsDir = "C:\Program Files (x86)\Steam\steamapps\common\Ravenfield\BepInEx\plugins"

if (Test-Path $dllPath) {
    New-Item -ItemType Directory -Force -Path $pluginsDir | Out-Null
    Copy-Item $dllPath -Destination $pluginsDir -Force -Verbose
    Write-Host "Installed RavenfieldHarmonyOptimizer.dll to $pluginsDir" -ForegroundColor Green
} else {
    Write-Error "DLL not found at $dllPath"
}
