@echo off
rem =====================================================================
rem  Deploy\build-release.cmd  -  Test + Publish + Installer
rem  Double-click it, or run it from a Command Prompt (any folder).
rem
rem  Requires: .NET SDK 10 or newer (Visual Studio 2026 includes it; 11.x is fine),
rem            the DevExpress license on this PC, and Inno Setup 7 (or 6.3+).
rem  Output:   Deploy\Output\PayrollApp_Setup_<version>.exe
rem
rem  Before each new release, raise <VersionPrefix> in Payroll\Payroll.vbproj
rem  (format 1.<Delivery>.<patch>, e.g. 1.12.0). Otherwise the installer will
rem  not upgrade the PCs correctly.
rem =====================================================================
setlocal
cd /d "%~dp0.."
set "ROOT=%CD%"
set "PUBLISHDIR=%ROOT%\publish\win-x64"

echo.
echo [1/4] Checking the .NET SDK...
rem Use the 64-bit dotnet (where Visual Studio installs the SDK). A plain "dotnet"
rem may resolve to the 32-bit C:\Program Files (x86)\dotnet, which only sees x86 SDKs.
set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not exist "%DOTNET%" set "DOTNET=dotnet"
set "SDKLIST=%TEMP%\payroll_sdks.txt"
"%DOTNET%" --list-sdks > "%SDKLIST%" 2>&1
rem Any SDK 10 or newer can build net10.0-windows. The newest one (last line) is used.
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
"%DOTNET%" test "%ROOT%\Payroll.Tests\Payroll.Tests.vbproj" -c Release --nologo
if errorlevel 1 goto :fail

echo.
echo [3/4] Publishing self-contained win-x64 to:
echo     %PUBLISHDIR%
rem The output folder is passed explicitly (-o) so it always matches what
rem Deploy\PayrollApp.iss expects, whatever the publish profile says.
if exist "%PUBLISHDIR%" rmdir /s /q "%PUBLISHDIR%"
"%DOTNET%" publish "%ROOT%\Payroll\Payroll.vbproj" -c Release -r win-x64 --self-contained true -p:PublishProfile=FolderProfile -o "%PUBLISHDIR%" --nologo
if errorlevel 1 goto :fail
if not exist "%PUBLISHDIR%\Payroll.exe" (
    echo     Publish finished but Payroll.exe is not in %PUBLISHDIR%.
    echo     Copy the full output above and send it.
    goto :fail
)
echo     OK: %PUBLISHDIR%\Payroll.exe

echo.
echo [4/4] Building the installer (Inno Setup)...
set "ISCC="
for %%p in (
    "%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe"
    "%ProgramFiles%\Inno Setup 7\ISCC.exe"
    "%LOCALAPPDATA%\Programs\Inno Setup 7\ISCC.exe"
    "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
    "%ProgramFiles%\Inno Setup 6\ISCC.exe"
    "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
) do (
    if not defined ISCC if exist %%p set "ISCC=%%~p"
)
if not defined ISCC (
    echo     Inno Setup not found. Install it from https://jrsoftware.org/isinfo.php
    goto :fail
)
echo     Using: %ISCC%
"%ISCC%" /Q "%ROOT%\Deploy\PayrollApp.iss"
if errorlevel 1 goto :fail

echo.
echo DONE. Installer is in: %ROOT%\Deploy\Output
dir /b "%ROOT%\Deploy\Output\*.exe"
echo.
pause
exit /b 0

:fail
echo.
echo *** BUILD FAILED - read the error above. ***
pause
exit /b 1
