# Скрытие физического геймпада от игр через HidHide, чтобы игра видела только виртуальные устройства.
# check: состояние; run: установить HidHide при необходимости и скрыть устройства -Devices; undo: вернуть им видимость.
# -Devices: пути экземпляров через «|». -Cli нужен для проверки скрипта на подставной программе
param([ValidateSet('check','run','undo')][string]$Action='check',[string]$Lang='en',[string]$Exe='',[string]$Devices='',[string]$Cli='')
. "$PSScriptRoot\common.ps1"
trap{Fail $_;exit 1}
function Installed{[bool]$Cli -or ((Get-Driver 'HidHide') -eq 'ok')}
function Find-Cli{if($Cli){return $Cli};'x64\HidHideCLI.exe','HidHideCLI.exe'|ForEach-Object{"$env:ProgramFiles\Nefarius Software Solutions\HidHide\$_"}|Where-Object{Test-Path -LiteralPath $_}|Select-Object -First 1}
function Quote($a){($a|ForEach-Object{if($_ -like '--*'){$_}else{"`"$_`""}}) -join ' '}
# HidHideCLI читает команды и со стандартного входа: незакрытый вход означает бесконечное ожидание
function Ask($a){$i=New-Object Diagnostics.ProcessStartInfo $tool,(Quote $a);$i.UseShellExecute=$false;$i.CreateNoWindow=$true;$i.RedirectStandardOutput=$true;$i.RedirectStandardInput=$true
 $p=[Diagnostics.Process]::Start($i);$p.StandardInput.Close();$o=$p.StandardOutput.ReadToEndAsync();if(!$p.WaitForExit(15000)){$p.Kill();throw (T 'HidHide не отвечает: повторите попытку' 'HidHide does not respond: try again')}
 $script:Code=$p.ExitCode;$o.Result}
# драйвер принимает одну программу одновременно, поэтому чтение без ответа означает, что он занят
function Read-Tool($a){$o=Ask $a;if($script:Code){throw (T 'HidHide занят другой программой: закройте HidHide Configuration Client и повторите' 'HidHide is used by another app: close HidHide Configuration Client and try again')};$o}
function Hidden($d){(Read-Tool @('--dev-list')).ToUpperInvariant().Contains("`"$($d.ToUpperInvariant())`"")}
if($Action -eq 'check'){Result @{ok=$true;installed=(Installed)};exit 0}
$list=@($Devices -split '\|'|Where-Object{$_})
if($Action -eq 'run' -and !(Installed)){
 Need-Restart 'HidHide'
 $f=Get-Verified 'https://github.com/nefarius/HidHide/releases/download/v1.5.230.0/HidHide_1.5.230_x64.exe' 'HidHide_1.5.230_x64.exe' 'F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6'
 Say (T 'Запуск установщика HidHide. Подтвердите запрос Windows и завершите установку.' 'Starting the HidHide installer. Confirm the Windows prompt and complete the setup.')
 Start-Process $f -Verb RunAs -Wait;Remove-Item (Split-Path $f) -Recurse -Force -ErrorAction SilentlyContinue
 if(!(Installed)){throw (T 'HidHide не установлен: установка отменена или требуется перезагрузка компьютера' 'HidHide is not installed: setup was cancelled or a restart is required')}
 Say (T 'HidHide установлен. Если геймпад останется видимым, перезагрузите компьютер.' 'HidHide is installed. If the controller stays visible, restart the computer.')}
$tool=Find-Cli;if(!$tool){throw (T 'HidHideCLI.exe не найден: переустановите HidHide' 'HidHideCLI.exe not found: reinstall HidHide')}
if($Action -eq 'run'){
 if(!$list){throw (T 'физический геймпад не определён: подключите его и повторите' 'no physical controller detected: connect it and try again')}
 if(!$Exe -or !(Test-Path -LiteralPath $Exe)){throw (T 'DS4Windows не найден: сначала выполните шаг 3' 'DS4Windows not found: complete step 3 first')}
 # в обратном режиме список программ означает запрет, и DS4Windows потерял бы геймпад
 if((Read-Tool @('--inv-state')) -match '--inv-on'){throw (T 'в HidHide включён обратный режим списка программ: отключите Inverse application cloak и повторите' 'HidHide uses the inverse application list: turn off Inverse application cloak and try again')}
 # сначала доступ для DS4Windows, потом скрытие
 $a=@('--app-reg',$Exe);foreach($d in $list){$a+='--dev-hide';$a+=$d};$a+='--cloak-on'}
else{$a=@();foreach($d in $list){$a+='--dev-unhide';$a+=$d}}
$want=$Action -eq 'run';function Done{!@($list|Where-Object{(Hidden $_) -ne $want}).Count}
if($a){[void](Ask $a);if(!(Done)){Say (T 'Требуются права администратора: подтвердите запрос Windows' 'Administrator rights are required: confirm the Windows prompt');Start-Process $tool (Quote $a) -Verb RunAs -Wait -WindowStyle Hidden}
 if(!(Done)){throw (T 'HidHide не применил изменения: откройте HidHide Configuration Client и проверьте список устройств' 'HidHide did not apply the changes: check the device list in HidHide Configuration Client')}}
Say $(if($want){T 'Физический геймпад скрыт от игр. DS4Windows сохраняет к нему доступ.' 'The physical controller is hidden from games. DS4Windows keeps access to it.'}else{T 'Видимость физического геймпада восстановлена.' 'The physical controller is visible again.'})
Result @{ok=$true;installed=$true}
