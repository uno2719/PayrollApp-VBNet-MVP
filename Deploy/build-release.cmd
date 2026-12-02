@echo off
rem =====================================================================
rem  Deploy\build-release.cmd  -  Test + Publish + Installer (Delivery 11)
rem  I-double-click, o patakbuhin sa Command Prompt mula kahit saan.
rem  Kailangan: .NET SDK 10 o mas bago (kasama ng Visual Studio 2026; puwede ang 11.x), DevExpress license sa PC na ito,
rem             Inno Setup 6.3+.
rem  Output:    Deploy\Output\PayrollApp_Setup_<version>.exe
rem  TANDAAN:   Itaas muna ang <VersionPrefix> sa Payroll\Payroll.vbproj bago mag-build ng bagong release.
rem =====================================================================
setlocal
cd /d "%~dp0.."

echo.
echo [1/4] Checking .NET 10 SDK...
rem Ang 64-bit na dotnet ang gamitin (dito naglalagay ng SDK ang Visual Studio 2026).
rem Kapag "dotnet" lang, puwedeng ang 32-bit na C:\Program Files (x86)\dotnet ang mauna sa PATH,
rem at x86 SDKs lang ang nakikita noon.
set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not exist "%DOTNET%" set "DOTNET=dotnet"
set "SDKLIST=%TEMP%\payroll_sdks.txt"
"%DOTNET%" --list-sdks > "%SDKLIST%" 2>&1
rem SDK 10 PATAAS ang tinatanggap: kayang i-build ng mas bagong SDK (hal. 11.x ng VS 2026)
rem ang net10.0-windows. Ang pinakabago (huling linya) ang kukunin.
set "SDKVER="
for /f "tokens=1" %%v in ('findstr /c:"[" "%SDKLIST%"') do (
    for /f "tokens=1 delims=." %%m in ("%%v") do (
        if %%m GEQ 10 set "SDKVER=%%v"
    )
)
if not defined SDKVER (
    echo     .NET SDK 10 or newer not found.
    echo     dotnet used: %DOTNET%
    echo     SDKs found:
    type "%SDKLIST%"
    echo     All dotnet.exe on PATH:
    where dotnet
    echo     Fix: Visual Studio Installer - Modify - Individual components - ".NET 10 SDK",
    echo          or install the x64 .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0
    goto :fail
)
echo     OK: .NET SDK %SDKVER%  (%DOTNET%)

echo.
echo [2/4] Running unit tests (Payroll.Tests)...
"%DOTNET%" test Payroll.Tests\Payroll.Tests.vbproj -c Release --nologo
if errorlevel 1 goto :fail

echo.
echo [3/4] Publishing self-contained win-x64 to publish\win-x64 ...
"%DOTNET%" publish Payroll\Payroll.vbproj -c Release -r win-x64 --self-contained true -p:PublishProfile=FolderProfile --nologo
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
