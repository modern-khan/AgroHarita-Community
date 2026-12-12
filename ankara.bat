@echo off
setlocal
if not "%~1"=="" set "AGROHARITA_DATA=%~f1"
cd /d "%~dp0" || exit /b 1
if not defined AGROHARITA_DATA if exist "data\grids.json" set "AGROHARITA_DATA=%CD%\data"
if not defined AGROHARITA_DATA goto choose
if exist "%AGROHARITA_DATA%\SYNTHETIC" (
  echo Sentetik paket Ankara verisi olarak kullanilamaz. demo.bat kullanin. 1>&2
  exit /b 1
)
for %%F in (grids.json boundary.json terrain.bin worldcover2021.bin.gz climate.bin chemistry.bin runoff.bin moisture.bin winter.bin frost.bin incoming.bin acc.bin dir.bin) do (
  if not exist "%AGROHARITA_DATA%\%%F" (
    echo Ankara veri paketi eksik. Bulunamayan dosya: %%F 1>&2
    echo Veri klasorunu kontrol edin veya demo.bat ile ornegi acin. 1>&2
    exit /b 1
  )
)
:choose
call build.bat --ankara || exit /b 1
start "" "bin\AgroHaritaAnkara.exe" --ankara
exit /b %errorlevel%
