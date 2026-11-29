param(
    [string]$Version  = "0.1.0",
    [string]$BuildDir = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

$Version = $Version.TrimStart('v')
while ($Version.Split('.').Count -lt 4) { $Version += ".0" }

$staging = Join-Path $root "dist/msix-staging"
if (Test-Path $staging) { Remove-Item -Recurse -Force $staging }
New-Item -ItemType Directory -Force $staging | Out-Null

$exe = Join-Path $BuildDir "AltKey.exe"
if (-not (Test-Path $exe)) { throw "AltKey.exe not found in $BuildDir" }
Copy-Item $exe $staging -Force

$tools = Join-Path $BuildDir "Tools"
if (-not (Test-Path $tools)) { throw "Tools folder not found in $BuildDir" }
Copy-Item -Recurse $tools (Join-Path $staging "Tools") -Force

$layoutsSrc = Join-Path $root "AltKey/layouts"
New-Item -ItemType Directory -Force (Join-Path $staging "layouts") | Out-Null
Copy-Item (Join-Path $layoutsSrc "*.json") (Join-Path $staging "layouts") -Force


$assetsOut = Join-Path $staging "Assets"
New-Item -ItemType Directory -Force $assetsOut | Out-Null
Copy-Item (Join-Path $root "msix/Assets/*.png") $assetsOut -Force
Copy-Item (Join-Path $root "AltKey/Assets/icon.ico") $assetsOut -Force
$soundsOut = Join-Path $assetsOut "Sounds"
New-Item -ItemType Directory -Force $soundsOut | Out-Null
Copy-Item (Join-Path $root "AltKey/Assets/Sounds/*.wav") $soundsOut -Force

$msixVersion = $Version
if ((($msixVersion -split '\.').Count) -eq 3) { $msixVersion = "$msixVersion.0" }
$manifestSrc = Join-Path $root "msix/AppxManifest.xml"
$manifestText = [System.IO.File]::ReadAllText($manifestSrc, [System.Text.Encoding]::UTF8)
$manifestText = [regex]::Replace($manifestText, ' Version="\d+\.\d+\.\d+\.\d+"', (' Version="' + $msixVersion + '"'))
[System.IO.File]::WriteAllText((Join-Path $staging "AppxManifest.xml"), $manifestText, [System.Text.Encoding]::UTF8)

$makeappx = "C:\Program Files (x86)\Windows Kits\10\App Certification Kit\MakeAppx.exe"
if (-not (Test-Path $makeappx)) {
    $found = Get-ChildItem "C:\Program Files (x86)\Windows Kits\" -Recurse -Filter "MakeAppx.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { $makeappx = $found.FullName }
}
if (-not (Test-Path $makeappx)) { throw "MakeAppx.exe not found in Windows Kits" }

$msixOut = Join-Path $root "dist/AltKey-$Version.msix"
if (Test-Path $msixOut) { Remove-Item -Force $msixOut }
& $makeappx pack /d $staging /p $msixOut /o /nv
if ($LASTEXITCODE -ne 0) { throw "MakeAppx pack failed (exit $LASTEXITCODE)" }

Write-Host "OK $msixOut created" -ForegroundColor Green
