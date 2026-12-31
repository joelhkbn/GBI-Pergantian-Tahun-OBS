# SPDX-License-Identifier: GPL-2.0-or-later
# Run in an x64 MSVC Developer PowerShell.
param([Parameter(Mandatory=$true)][string]$ObsSource,
      [Parameter(Mandatory=$true)][string]$ObsRoot,
      [Parameter(Mandatory=$true)][string]$Out)
$ErrorActionPreference='Stop'
$headers=(Get-Item -LiteralPath "$ObsSource\libobs").FullName
$libobs=(Get-Item -LiteralPath "$ObsRoot\bin\64bit\obs.dll").FullName
$dir=(New-Item -ItemType Directory -Path $Out -Force).FullName
Push-Location -LiteralPath $dir
try {
 @('#pragma once','#define OBS_RELEASE_CANDIDATE 0','#define OBS_BETA 0') | Set-Content .\obsconfig.h -Encoding Ascii
 $names=dumpbin.exe /exports $libobs | ForEach-Object {
    if($_ -match '^\s+\d+\s+[0-9A-F]+\s+[A-F0-9]+\s+([a-zA-Z_][a-zA-Z_0-9]*)(\s|$)'){$Matches[1]}
 }
 if($LASTEXITCODE -or $names -notcontains 'obs_transition_video_render'){throw 'OBS exports missing'}
 @('LIBRARY obs.dll','EXPORTS')+$names | Set-Content .\obs.def -Encoding Ascii
 lib.exe /nologo /machine:x64 /def:obs.def /out:obs.lib
 if($LASTEXITCODE){throw 'Import library error'}
 cl.exe /nologo /EHsc /std:c++17 /MT /O2 /utf-8 "$PSScriptRoot\test.cpp" /Fetest.exe
 if($LASTEXITCODE){throw 'Test build error'}
 & .\test.exe
 if($LASTEXITCODE){throw 'Geometry test failed'}
 cl.exe /nologo /EHsc /std:c++17 /O2 /MT /utf-8 /LD /D_CRT_SECURE_NO_WARNINGS /DNOMINMAX /I"$dir" /I"$headers" "$PSScriptRoot\gerak.cpp" /link /OUT:gbi-gerak.dll obs.lib
 if($LASTEXITCODE){throw 'Plugin build error'}
} finally { Pop-Location }
