@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Windows x64 ve .NET Framework 4.8 gerekli. 1>&2
  exit /b 1
)
if not exist bin mkdir bin || exit /b 1
if not exist bin\assets mkdir bin\assets || exit /b 1
copy /y "assets\agroharita.ico" "bin\assets\agroharita.ico" >nul || exit /b 1
"%CSC%" /nologo /codepage:65001 /unsafe /optimize+ /target:winexe /platform:x64 /win32icon:assets\agroharita.ico /reference:System.Windows.Forms.dll /reference:System.Windows.Forms.DataVisualization.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /out:bin\AgroHaritaAnkara.exe Desktop.cs TerrainModel.cs DataPackage.cs AnnualWindow.cs FrostHistory.cs MicroModel.cs MicroWindow.cs Province.cs Satellite.cs ProductResults.cs CropColours.cs Balance.cs BalanceWindow.cs ScientificScenarios.cs GrowthHydraulics.cs SpectralSeries.cs RegionPackages.cs ReleaseInfo.cs PackageManager.cs
if errorlevel 1 exit /b 1
copy /y "data\crops_tr.json" "bin\crops_tr.json" >nul || exit /b 1
copy /y "docs\VERI_ERISIMI.md" "bin\VERI_ERISIMI.md" >nul || exit /b 1
if /i "%~1"=="--ankara" exit /b 0
"%CSC%" /nologo /codepage:65001 /platform:x64 /unsafe /optimize+ /reference:System.IO.Compression.dll /out:bin\OpenData.exe tools\OpenData.cs
if errorlevel 1 exit /b 1
bin\OpenData.exe open-data bin\ankara-data --cache || exit /b 1
if /i "%~1"=="--open" exit /b 0
"%CSC%" /nologo /codepage:65001 /platform:x64 /reference:System.Web.Extensions.dll /out:bin\MakeDemo.exe tools\MakeDemo.cs
if errorlevel 1 exit /b 1
bin\MakeDemo.exe
if errorlevel 1 exit /b 1
echo OK - bin\AgroHaritaAnkara.exe
exit /b 0
