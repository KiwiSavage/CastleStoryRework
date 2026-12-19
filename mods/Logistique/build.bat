@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
set "GAME=%~dp0..\..\work\Castle Story"

if not exist "%GAME%\BepInEx\core\BepInEx.dll" (
  echo [ERREUR] BepInEx n'est pas installe dans work\Castle Story.
  echo Dezippe BepInEx 5 x64 a cote de "Castle Story.exe", lance le jeu une fois, puis relance ce script.
  pause
  exit /b 1
)

echo Compilation du plugin IA (reference par Logistique)...
dotnet build "..\AI\CastleStoryRework.AI.csproj" -c Release -nologo
if errorlevel 1 (
  echo [ERREUR] La compilation du plugin IA a echoue. Copie le texte ci-dessus a Claude.
  pause
  exit /b 1
)

echo Compilation du plugin Logistique (version d'essai : pont-levis, herse, rails et wagons)...
rem Essai=true : fonctions non publiees, pour les tests dans work\. Construire-Paquets.ps1 compile sans.
dotnet build -c Release -nologo -p:Essai=true
if errorlevel 1 (
  echo [ERREUR] La compilation a echoue. Copie le texte ci-dessus a Claude.
  pause
  exit /b 1
)

if not exist "%GAME%\BepInEx\plugins" mkdir "%GAME%\BepInEx\plugins"
copy /Y "bin\Release\CastleStoryRework.Logistics.dll" "%GAME%\BepInEx\plugins\" >nul
rem Ancien nom de la DLL (avant le renommage anglais) : BepInEx l ecarte (meme GUID, version plus ancienne), on la retire.
if exist "%GAME%\BepInEx\plugins\CastleStoryRework.Logistique.dll" del "%GAME%\BepInEx\plugins\CastleStoryRework.Logistique.dll"
echo.
echo OK : plugin installe (installe aussi le plugin IA : mods\AI\build.bat) dans work\Castle Story\BepInEx\plugins
echo Lance work\Castle Story\Castle Story.exe, reglages : work\Castle Story\BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg
pause
