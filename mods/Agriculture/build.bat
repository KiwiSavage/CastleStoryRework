@echo off
chcp 65001 >nul
rem Compile le plugin et l'installe dans work\Castle Story (logique commune : outils\Compiler-Mod.ps1).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\outils\Compiler-Mod.ps1" -Mod Agriculture -Installer
pause
