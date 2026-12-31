# Управление War Thunder. Скрипт только ищет и читает: файлы создаёт редактор в самой программе
# find: найти игру; scan: список файлов управления
param([ValidateSet('find','scan')][string]$Action='find',[string]$Lang='en',[string]$Game='',[string]$Saves='')
. "$PSScriptRoot\common.ps1"
trap{Fail $_;exit 1}
if(!$Saves){$Saves=Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games\WarThunder\Saves'}
function Is-Game($d){$d -and (Test-Path -LiteralPath "$d\aces.vromfs.bin") -and (Test-Path -LiteralPath "$d\launcher.exe")}
if($Action -eq 'find'){
 $c=@($Game,"$env:LOCALAPPDATA\WarThunder")
 foreach($k in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*','HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'){Get-ItemProperty $k -ErrorAction SilentlyContinue|Where-Object{$_.PSObject.Properties['DisplayName'] -and $_.DisplayName -like 'War Thunder*' -and $_.PSObject.Properties['InstallLocation']}|ForEach-Object{$c+=$_.InstallLocation}}
 $st=(Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
 if($st -and (Test-Path "$st\steamapps\libraryfolders.vdf")){[regex]::Matches([IO.File]::ReadAllText("$st\steamapps\libraryfolders.vdf"),'"path"\s+"([^"]+)"')|ForEach-Object{$c+=$_.Groups[1].Value.Replace('\\','\')+'\steamapps\common\War Thunder'}}
 foreach($d in [IO.DriveInfo]::GetDrives()|Where-Object{$_.DriveType -eq 'Fixed' -and $_.IsReady}){foreach($s in 'WarThunder','War Thunder','Games\WarThunder','Games\War Thunder','Program Files\WarThunder','Program Files (x86)\WarThunder','SteamLibrary\steamapps\common\War Thunder'){$c+=Join-Path $d.Name $s}}
 $g=$c|Where-Object{Is-Game $_}|Select-Object -First 1;Result @{ok=$true;game=[string]$g};exit 0}
if(!(Is-Game $Game)){throw (T 'War Thunder не найдена в указанной папке: выберите папку, содержащую launcher.exe' 'War Thunder was not found in this folder: select the folder that contains launcher.exe')}

if($Action -eq 'scan'){
 $list=@();$act=Get-ChildItem (Join-Path $Saves '*\production\machine.blk') -ErrorAction SilentlyContinue|Sort-Object LastWriteTime -Descending|Select-Object -First 1
 if($act){$list+=@{path=$act.FullName;name='active';active=$true;date=$act.LastWriteTime.ToString('yyyy-MM-dd HH:mm')}}
 foreach($f in Get-ChildItem -LiteralPath $Game -Filter '*.blk' -File|Sort-Object LastWriteTime -Descending){
  $r=New-Object IO.StreamReader $f.FullName;$l='';while(!$r.EndOfStream -and $l -eq ''){$l=$r.ReadLine().Trim()};$r.Close()
  if($l -match '^controls\s*\{'){$list+=@{path=$f.FullName;name=$f.BaseName;active=$false;date=$f.LastWriteTime.ToString('yyyy-MM-dd HH:mm')}}}
 Say ((T 'Найдено пресетов: ' 'Presets found: ')+$list.Count);Result @{ok=$true;presets=@($list)};exit 0}

