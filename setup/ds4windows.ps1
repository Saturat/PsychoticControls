# DS4Windows: установка, если его нет, профиль «WT Air Sim» и выдача гироскопа (UDP Server). Наземный профиль не трогается и не ставится.
# -ConfigDir и -NoStart нужны для проверки скрипта на копии настроек
param([ValidateSet('check','run')][string]$Action='check',[string]$Lang='en',[string]$Exe='',[int]$Port=26760,[string]$ConfigDir='',[switch]$NoStart)
. "$PSScriptRoot\common.ps1"
trap{Fail $_;exit 1}
$ProfileName='WT Air Sim'
function Running{Get-Process DS4Windows -ErrorAction SilentlyContinue|Select-Object -First 1}
function Find-Exe{
 if($Exe -and (Test-Path -LiteralPath $Exe -PathType Leaf)){return $Exe}
 $p=Running;if($p -and $p.Path){return $p.Path}
 $c=@("$env:LOCALAPPDATA\DS4Windows\DS4Windows.exe","$env:ProgramFiles\DS4Windows\DS4Windows.exe","${env:ProgramFiles(x86)}\DS4Windows\DS4Windows.exe","$env:USERPROFILE\scoop\apps\ds4windows\current\DS4Windows.exe","$env:USERPROFILE\Desktop\DS4Windows\DS4Windows.exe","$env:USERPROFILE\Downloads\DS4Windows\DS4Windows.exe")
 foreach($d in [IO.DriveInfo]::GetDrives()|Where-Object{$_.DriveType -eq 'Fixed' -and $_.IsReady}){foreach($s in 'DS4Windows','Programs\DS4Windows','Games\DS4Windows'){$c+=Join-Path $d.Name "$s\DS4Windows.exe"}}
 foreach($m in "$env:APPDATA\Microsoft\Windows\Start Menu\Programs","$env:ProgramData\Microsoft\Windows\Start Menu\Programs","$env:USERPROFILE\Desktop"){
  Get-ChildItem $m -Filter '*DS4W*.lnk' -Recurse -ErrorAction SilentlyContinue|ForEach-Object{$t=(New-Object -ComObject WScript.Shell).CreateShortcut($_.FullName).TargetPath;if($t -like '*DS4Windows.exe'){$c+=$t}}}
 $c|Where-Object{Test-Path -LiteralPath $_ -PathType Leaf}|Select-Object -First 1}
