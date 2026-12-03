param([string]$OutputDirectory=(Join-Path $PSScriptRoot '.build\windows'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $framework 'csc.exe'
$references=@('System.dll','System.Core.dll','System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')
$arguments=@('/nologo','/target:winexe','/platform:anycpu','/optimize+','/utf8output','/codepage:65001',('/out:'+ (Join-Path $OutputDirectory '拍速节拍器 1.0.6.exe')),('/win32manifest:'+(Join-Path $PSScriptRoot 'app.manifest')),('/win32icon:'+(Join-Path $PSScriptRoot 'app.ico')),('/resource:'+(Join-Path $PSScriptRoot 'MainWindow.xaml')+',MainWindow.xaml'),('/resource:'+(Join-Path $PSScriptRoot 'app.ico')+',app.ico'))
foreach($reference in $references){ $arguments+=('/reference:'+(Join-Path $framework $reference)) }
foreach($source in @('TempoEstimator.cs','RhythmSynth.cs','AudioEngine.cs','Program.cs','RhythmTests.cs','SelfTest.cs')){ $arguments+=(Join-Path $PSScriptRoot $source) }
foreach($sample in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Assets') -Filter '*.wav'){ $arguments+=('/resource:'+$sample.FullName+',Samples.'+$sample.Name) }
& $compiler @arguments
if($LASTEXITCODE -ne 0){ throw "C# compilation failed: $LASTEXITCODE" }
Get-Item -LiteralPath (Join-Path $OutputDirectory '拍速节拍器 1.0.6.exe') | Select-Object FullName,Length

