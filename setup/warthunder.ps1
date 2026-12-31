# Управление War Thunder. Исходные файлы игрока никогда не меняются: результат всегда новый файл Psycho_controls_{название}.blk
# find: найти игру; scan: список пресетов; run: сделать файлы по списку -Jobs (JSON: [{"path":"...","name":"...","mode":"axes|full"}])
param([ValidateSet('find','scan','run')][string]$Action='find',[string]$Lang='en',[string]$Game='',[string]$Jobs='',[string]$Saves='')
. "$PSScriptRoot\common.ps1"
trap{Fail $_;exit 1}
$Prefix='Psycho_controls_';$Pad='054C:05C4'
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

# --- формат .blk: блок хранится как список записей {Name, Lines}, вложенное не разбирается, пока не понадобится ---
function Read-Lines($path){,([IO.File]::ReadAllText($path)-split "\r?\n")}
function Split-Block([string[]]$lines){$list=New-Object Collections.ArrayList;$depth=0;$cur=$null
 foreach($l in $lines){$t=$l.Trim();if($t -eq ''){continue}
  $open=$t -match '^("[^"]*"|[^\s:{}"]+)\s*\{$';$name=if($open){$matches[1].Trim('"')}
  if(!$open -and $t -ne '}' -and $t -notmatch '^("[^"]*"|[^\s:{}"]+)\s*(:[a-z0-9]+\s*=|\{\s*\}$)'){throw (T "неизвестная запись: $t" "unknown entry: $t")}
  if($depth -eq 0){if($t -eq '}'){throw (T 'лишняя скобка' 'unexpected bracket')}
   $cur=New-Object Collections.ArrayList;[void]$cur.Add($t);if(!$open){[void]($t -match '^("[^"]*"|[^\s:{}"]+)');$name=$matches[1].Trim('"')}
   $entry=@{Name=$name;Block=$open;Lines=$cur};[void]$list.Add($entry);if($open){$depth=1}}
  else{if($t -eq '}'){$depth--};[void]$cur.Add($t);if($open){$depth++}}}
 if($depth){throw (T 'файл неполный' 'file is truncated')};,$list}
function Inner($e){if($e.Lines.Count -le 2){,@()}else{,[string[]]$e.Lines.GetRange(1,$e.Lines.Count-2).ToArray()}}
function Get-Entry($list,$name){foreach($e in $list){if($e.Name -eq $name){return $e}}}
function New-Entry($name,$list){$a=New-Object Collections.ArrayList;[void]$a.Add("$name{");foreach($e in $list){foreach($l in $e.Lines){[void]$a.Add($l)}};[void]$a.Add('}');@{Name=$name;Block=$true;Lines=$a}}
function Set-Entry($list,$e){for($i=0;$i -lt $list.Count;$i++){if($list[$i].Name -eq $e.Name){$list[$i]=$e;for($j=$list.Count-1;$j -gt $i;$j--){if($list[$j].Name -eq $e.Name){$list.RemoveAt($j)}};return}};[void]$list.Add($e)}
function Param-Line($name,$text){@{Name=$name;Block=$false;Lines=[Collections.ArrayList]@($text)}}
function Block-Of($name,[string[]]$body){New-Entry $name (Split-Block $body)}
function Write-Blk($path,$list){$sb=New-Object Text.StringBuilder;$d=0;foreach($e in $list){foreach($l in $e.Lines){if($l -eq '}'){$d--};[void]$sb.Append(' ',2*$d).Append($l).Append("`n");if($l.EndsWith('{')){$d++}elseif($l -eq '}'){[void]$sb.Append("`n")}}}
 [IO.File]::WriteAllText($path,$sb.ToString(),$Utf8)}
# пресет, выгруженный из игры, или текущее управление внутри machine.blk
function Read-Preset($path){$top=Split-Block (Read-Lines $path);$c=Get-Entry $top 'content';if($c -and !(Get-Entry $top 'controls')){$top=Split-Block (Inner $c)}
 $r=New-Object Collections.ArrayList;foreach($n in 'controls','settings'){$e=Get-Entry $top $n;if($e){[void]$r.Add($e)}}
 if(!(Get-Entry $r 'controls')){throw (T 'файл не содержит настроек управления' 'the file contains no controls')};,$r}

