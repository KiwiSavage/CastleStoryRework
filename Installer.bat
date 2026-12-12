@echo off
rem Castle Story Rework - installation en un clic (voir Installer.ps1 pour les options)
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Installer.ps1" %*
pause
