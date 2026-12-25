@echo off
setlocal EnableExtensions EnableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "Build\Valcraft.exe" (
    echo Cree d'abord le jeu avec le menu Valcraft dans Unity.
    popd
    pause
    exit /b 2
)
echo VALCRAFT 0.55.1 - Deux joueurs sur un reseau prive de confiance
echo Pour rejouer, garder le meme PC hote, la meme graine et les memes roles.
choice /C HI /N /M "H = Heberger, I = Invite  "
set "role=Host"
if errorlevel 2 set "role=Join"
choice /C AC /N /M "A = Aventure persistante, C = Creatif temporaire  "
set "mode=-valcraftAdventure"
if errorlevel 2 set "mode="
set "ip="
set "code="
set "seed=32021"
set /p "ip=IPv4 privee du PC hote (127.0.0.1 pour un essai local) : "
set /p "code=Code commun de six chiffres (100000 a 999999) : "
if defined mode set /p "seed=Graine commune, non nulle [32021] : "
if not defined ip goto bad
if not defined code goto bad
for /f "delims=0123456789." %%G in ("!ip!") do goto bad
for /f "delims=0123456789" %%G in ("!code!") do goto bad
for /f "delims=-0123456789" %%G in ("!seed!") do goto bad
if "!code:~5,1!"=="" goto bad
if not "!code:~6,1!"=="" goto bad
if "!code:~0,1!"=="0" goto bad
if "!seed!"=="0" goto bad
if not exist Logs mkdir Logs
start "" "Build\Valcraft.exe" "-valcraft!role!=!ip!" "-valcraftCode=!code!" !mode! "-valcraftSeed=!seed!" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "Logs\LAN-!role!-!RANDOM!.log"
popd
exit /b 0
:bad
echo Verifie l'adresse, le code et la graine.
popd
pause
exit /b 3
