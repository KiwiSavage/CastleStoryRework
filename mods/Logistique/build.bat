@echo off
chcp 65001 >nul
rem Compile le plugin et l'installe dans work\Castle Story (logique commune : outils\Compiler-Mod.ps1).
rem -Essai : pont-levis, herse, rails et wagons, non publies ; Construire-Paquets.ps1 compile sans.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\outils\Compiler-Mod.ps1" -Mod Logistique -Installer -Essai
pause
