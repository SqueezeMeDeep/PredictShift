# Run from an x64 Visual Studio 2022 Developer PowerShell.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ObsSource,
    [Parameter(Mandatory)][string]$Qt,
    [Parameter(Mandatory)][string]$BrowserHeaders,
    [string]$ObsInstall=(Join-Path $env:ProgramFiles 'obs-studio'),
    [string]$NetHeaders=(Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\NETFXSDK\4.8\Include\um')
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$out=Join-Path $root 'out'
New-Item -Path $out -ItemType Directory -Force | Out-Null
foreach ($tool in 'cl.exe','lib.exe','dumpbin.exe') { Get-Command $tool -ErrorAction Stop | Out-Null }
if ($env:VSCMD_ARG_TGT_ARCH -ne 'x64') { throw 'Start an x64 VS Developer PowerShell.' }
foreach ($path in @("$ObsSource\libobs\obs-module.h","$ObsSource\frontend\api\obs-frontend-api.h","$BrowserHeaders\browser-panel.hpp","$NetHeaders\metahost.h","$Qt\lib\Qt6Widgets.lib")) {
    if (!(Test-Path $path)) { throw "Missing $path" }
}
@'
#pragma once
#define OBS_RELEASE_CANDIDATE 0
#define OBS_BETA 0
#define OBS_DATA_PATH "data"
#define OBS_PLUGIN_PATH "obs-plugins/64bit"
'@ | Set-Content -Encoding Ascii "$out\obsconfig.h"
foreach ($name in 'obs','obs-frontend-api') {
    $symbols = & dumpbin.exe /nologo /exports "$ObsInstall\bin\64bit\$name.dll" | ForEach-Object {
        if ($_ -match '^\s+\d+\s+[\dA-F]+\s+[\dA-F]+\s+([a-z_]\w*)\s*$') { $Matches[1] }
    }
    if ($LASTEXITCODE -or !$symbols) { throw "Cannot read $name exports" }
    @("LIBRARY $name.dll","EXPORTS") + $symbols | Set-Content -Encoding Ascii "$out\$name.def"
    & lib.exe /nologo /machine:x64 "/def:$out\$name.def" "/out:$out\$name.lib"
    if ($LASTEXITCODE) { throw "Cannot create $name import library" }
}
$include = @($out,$BrowserHeaders,$NetHeaders,"$Qt\include","$Qt\include\QtCore","$Qt\include\QtWidgets","$Qt\include\QtGui","$ObsSource\libobs","$ObsSource\frontend\api","$ObsSource\deps") | ForEach-Object { "/I$_" }
& cl.exe /nologo /LD /MD /std:c++20 /EHsc /permissive- /O2 /utf-8 /Zc:__cplusplus /DNDEBUG /DQT_NO_DEBUG /DUNICODE /D_UNICODE /D_WIN32_WINNT=0x0A00 @include "/Fo$out\plugin.obj" "$root\native\plugin.cpp" /link /dynamicbase /nxcompat /highentropyva /opt:ref /opt:icf "/out:$out\PredictShift.dll" "/libpath:$Qt\lib" "$out\obs.lib" "$out\obs-frontend-api.lib" Qt6Widgets.lib Qt6Core.lib Qt6Gui.lib user32.lib kernel32.lib ole32.lib
if ($LASTEXITCODE) { throw "Native build failed" }
