@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "editor=%ProgramFiles%\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe"
if not "%~1"=="" set "editor=%~f1"
if not exist "%editor%" (
    echo Unity 6000.6.3f1 introuvable. Passer le chemin de Unity.exe en premier argument.
    popd
    exit /b 2
)
if not exist "Logs" mkdir "Logs"
set "log=%CD%\Logs\0552-Build-%RANDOM%-%RANDOM%.log"
echo Fermer ce projet dans Unity avant la compilation. Journal "%log%"
start "" /wait "%editor%" -batchmode -quit -buildTarget Win64 -projectPath "%CD%" -executeMethod ValcraftBuild.Windows -logFile "%log%"
if errorlevel 1 goto failed
if not exist "Build\Valcraft.exe" goto failed
findstr /L /C:"VALCRAFT WINDOWS BUILD 0552 PASSED" "%log%" >nul || goto failed
findstr /I /L /C:"error CS" /C:"Shader error in" "%log%" >nul && goto failed
call "%CD%\TEST-0552.cmd"
set "result=%errorlevel%"
popd
exit /b %result%
:failed
echo Echec de la compilation. Voir "%log%".
popd
exit /b 1
