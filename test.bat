@echo off
setlocal
if not "%~1"=="" set "FULL_DATA=%~f1"
if "%~1"=="" set "FULL_DATA="
cd /d "%~dp0" || exit /b 1
set "AGROHARITA_DATA="
set "AGROHARITA_DEFAULT_CATALOG=1"
call build.bat || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /platform:x64 /optimize+ /reference:System.Drawing.dll /reference:bin\AgroHaritaAnkara.exe /out:bin\ProductResultsCheck.exe tools\ProductResultsCheck.cs
if errorlevel 1 exit /b 1
bin\ProductResultsCheck.exe --demo || exit /b 1
set "AGROHARITA_DATA=%CD%\bin\ankara-data"
bin\ProductResultsCheck.exe || exit /b 1
if not defined FULL_DATA exit /b 0
set "AGROHARITA_DATA=%FULL_DATA%"
bin\ProductResultsCheck.exe
exit /b %errorlevel%
