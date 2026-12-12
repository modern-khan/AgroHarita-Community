@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA=%CD%\ankara-data"
start "" "AgroHaritaAnkara.exe" --region
exit /b %errorlevel%
