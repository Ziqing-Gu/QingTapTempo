param([string]$BuildDirectory=(Join-Path $PSScriptRoot '..\.build\windows'))
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Path $BuildDirectory -Force | Out-Null
$exe=Join-Path $BuildDirectory 'ExportPatterns.exe'
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:exe /optimize+ /codepage:65001 /reference:System.Web.Extensions.dll "/out:$exe" (Join-Path $PSScriptRoot 'ExportPatterns.cs') (Join-Path $root 'RhythmSynth.cs') (Join-Path $root 'AudioEngine.cs')
if($LASTEXITCODE -ne 0){throw 'Pattern exporter build failed'}
& $exe (Join-Path $root 'Assets\patterns.json')
if($LASTEXITCODE -ne 0){throw 'Pattern export failed'}
