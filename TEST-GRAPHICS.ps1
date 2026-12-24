param(
    [ValidateSet('Compare','Classic','Balanced','Ultra')][string]$Mode = 'Compare',
    [ValidateRange(1,3600)][int]$TimeoutSeconds = 600
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$exe = Join-Path $root 'Build\Valcraft.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Build/Valcraft.exe absent. Dans Unity: Valcraft > Construire pour Windows.' }
$logs = Join-Path $root 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log = Join-Path $logs ('017-' + $Mode + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
$level = @{Compare=0; Classic=0; Balanced=1; Ultra=2}[$Mode]
$check = if ($Mode -eq 'Compare') {' -valcraftGraphicsCheck'} else {''}
$marker = if ($Mode -eq 'Compare') {'VALCRAFT GRAPHICS CHECK PASSED'} else {'VALCRAFT CHECK PASSED'}
$arguments = '-valcraftCheck -valcraftGraphics=' + $level + $check + ' -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "' + $log + '"'
$process = Start-Process -FilePath $exe -WorkingDirectory $root -ArgumentList $arguments -PassThru
if (!$process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    throw "Test interrompu apres $TimeoutSeconds secondes. Journal: $log"
}
$process.Refresh()
if (!(Test-Path -LiteralPath $log)) { throw "Journal introuvable: $log" }
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch $marker -Quiet)) {
    throw "Test non valide (code $($process.ExitCode)). Journal: $log"
}
if (Select-String -LiteralPath $log -Pattern 'Shader error in|failed to compile shader|shader is not supported' -Quiet) {
    throw "Erreur de shader detectee. Journal: $log"
}
Write-Host "$marker - journal: $log" -ForegroundColor Green
if ($Mode -eq 'Compare') { Write-Host 'Captures: Build/Graphics-check' }
