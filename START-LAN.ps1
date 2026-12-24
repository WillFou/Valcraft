param(
    [Parameter(Mandatory=$true)][ValidateSet('Host','Join')][string]$Role,
    [Parameter(Mandatory=$true)][string]$Address,
    [Parameter(Mandatory=$true)][ValidateRange(100000,999999)][int]$Code,
    [ValidateRange(1024,65535)][int]$Port=27821
)
$ErrorActionPreference='Stop'
$exe=Join-Path $PSScriptRoot 'Build\Valcraft.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Build/Valcraft.exe absent. Construire dans Unity.' }
$ip=$null
if (-not ([System.Net.IPAddress]::TryParse($Address,[ref]$ip)) -or $ip.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork) { throw 'Adresse IPv4 attendue.' }
$b=$ip.GetAddressBytes()
if (!($b[0] -eq 127 -or $b[0] -eq 10 -or ($b[0] -eq 172 -and $b[1] -ge 16 -and $b[1] -le 31) -or ($b[0] -eq 192 -and $b[1] -eq 168))) { throw 'Adresse IPv4 privee requise.' }
$flag=if ($Role -eq 'Host') {'-valcraftHost='} else {'-valcraftJoin='}
$logs=Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log=Join-Path $logs ('022-LAN-'+$Role+'-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.log')
$argsList=@(($flag+$ip.ToString()),('-valcraftCode='+$Code),('-valcraftPort='+$Port),'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',('"'+$log+'"'))
Start-Process -FilePath $exe -WorkingDirectory $PSScriptRoot -ArgumentList $argsList
Write-Host "Session LAN temporaire. Journal: $log"
