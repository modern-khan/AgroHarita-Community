@echo off
setlocal
if not "%~1"=="" set "AGROHARITA_DATA=%~f1"
cd /d "%~dp0" || exit /b 1
start "" "AgroHaritaAnkara.exe" --ankara
exit /b %errorlevel%
