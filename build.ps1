param([string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

dotnet test VideoPlayer.slnx -c Release
if ($LASTEXITCODE) { exit 1 }
dotnet publish src/VideoPlayer.App -c Release -r win-x64 --self-contained true -p:Version=$Version -o publish
if ($LASTEXITCODE) { exit 1 }

$iscc = Get-ChildItem "${env:ProgramFiles(x86)}\Inno Setup *\ISCC.exe", "$env:ProgramFiles\Inno Setup *\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup *\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup was not found. Install it and run this script again.' }
& $iscc.FullName "/DAppVersion=$Version" installer\setup.iss
if ($LASTEXITCODE) { exit 1 }
