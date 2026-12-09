# Builds Melora.TaskbarXaml.dll (the native in-Explorer part for the Windows 11
# taskbar) and copies it next to Melora.exe. Run this before zipping a release:
#
#   .\build-native.ps1 -PublishDir <release>\app
#
# Needs Visual Studio Build Tools with the VCTools workload (C++ compiler +
# Windows SDK + CppWinRT headers). The managed build (dotnet build) does not
# build this project; it is not part of Melora.slnx on purpose.
param(
    [string]$PublishDir = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (!(Test-Path $vswhere)) {
    throw "vswhere.exe not found. Install Visual Studio Build Tools with the VCTools workload."
}

$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) {
    throw "No Visual Studio install with C++ tools found (Microsoft.VisualStudio.Component.VC.Tools.x86.x64 required)."
}

$msbuild = Join-Path $vs "MSBuild\Current\Bin\MSBuild.exe"
$project = Join-Path $PSScriptRoot "src\Melora.TaskbarXaml\Melora.TaskbarXaml.vcxproj"

& $msbuild $project /p:Configuration=$Configuration /p:Platform=x64 /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "Native build failed."
}

$dll = Join-Path $PSScriptRoot "src\Melora.TaskbarXaml\bin\x64\$Configuration\Melora.TaskbarXaml.dll"
if (!(Test-Path $dll)) {
    throw "Build finished but $dll is missing."
}

$appBin = Join-Path $PSScriptRoot "src\Melora.App\bin\Release\net10.0-windows10.0.26100.0\win-x64"
if (Test-Path $appBin) {
    Copy-Item $dll $appBin -Force
    Write-Host "copied to $appBin"
}

if ($PublishDir) {
    Copy-Item $dll $PublishDir -Force
    Write-Host "copied to $PublishDir"
}

Write-Host "built $dll"
