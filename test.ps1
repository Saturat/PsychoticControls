# Сборка и запуск проверок движка
$ErrorActionPreference='Stop';$r=$PSScriptRoot;$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
function Find-Csc{$vw="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe";$c=if(Test-Path $vw){& $vw -all -prerelease -products * -find '**\Roslyn\csc.exe'|Select-Object -First 1}
 if(!$c){$c=Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe","${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe" -ErrorAction SilentlyContinue|Select-Object -First 1 -Expand FullName}
 if(!$c){throw 'Roslyn csc.exe not found: install Visual Studio Build Tools'};$c}
$csc=Find-Csc
$o=Join-Path $env:TEMP 'PsychoticTests.exe'
& $csc -nologo -codepage:65001 -platform:x64 -langversion:latest -nostdlib+ "-out:$o" "-r:$f\mscorlib.dll" "-r:$f\System.dll" "-r:$f\System.Core.dll" "-r:$f\System.Xml.dll" "-r:$f\System.Runtime.Serialization.dll" "-r:$f\WPF\WindowsBase.dll" "-r:$f\WPF\PresentationCore.dll" "$r\src\Config.cs" "$r\src\Engine.cs" "$r\src\Devices.cs" "$r\src\Blk.cs" "$r\test\Tests.cs"
if($LASTEXITCODE){exit 1};[Console]::OutputEncoding=[Text.Encoding]::UTF8;& $o $r;exit $LASTEXITCODE
