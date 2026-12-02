@echo off
rem =====================================================================
rem  Deploy\build-release.cmd  -  Test + Publish + Installer (Delivery 11)
rem  I-double-click, o patakbuhin sa Command Prompt mula kahit saan.
rem  Kailangan: .NET 10 SDK (kasama ng Visual Studio 2026), DevExpress license sa PC na ito,
rem             Inno Setup 6.3+.
rem  Output:    Deploy\Output\PayrollApp_Setup_<version>.exe
rem  TANDAAN:   Itaas muna ang <VersionPrefix> sa Payroll\Payroll.vbproj bago mag-build ng bagong release.
rem =====================================================================
setlocal
cd /d "%~dp0.."

echo.
echo [1/4] Checking .NET 10 SDK...
dotnet --list-sdks | findstr /b "10." >nul
if errorlevel 1 (
    echo     .NET 10 SDK not found. Install Visual Studio 2026 or the .NET 10 SDK.
    goto :fail
)

echo.
echo [2/4] Running unit tests (Payroll.Tests)...
dotnet test Payroll.Tests\Payroll.Tests.vbproj -c Release --nologo
if errorlevel 1 goto :fail

echo.
echo [3/4] Publishing self-contained win-x64 to publish\win-x64 ...
dotnet publish Payroll\Payroll.vbproj -c Release -r win-x64 --self-contained true -p:PublishProfile=FolderProfile --nologo
if errorlevel 1 goto :fail

echo.
echo [4/4] Building installer (Inno Setup)...
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
    echo     Inno Setup 6 not found. Install it from https://jrsoftware.org/isinfo.php
    goto :fail
)
"%ISCC%" /Q Deploy\PayrollApp.iss
if errorlevel 1 goto :fail

echo.
echo DONE. Installer is in: %CD%\Deploy\Output
dir /b Deploy\Output\*.exe
echo.
pause
exit /b 0

:fail
echo.
echo *** BUILD FAILED - basahin ang error sa itaas. ***
pause
exit /b 1
