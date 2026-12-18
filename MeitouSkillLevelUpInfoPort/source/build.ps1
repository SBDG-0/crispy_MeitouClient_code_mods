[CmdletBinding()]
param(
    [string]$MeitouRuntimePath = $env:MEITOU_RUNTIME,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$DotnetPath = 'dotnet',
    [switch]$Check,
    [switch]$BuildData,
    [string]$KenshiPath = $env:KENSHI_PATH
)
$ErrorActionPreference = 'Stop'
if (!$MeitouRuntimePath) { throw 'Supply -MeitouRuntimePath or set MEITOU_RUNTIME to an installed Meitou version folder.' }
$runtime = (Resolve-Path -LiteralPath $MeitouRuntimePath).Path
foreach ($assembly in 'MeitouClient.dll', 'Meitou.Simulation.dll', 'Meitou.Core.dll', 'Meitou.Data.dll', '0Harmony.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $runtime $assembly))) { throw "Missing runtime reference: $assembly" }
}
$dotnet = (Get-Command -Name $DotnetPath -ErrorAction Stop).Source
$modFolder = Split-Path -Parent $PSScriptRoot
$modName = Split-Path -Leaf $modFolder
$project = Join-Path $PSScriptRoot ($modName + '.csproj')
$manifest = Get-Content -LiteralPath (Join-Path $modFolder 'meitou.json') -Raw | ConvertFrom-Json
$previousRuntime = $env:MEITOU_RUNTIME
$previousPackage = $env:BARREL_PACKAGE
$previousKenshi = $env:KENSHI_PATH
Push-Location $PSScriptRoot
try {
    $env:MEITOU_RUNTIME = $runtime
    $env:BARREL_PACKAGE = $modFolder
    & $dotnet build $project -c $Configuration "-p:MeitouRuntimePath=$runtime" --disable-build-servers --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Mod build failed.' }
    if ($Check) {
        & $dotnet run --project (Join-Path $PSScriptRoot 'tests/Tests.csproj') -c $Configuration "-p:MeitouRuntimePath=$runtime" --disable-build-servers
        if ($LASTEXITCODE -ne 0) { throw 'Existing checks failed; inspect their output.' }
    }
    if ($BuildData) {
        $builder = Join-Path $PSScriptRoot 'tools/builder/Builder.csproj'
        if (!(Test-Path -LiteralPath $builder)) { throw 'This mod has no data-builder tool.' }
        if (!$KenshiPath) { throw 'Supply -KenshiPath or set KENSHI_PATH to your Kenshi installation.' }
        $env:KENSHI_PATH = (Resolve-Path -LiteralPath $KenshiPath).Path
        $data = Join-Path $PSScriptRoot ('artifacts/data/' + $modName + '.mod')
        & $dotnet run --project $builder -c $Configuration "-p:MeitouRuntimePath=$runtime" --disable-build-servers -- $data
        if ($LASTEXITCODE -ne 0) { throw 'Data build failed.' }
        Write-Output "Generated data: $data"
    }
    $output = Join-Path $PSScriptRoot ('artifacts/bin/' + $modName + '/' + $Configuration + '/net11.0/' + $manifest.assemblies[0])
    Write-Output "Built mod: $output"
    Write-Output 'Runtime files in the mod root and the installed game were not overwritten.'
} finally {
    Pop-Location
    $env:MEITOU_RUNTIME = $previousRuntime
    $env:BARREL_PACKAGE = $previousPackage
    $env:KENSHI_PATH = $previousKenshi
}
