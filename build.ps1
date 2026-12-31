# Сборка Psychotic Controls: программа, портативный архив и установщик. Нужен только компилятор C# из Visual Studio или Build Tools
param([string]$Out="$PSScriptRoot\dist")
$ErrorActionPreference='Stop';$r=$PSScriptRoot;$f="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
function Find-Csc{$vw="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe";$c=if(Test-Path $vw){& $vw -all -prerelease -products * -find '**\Roslyn\csc.exe'|Select-Object -First 1}
 if(!$c){$c=Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe","${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe" -ErrorAction SilentlyContinue|Select-Object -First 1 -Expand FullName}
 if(!$c){throw 'Roslyn csc.exe not found: install Visual Studio Build Tools'};$c}
$csc=Find-Csc
$app="$Out\PsychoticControls";New-Item -ItemType Directory -Force $app|Out-Null
$ref='mscorlib','System','System.Core','System.Xml','System.Drawing','System.Windows.Forms','System.Runtime.Serialization','System.Xaml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','WPF\UIAutomationTypes','WPF\UIAutomationProvider'|ForEach-Object{"-r:$f\$_.dll"}
$opt=@('-nologo','-codepage:65001','-platform:x64','-target:winexe','-optimize+','-langversion:latest','-nostdlib+','-warn:3',"-win32icon:$r\assets\icon.ico","-win32manifest:$r\src\app.manifest","-res:$r\src\Styles.xaml,Styles.xaml","-res:$r\assets\icon.ico,icon.ico")+$ref
$data=@("-res:$r\src\actions\defaults.txt,defaults.txt")+(Get-ChildItem "$r\src\actions\?-*.txt"|ForEach-Object{"-res:$($_.FullName),act-$($_.Name)"})
& $csc $opt $data "-out:$app\PsychoticControls.exe" (Get-ChildItem "$r\src\*.cs"|ForEach-Object FullName);if($LASTEXITCODE){exit 1}
Copy-Item "$r\lib\vigemclient.dll","$r\README.txt","$r\THIRD-PARTY.txt" $app -Force
[IO.File]::WriteAllText("$app\LICENSE.txt",([IO.File]::ReadAllText("$r\LICENSE") -replace "`r?`n","`r`n"))
if(Test-Path "$app\setup"){Remove-Item "$app\setup" -Recurse -Force};Copy-Item "$r\setup" "$app\setup" -Recurse
# в архив и установщик идут только эти файлы: личный settings.json туда не попадает
$zip="$Out\PsychoticControls-portable.zip";$tmp=Join-Path $env:TEMP ("pc-"+[guid]::NewGuid().ToString('N'));$in=New-Item -ItemType Directory "$tmp\PsychoticControls"
'PsychoticControls.exe','vigemclient.dll','README.txt','THIRD-PARTY.txt','LICENSE.txt','setup'|ForEach-Object{Copy-Item "$app\$_" $in -Recurse}
Compress-Archive "$tmp\PsychoticControls" $zip -Force;Remove-Item $tmp -Recurse
& $csc $opt "-out:$Out\PsychoticControls-Setup.exe" "-res:$zip,payload.zip" "-res:$r\assets\uninstall.jpg,uninstall.jpg" "$r\installer\Installer.cs" "$r\src\Config.cs" "$r\src\Engine.cs" "$r\src\Devices.cs" "$r\src\Visuals.cs";if($LASTEXITCODE){exit 1}
Get-ChildItem $Out -File|ForEach-Object{"OK $($_.Name) $([math]::Round($_.Length/1KB)) KB"}
