@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA="
if not exist "demo-data\SYNTHETIC" (
  echo Demo paketi eksik. ZIP dosyasinin tamamini klasore cikarin. 1>&2
  exit /b 1
)
start "" "AgroHaritaAnkara.exe" --demo
exit /b %errorlevel%