# DS4Windows держит настройки в своей папке или в %APPDATA%: решает файл «Auto Profiles.xml»
function Config-Dir($e){if($ConfigDir){return $ConfigDir};$own=if($e){Split-Path $e}else{''};if($own -and (Test-Path -LiteralPath "$own\Auto Profiles.xml")){$own}else{"$env:APPDATA\DS4Windows"}}
function Has-Runtime{[bool](Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.WindowsDesktop.App" -Filter '8.*' -ErrorAction SilentlyContinue)}
function Has-VC{(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ErrorAction SilentlyContinue).Installed -eq 1}
function Install-Signed($url,$name){$f=Get-Verified $url $name '' 'Microsoft Corporation';Say (T 'Установка компонента Microsoft. Подтвердите запрос Windows' 'Installing a Microsoft component. Confirm the Windows prompt');Start-Process $f '/install /passive /norestart' -Verb RunAs -Wait;Remove-Item (Split-Path $f) -Recurse -Force -ErrorAction SilentlyContinue}
function Set-Node($x,$name,$v){$n=$x.DocumentElement.SelectSingleNode($name);if(!$n){$n=$x.CreateElement($name);[void]$x.DocumentElement.AppendChild($n)};$n.InnerText=$v}
function Report{$e=Find-Exe;$c=Config-Dir $e;$udp=$false;if(Test-Path -LiteralPath "$c\Profiles.xml"){$x=New-Object Xml.XmlDocument;$x.Load("$c\Profiles.xml");$n=$x.DocumentElement.SelectSingleNode('UseUDPServer');$udp=$n -and $n.InnerText -eq 'True'}
 Result @{ok=$true;exe=[string]$e;config=$c;running=[bool](Running);profile=(Test-Path -LiteralPath "$c\Profiles\$ProfileName.xml");udp=[bool]$udp}}
if($Action -eq 'check'){Report;exit 0}

$e=Find-Exe
if(!$NoStart -and (Get-Process aces -ErrorAction SilentlyContinue)){throw (T 'закройте War Thunder и повторите: при настройке DS4Windows перезапускается, и геймпад отключается на несколько секунд' 'close War Thunder and try again: DS4Windows restarts during the setup and the controller disconnects for a few seconds')}
if(!$e){
 $z=Get-Verified 'https://github.com/schmaldeo/DS4Windows/releases/download/v3.9.9/DS4Windows_3.9.9_x64.zip' 'DS4Windows.zip' '70C4FE79EF63C039E603E298F73DC41A971A9884348288C8A7EB9DC739C4CB9F'
 $to="$env:LOCALAPPDATA";Expand-Archive $z "$to" -Force;Remove-Item (Split-Path $z) -Recurse -Force -ErrorAction SilentlyContinue
 $e="$to\DS4Windows\DS4Windows.exe";if(!(Test-Path -LiteralPath $e)){throw (T 'архив DS4Windows не содержит DS4Windows.exe' 'DS4Windows.exe is missing from the archive')}
 Say ((T 'DS4Windows установлен: ' 'DS4Windows installed: ')+$e)
 $s=(New-Object -ComObject WScript.Shell).CreateShortcut("$env:APPDATA\Microsoft\Windows\Start Menu\Programs\DS4Windows.lnk");$s.TargetPath=$e;$s.WorkingDirectory=Split-Path $e;$s.Save()
 if(!(Has-Runtime)){Install-Signed 'https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe' 'windowsdesktop-runtime-8.exe'}
 if(!(Has-VC)){Install-Signed 'https://aka.ms/vs/17/release/vc_redist.x64.exe' 'vc_redist.x64.exe'}
}else{Say ((T 'DS4Windows найден: ' 'DS4Windows found: ')+$e)}
$c=Config-Dir $e
# при выходе DS4Windows записывает настройки из памяти, поэтому менять файлы можно только после него
if(!$NoStart -and (Running)){Say (T 'Закрытие DS4Windows для изменения настроек' 'Closing DS4Windows to change its settings');Start-Process $e '-command Shutdown' -WindowStyle Hidden
 for($i=0;$i -lt 40 -and (Running);$i++){Start-Sleep -Milliseconds 500}
 if(Running){throw (T 'DS4Windows не завершил работу. Закройте его вручную (значок в области уведомлений, Exit) и повторите' 'DS4Windows did not close. Exit it manually from the tray and try again')};Start-Sleep -Milliseconds 500}
[void](New-Item -ItemType Directory -Force "$c\Profiles")
$old=@('Profiles.xml','LinkedProfiles.xml',"Profiles\$ProfileName.xml")|Where-Object{Test-Path -LiteralPath "$c\$_"}
if($old){$b="$c\psychotic_backup_"+(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss');[void](New-Item -ItemType Directory $b);$old|ForEach-Object{Copy-Item -LiteralPath "$c\$_" $b};Say ((T 'Резервная копия настроек: ' 'Settings backup: ')+$b)}
# чистая установка: файлы, без которых DS4Windows показывает окно первого запуска
$new=[ordered]@{'Profiles.xml'='<Profile><CheckWhen>0</CheckWhen><DeviceOptions><DS4SupportSettings><Enabled>True</Enabled></DS4SupportSettings><DualSenseSupportSettings><Enabled>True</Enabled></DualSenseSupportSettings></DeviceOptions></Profile>'
 'Actions.xml'='<Actions><Action Name="Disconnect Controller"><Trigger>PS/Options</Trigger><Type>DisconnectBT</Type><Details>0</Details></Action></Actions>'
 'ControllerConfigs.xml'='<Controllers />';'LinkedProfiles.xml'='<LinkedControllers />';'OutputSlots.xml'='<OutputSlots />';'Auto Profiles.xml'='<Programs />'}
foreach($k in $new.Keys){if(!(Test-Path -LiteralPath "$c\$k")){[IO.File]::WriteAllText("$c\$k",'<?xml version="1.0" encoding="utf-8"?>'+$new[$k],$Utf8)}}
Copy-Item -LiteralPath "$PSScriptRoot\data\$ProfileName.xml" "$c\Profiles\$ProfileName.xml" -Force;Say (T "Профиль «$ProfileName» добавлен" "Profile '$ProfileName' added")
$x=New-Object Xml.XmlDocument;$x.PreserveWhitespace=$true;$x.Load("$c\Profiles.xml")
Set-Node $x 'UseUDPServer' 'True';Set-Node $x 'UDPServerPort' "$Port";Set-Node $x 'UDPServerListenAddress' '127.0.0.1';Set-Node $x 'Controller1' $ProfileName
$x.Save("$c\Profiles.xml");Say (T "Передача данных гироскопа включена: 127.0.0.1:$Port" "Gyro output enabled: 127.0.0.1:$Port")
if(!$NoStart){Say (T 'Запуск DS4Windows' 'Starting DS4Windows');Start-Process $e '-m' -WorkingDirectory (Split-Path $e);Start-Sleep 7
 if(Running){Start-Process $e "-command `"LoadProfile.1.$ProfileName`"" -WindowStyle Hidden;Say (T "Для первого геймпада выбран профиль «$ProfileName»" "Profile '$ProfileName' selected for the first controller")}
 else{Say (T 'DS4Windows не запустился. Запустите его вручную' 'DS4Windows did not start. Start it manually')}}
Report
