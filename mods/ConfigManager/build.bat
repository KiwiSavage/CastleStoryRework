@echo off
rem BepInEx.ConfigurationManager (menu de reglages en jeu, touche F1) - compile et installe dans work\Castle Story
rem Source : https://github.com/BepInEx/BepInEx.ConfigurationManager (licence LGPL-3.0), copie dans src\
setlocal
cd /d "%~dp0"
set GAME=%~dp0..\..\work\Castle Story
echo Compilation de ConfigurationManager (la 1re fois, telechargement des dependances NuGet)...
dotnet build "src\ConfigurationManager\ConfigurationManager.csproj" -c Release -p:SolutionDir="%~dp0src\\"
if errorlevel 1 goto err
if not exist "%GAME%\BepInEx\plugins\ConfigurationManager" mkdir "%GAME%\BepInEx\plugins\ConfigurationManager"
copy /y "src\bin\BepInEx5\ConfigurationManager.dll" "%GAME%\BepInEx\plugins\ConfigurationManager\" >nul
if errorlevel 1 goto err
if exist "src\Translations\fr" (
  if not exist "%GAME%\BepInEx\Translation\fr" mkdir "%GAME%\BepInEx\Translation\fr"
  xcopy /y /e /q "src\Translations\fr\*" "%GAME%\BepInEx\Translation\fr\" >nul
)
echo.
echo [OK] ConfigurationManager installe. En jeu : touche F1 pour ouvrir les reglages.
pause
exit /b 0
:err
echo.
echo [ERREUR] La compilation a echoue. Copie le texte ci-dessus a Claude.
pause
exit /b 1
