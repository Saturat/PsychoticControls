# Драйвер виртуального джойстика ViGEmBus. check: стоит ли; run: скачать официальный установщик и открыть его
param([ValidateSet('check','run')][string]$Action='check',[string]$Lang='en')
. "$PSScriptRoot\common.ps1"
trap{Fail $_;exit 1}
function Installed{(Get-Driver 'ViGEmBus') -eq 'ok'}
if($Action -eq 'run' -and !(Installed)){
 Need-Restart 'ViGEmBus'
 $f=Get-Verified 'https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe' 'ViGEmBus_1.22.0.exe' '89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A'
 Say (T 'Запуск установщика ViGEmBus. Подтвердите запрос Windows и завершите установку.' 'Starting the ViGEmBus installer. Confirm the Windows prompt and complete the setup.')
 $p=Start-Process $f -Verb RunAs -PassThru -Wait;Remove-Item (Split-Path $f) -Recurse -Force -ErrorAction SilentlyContinue
 if(!(Installed)){throw (T 'драйвер не установлен: установка отменена или требуется перезагрузка компьютера' 'the driver is not installed: setup was cancelled or a restart is required')}}
$i=Installed;Say $(if($i){T 'ViGEmBus установлен' 'ViGEmBus is installed'}else{T 'ViGEmBus не найден' 'ViGEmBus not found'})
Result @{ok=$true;installed=$i}