# --- три оси поверх управления игрока ---
function Num($e,$key){foreach($l in $e.Lines){if($l -match "^$key`:i=(-?\d+)"){return [int]$matches[1]}};0}
function Add-Axes($preset){
 $c=Split-Block (Inner (Get-Entry $preset 'controls'));$axes=New-Object Collections.ArrayList;$a=Get-Entry $c 'axes';if($a){$axes=Split-Block (Inner $a)}
 $map=New-Object Collections.ArrayList;$m=Get-Entry $c 'deviceMapping';if($m){$map=Split-Block (Inner $m)}
 $axis=0;$btn=0;$mine=$null
 foreach($j in $map){$axis=[Math]::Max($axis,(Num $j 'axesOffset')+(Num $j 'axesCount'));$btn=[Math]::Max($btn,(Num $j 'buttonsOffset')+(Num $j 'buttonsCount'));if($j.Lines -match "devId:t=`"$Pad`""){$mine=$j}}
 if($mine){$axis=Num $mine 'axesOffset'}
 else{foreach($e in $axes){foreach($l in $e.Lines){if($l -match '^axisId:i=(\d+)'){$axis=[Math]::Max($axis,1+[int]$matches[1])}}};foreach($l in (Get-Entry $c 'hotkeys').Lines){if($l -match '^joyButton:i=(\d+)'){$btn=[Math]::Max($btn,1+[int]$matches[1])}}
  [void]$map.Add((Block-Of 'joystick' @('connected:b=no',"devId:t=`"$Pad`"","axesOffset:i=$axis",'name:t="Wireless Controller"',"buttonsOffset:i=$btn",'buttonsCount:i=18','axesCount:i=8')));Set-Entry $c (New-Entry 'deviceMapping' $map)}
 # осями виртуального джойстика не должно управляться ничего другого
 foreach($e in $axes){for($i=$e.Lines.Count-1;$i -ge 0;$i--){if($e.Lines[$i] -match '^axisId:i=(\d+)' -and [int]$matches[1] -ge $axis -and [int]$matches[1] -lt $axis+8){$e.Lines.RemoveAt($i)}}}
 # Windows отдаёт игре оси DualShock 4 в порядке Rz Z Y X Ry Rx: программа выводит крен, тангаж и рыскание на 0, 1 и 4
 foreach($p in @(('ailerons',0),('elevator',1),('rudder',4),('helicopter_cyclic_roll',0),('helicopter_cyclic_pitch',1),('helicopter_pedals',4))){
  Set-Entry $axes (Block-Of $p[0] @('mouseAxisId:i=-1',"axisId:i=$($axis+$p[1])",'innerDeadzone:r=0','relative:b=no'))}
 Set-Entry $c (New-Entry 'axes' $axes)
 # без прицеливания мышью мышь только осматривается, иначе она спорит с гироскопом
 $pr=New-Object Collections.ArrayList;$o=Get-Entry $c 'params';if($o){$pr=Split-Block (Inner $o)};Set-Entry $pr (Param-Line 'mouseJoystick' 'mouseJoystick:b=no');Set-Entry $pr (Param-Line 'USEROPT_MOUSE_USAGE_NO_AIM' 'USEROPT_MOUSE_USAGE_NO_AIM:i=3');Set-Entry $c (New-Entry 'params' $pr)
 Set-Entry $preset (New-Entry 'controls' $c)}
# --- полное управление: раскладка целиком, но звук, цвета и графика остаются игрока ---
function Set-Full($preset){$f=Read-Preset "$PSScriptRoot\data\Psychotic.blk";Set-Entry $preset (Get-Entry $f 'controls');$s=New-Object Collections.ArrayList;$o=Get-Entry $preset 'settings';if($o){$s=Split-Block (Inner $o)}
 foreach($e in (Split-Block (Inner (Get-Entry $f 'settings')))){Set-Entry $s $e};Set-Entry $preset (New-Entry 'settings' $s)}

if($Action -eq 'scan'){
 $list=@();$act=Get-ChildItem (Join-Path $Saves '*\production\machine.blk') -ErrorAction SilentlyContinue|Sort-Object LastWriteTime -Descending|Select-Object -First 1
 if($act){$list+=@{path=$act.FullName;name='active';active=$true;date=$act.LastWriteTime.ToString('yyyy-MM-dd HH:mm')}}
 foreach($f in Get-ChildItem -LiteralPath $Game -Filter '*.blk' -File|Sort-Object LastWriteTime -Descending){if($f.Name -like "$Prefix*"){continue}
  $r=New-Object IO.StreamReader $f.FullName;$l='';while(!$r.EndOfStream -and $l -eq ''){$l=$r.ReadLine().Trim()};$r.Close()
  if($l -match '^controls\s*\{'){$list+=@{path=$f.FullName;name=$f.BaseName;active=$false;date=$f.LastWriteTime.ToString('yyyy-MM-dd HH:mm')}}}
 Say ((T 'Найдено пресетов: ' 'Presets found: ')+$list.Count);Result @{ok=$true;presets=@($list)};exit 0}

$done=@();$bad=0;$why=$null
foreach($j in (([IO.File]::ReadAllText($Jobs))|ConvertFrom-Json)){
 $out=$Prefix+(($j.name -replace '[\\/:*?"<>|]','_'))+'.blk'
 try{$p=Read-Preset $j.path;if($j.mode -eq 'full'){Set-Full $p}else{Add-Axes $p}
  $to=Join-Path $Game $out;if(Test-Path -LiteralPath $to){Copy-Item -LiteralPath $to "$to.old" -Force}
  Write-Blk $to $p;[void](Read-Preset $to);$done+=$out
  Say ("$out`: "+$(if($j.mode -eq 'full'){T 'полное управление' 'full controls'}else{T 'добавлены крен, тангаж и рыскание' 'roll, pitch and yaw added'}))}
 catch{$bad++;$why=$_.Exception.Message;Say ("$($j.name): "+(T 'пропущен, ' 'skipped, ')+$_.Exception.Message)}}
Result @{ok=($bad -eq 0 -and $done.Count -gt 0);files=@($done);skipped=$bad;error=$why}
