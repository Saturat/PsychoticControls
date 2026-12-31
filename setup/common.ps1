# Общее для скриптов настройки Psychotic Controls. Подключается из vigembus.ps1, ds4windows.ps1 и warthunder.ps1
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$Utf8=New-Object Text.UTF8Encoding $false
$script:Stdout=New-Object IO.StreamWriter([Console]::OpenStandardOutput(),$Utf8);$script:Stdout.AutoFlush=$true
[Net.ServicePointManager]::SecurityProtocol=[Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
function T($r,$e){if($Lang -eq 'ru'){$r}else{$e}}
# Удалённый драйвер остаётся в списке служб до перезагрузки: он помечен DeleteFlag и уже не работает
function Get-Driver($name){$s=Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$name" -ErrorAction SilentlyContinue;if(!$s){'none'}elseif($s.PSObject.Properties['DeleteFlag'] -and $s.DeleteFlag -eq 1){'removed'}else{'ok'}}
function Need-Restart($name){if((Get-Driver $name) -eq 'removed'){throw (T "прежняя версия $name удалена не полностью: перезагрузите компьютер и повторите" "the previous $name is not fully removed: restart the computer and try again")}}
function Say($s){$script:Stdout.WriteLine([string]$s)}
# последняя строка вывода: ответ для программы
function Result($h){$script:Stdout.WriteLine('RESULT '+(ConvertTo-Json $h -Compress -Depth 5))}
# trap действует только в своём файле, поэтому каждый скрипт ставит его сам
function Fail($e){Say ((T 'Ошибка: ' 'Error: ')+$e.Exception.Message);Result @{ok=$false;error=$e.Exception.Message}}
# Скачивает файл в новую временную папку и не отдаёт его, пока не сойдутся контрольная сумма или подпись издателя
function Get-Verified($Url,$Name,$Sha256,$Signer){
 $dir=New-Item -ItemType Directory (Join-Path $env:TEMP ('psychotic-'+[guid]::NewGuid().ToString('N')));$file=Join-Path $dir $Name
 Say ((T 'Загрузка: ' 'Downloading: ')+$Url)
 Invoke-WebRequest $Url -OutFile $file -UseBasicParsing
 if($Sha256 -and (Get-FileHash $file -Algorithm SHA256).Hash -ne $Sha256){Remove-Item $dir -Recurse -Force;throw (T "$Name не соответствует официальной контрольной сумме, файл удалён" "$Name does not match the official checksum, file removed")}
 if($Signer){$s=Get-AuthenticodeSignature $file;if($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notlike "*O=$Signer*"){Remove-Item $dir -Recurse -Force;throw (T "цифровая подпись $Signer у файла $Name не подтверждена, файл удалён" "$Name is not signed by $Signer, file removed")}}
 Say (T 'Подлинность файла подтверждена' 'File verified');$file}
