@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA="
start "" "AgroHaritaAnkara.exe" --choose
exit /b %errorlevel%
