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

echo Compilation du plugin IA...
dotnet build -c Release -nologo
if errorlevel 1 (
  echo [ERREUR] La compilation a echoue. Copie le texte ci-dessus a Claude.
  pause
  exit /b 1
)

if not exist "%GAME%\BepInEx\plugins" mkdir "%GAME%\BepInEx\plugins"
copy /Y "bin\Release\CastleStoryRework.SmarterBricktrons.dll" "%GAME%\BepInEx\plugins\" >nul
rem Patcher (reparation de BepInEx.cfg et numero Steam), charge par le prechargeur avant les plugins.
if not exist "%GAME%\BepInEx\patchers" mkdir "%GAME%\BepInEx\patchers"
copy /Y "bin\Release\CastleStoryRework.SmarterBricktrons.Patcher.dll" "%GAME%\BepInEx\patchers\" >nul
rem Ancien nom de la DLL (avant le renommage anglais) : BepInEx l ecarte (meme GUID, version plus ancienne), on la retire.
if exist "%GAME%\BepInEx\plugins\CastleStoryRework.AI.dll" del "%GAME%\BepInEx\plugins\CastleStoryRework.AI.dll"
echo.
echo OK : plugin installe dans work\Castle Story\BepInEx\plugins
echo Lance work\Castle Story\Castle Story.exe, reglages : work\Castle Story\BepInEx\config\fr.kiwisavage.castlestoryrework.ai.cfg
pause
