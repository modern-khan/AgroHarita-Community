@echo off
setlocal
cd /d "%~dp0" || exit /b 1
call build.bat --open || exit /b 1
set "AGROHARITA_DATA=%CD%\bin\ankara-data"
start "" "bin\AgroHaritaAnkara.exe" --region
exit /b %errorlevel%
