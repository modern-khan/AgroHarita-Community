@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA=%CD%\open-data"
start "" "AgroHaritaAnkara.exe" --region
exit /b %errorlevel%
