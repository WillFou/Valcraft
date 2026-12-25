@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "Build\Valcraft.exe" (
    echo Construire le Player Windows 0.55.1 depuis Unity avant ce test.
    popd
    exit /b 2
)
if not exist "Logs" mkdir "Logs"
set "log=%CD%\Logs\0551-Prechargement-%RANDOM%-%RANDOM%.log"
echo Vol de 630 blocs apres preparation du terrain. Journal "%log%"
start "" /wait "%CD%\Build\Valcraft.exe" -valcraftCheck -valcraftPreloadCheck -valcraftGraphics=3 -logFile "%log%"
if errorlevel 1 goto failed
findstr /L /C:"VALCRAFT PRELOAD CHECK PASSED" "%log%" >nul || goto failed
findstr /I /L /C:"NullReferenceException" /C:"IndexOutOfRangeException" /C:"Shader error in" /C:"InvalidOperationException" /C:"MissingReferenceException" "%log%" >nul && goto failed
findstr /L /C:"Warmup " /C:"Flight 630 m" "%log%"
echo SUCCES - captures dans Build.
popd
exit /b 0
:failed
echo ECHEC - consulter "%log%".
popd
exit /b 1
