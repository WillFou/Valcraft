param([ValidateRange(1,3600)][int]$TimeoutSeconds = 600)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$exe = Join-Path $root 'Build\Valcraft.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Build/Valcraft.exe absent. Dans Unity: Valcraft > Construire pour Windows.' }
$logs = Join-Path $root 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log = Join-Path $logs ('013-Expeditions-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
$arguments = '-valcraftCheck -valcraftGraphics=2 -valcraftExpeditionsCheck -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "' + $log + '"'
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $arguments -PassThru
if (!$process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    throw "Test interrompu apres $TimeoutSeconds secondes. Journal: $log"
}
$process.Refresh()
if (!(Test-Path -LiteralPath $log)) { throw "Journal introuvable: $log" }
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'VALCRAFT EXPEDITIONS CHECK PASSED' -Quiet)) {
    throw "Test non valide (code $($process.ExitCode)). Journal: $log"
}
Write-Host "VALCRAFT EXPEDITIONS CHECK PASSED - journal: $log" -ForegroundColor Green
Write-Host 'Captures: Expeditions-*.png dans le dossier Build'
