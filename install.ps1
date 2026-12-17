# Installs Push Parameters for Revit 2025, current Windows user only.
# Revit 2025 must be restarted afterwards to load it. If Revit has already loaded an
# older version, close Revit first (the DLL is locked while Revit runs).
$ErrorActionPreference = 'Stop'
$root   = $PSScriptRoot
$addins = Join-Path $env:APPDATA 'Autodesk\Revit\Addins\2025'
$target = Join-Path $addins 'PushParameters'
$build  = Join-Path $root 'src\PushParameters\bin\Release\net10.0-windows'

if (-not (Test-Path (Join-Path $build 'PushParameters.dll'))) {
    & dotnet build (Join-Path $root 'src\PushParameters') -c Release -nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
}
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $build 'PushParameters.dll'), (Join-Path $build 'PushParameters.deps.json') $target -Force
Copy-Item (Join-Path $root 'PushParameters.addin') $addins -Force
Write-Host "Installed to $addins (manifest) and $target (DLL). Restart Revit 2025."
