# Windows x64 with the .NET 8 SDK, .NET Framework 4.8 Developer Pack and Python 3.
param([switch]$Publisher)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
python pack.py
if ($LASTEXITCODE) { throw "HTML packaging failed." }
$ref = if ($env:NET48_REF) { $env:NET48_REF } else {
    Join-Path ${env:ProgramFiles(x86)} "Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
}
if (!(Test-Path "$ref\System.Speech.dll")) { throw "Install the .NET Framework 4.8 Developer Pack." }
$Sdk = dotnet --list-sdks | Select-Object -Last 1
if ($Sdk -notmatch '^([^ ]+) \[(.*)\]') { throw "Install the .NET SDK." }
$compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = @('mscorlib','System','System.Core','System.Speech','System.Security','System.Web.Extensions','System.Net.Http','System.Xml') | ForEach-Object { "-r:$ref\$_.dll" }
$files = Get-ChildItem src -Filter '*.cs' | ForEach-Object { $_.FullName }
$target = 'out/PredictShift.Runtime.dll'
if ($Publisher) {
    New-Item -Type Directory -Force out/publish | Out-Null
    $refs += '-resource:out/publisher.id,publisher.id'
    $target = 'out/publish/PredictShift.Runtime.dll'
}
dotnet $compiler -noconfig -nostdlib+ -langversion:latest -deterministic+ -nologo -optimize+ -target:library -platform:x64 "-resource:out/Dock.html,Dock.html" "-resource:web/keys.json,keys.json" "-resource:web/speech.json,speech.json" "-out:$target" @refs @files
if ($LASTEXITCODE) { throw "C# compilation failed." }

