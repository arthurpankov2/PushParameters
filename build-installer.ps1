# Builds the add-in, then publishes the one-file installer to dist\PushParameters-Setup-v<version>.exe
# plus a matching .sha256 file. Requires the .NET 10 SDK. The end user needs no .NET runtime.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
[xml]$proj = Get-Content (Join-Path $root 'installer\PushParameters.Setup\PushParameters.Setup.csproj')
$version = ($proj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version

& dotnet build (Join-Path $root 'src\PushParameters') -c Release -nologo
if ($LASTEXITCODE -ne 0) { throw 'Add-in build failed' }

$pub = Join-Path $root 'installer\PushParameters.Setup\bin\publish'
& dotnet publish (Join-Path $root 'installer\PushParameters.Setup') -c Release -o $pub -nologo
if ($LASTEXITCODE -ne 0) { throw 'Installer publish failed' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$exeName = "PushParameters-Setup-v$version.exe"
$exe = Join-Path $dist $exeName
Copy-Item (Join-Path $pub 'PushParameters.Setup.exe') $exe -Force
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -Path "$exe.sha256" -Value "$hash  $exeName" -Encoding ascii -NoNewline
Write-Host "Built $exe ($([math]::Round((Get-Item $exe).Length / 1MB, 1)) MB)"
Write-Host "SHA-256 $hash"
