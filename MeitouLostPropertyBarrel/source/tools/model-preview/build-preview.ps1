# Example: ./build-preview.ps1 -BlendPath edited.blend -BlenderPath blender.exe -ConverterPath OgreXMLConverter.exe -KenshiPath GAME -MeitouRuntimePath RUNTIME
# Builds only a staging folder; no deployment or release-note updates.
[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$BlendPath,
 [Parameter(Mandatory)][string]$BlenderPath,
 [Parameter(Mandatory)][string]$ConverterPath,
 [Parameter(Mandatory)][string]$KenshiPath,
 [Parameter(Mandatory)][string]$MeitouRuntimePath,
 [string]$DotnetPath='dotnet',
 [string]$OutputDirectory=(Join-Path $PSScriptRoot '../../artifacts/model-preview')
)
$ErrorActionPreference='Stop'
$modRoot=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$inputBlend=(Resolve-Path -LiteralPath $BlendPath).Path
$converter=(Resolve-Path -LiteralPath $ConverterPath).Path
$output=[IO.Path]::GetFullPath($OutputDirectory)
$model=Join-Path $output 'model-assets'
$package=Join-Path $output 'package/MeitouLostPropertyBarrel'
$previousRuntime=$env:MEITOU_RUNTIME
try {
 $env:MEITOU_RUNTIME=(Resolve-Path -LiteralPath $MeitouRuntimePath).Path
 & $BlenderPath -b --factory-startup --python-exit-code 1 --python (Join-Path $PSScriptRoot 'export_edited_blend.py') -- --blend $inputBlend --output $model --converter $converter
 if($LASTEXITCODE -ne 0){throw 'Blender export failed'}
 & $DotnetPath run --project (Join-Path $PSScriptRoot 'ModelPreview.csproj') "-p:MeitouRuntimePath=$env:MEITOU_RUNTIME" --disable-build-servers -- (Join-Path $modRoot 'MeitouLostPropertyBarrel.mod') $KenshiPath $model $package
 if($LASTEXITCODE -ne 0){throw 'Preview data build failed'}
 foreach($name in 'MeitouLostPropertyBarrel.dll','meitou.json','_MeitouLostPropertyBarrel.info','_MeitouLostPropertyBarrel.img'){
  Copy-Item -LiteralPath (Join-Path $modRoot $name) -Destination (Join-Path $package $name)
 }
 Write-Output "Staged preview: $package"
} finally {$env:MEITOU_RUNTIME=$previousRuntime}
