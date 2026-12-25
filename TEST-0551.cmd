@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "Build\Valcraft.exe" (
    echo Build\Valcraft.exe absent. Dans Unity, choisir Valcraft puis Construire pour Windows.
    popd
    exit /b 2
)
set "reports=%CD%\Logs\0551-%RANDOM%-%RANDOM%"
mkdir "%reports%" || (popd & exit /b 3)
echo Journaux dans "%reports%"
set "result=0"
call :run valcraftBuildingCheck BUILDING
if errorlevel 1 set "result=1"
call :run valcraftNoirecimeCheck NOIRECIME
if errorlevel 1 set "result=1"
call :run valcraftEscortCheck ESCORT
if errorlevel 1 set "result=1"
call :run valcraftSkyCheck SKY
if errorlevel 1 set "result=1"
call :run valcraftWorldgenCheck WORLDGEN
if errorlevel 1 set "result=1"
call :run valcraftTrailCheck TRAIL
if errorlevel 1 set "result=1"
call :run valcraftLanCheck LAN
if errorlevel 1 set "result=1"
call :run valcraftTidesCheck TIDES
if errorlevel 1 set "result=1"
call :run valcraftCoopCheck COOP
if errorlevel 1 set "result=1"
call :run valcraftUltraPlusCheck HORIZON
if errorlevel 1 set "result=1"
if "%result%"=="0" (echo SUCCES - dix suites du Player terminees.) else (echo ECHEC - consulter les journaux.)
popd
exit /b %result%

:run
echo Execution de %2...
set "log=%reports%\%2.log"
start "" /wait "%CD%\Build\Valcraft.exe" -valcraftCheck -%1 -valcraftGraphics=2 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "%log%"
if errorlevel 1 goto failed
if not exist "%log%" goto failed
findstr /L /C:"VALCRAFT %2 CHECK PASSED" "%log%" >nul || goto failed
findstr /I /L /C:"NullReferenceException" /C:"IndexOutOfRangeException" /C:"Shader error in" /C:"InvalidOperationException" /C:"MissingReferenceException" /C:"ArgumentOutOfRangeException" "%log%" >nul && goto failed
echo OK %2
exit /b 0

:failed
echo ECHEC %2 - "%log%"
exit /b 1
