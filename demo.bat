@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA="
call build.bat || exit /b 1
start "" "bin\AgroHaritaAnkara.exe" --demo
exit /b %errorlevel%
