# Builds the mod and packages it as dist/StabilitySpikes_<version>.zip
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet build -c Release -o out
$version = (Get-Content resources/modinfo.json | ConvertFrom-Json).version
Remove-Item -Recurse -Force pkg -ErrorAction SilentlyContinue
New-Item -ItemType Directory pkg, dist -Force | Out-Null
Copy-Item -Recurse resources/* pkg/
Copy-Item "out/StabilitySpikes.$version.dll" pkg/
Copy-Item LICENSE pkg/LICENSE.txt
$zip = "dist/StabilitySpikes_m$($version)_VS1.23.0-rc.1.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path pkg/* -DestinationPath $zip
Write-Host "Built $zip"
