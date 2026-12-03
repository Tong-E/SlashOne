@echo off
setlocal
rem ==========================================================================
rem  SlashOne build script
rem
rem  Usage:
rem    build.cmd             -> ..\release<ver>\SlashOne-<ver>-win-x64.msi
rem    build.cmd portable    -> ..\release<ver>\SlashOne-<ver>-win-x64-portable.exe
rem
rem  Both outputs are SELF-CONTAINED: the end user does NOT need to install
rem  the .NET runtime. Just install (or double-click) and run.
rem
rem  Version number lives in SlashOne.csproj only. Change it there, and the
rem  output folder becomes ..\release<newversion>\ automatically.
rem ==========================================================================

cd /d "%~dp0"
set "PATH=%PATH%;%USERPROFILE%\.dotnet\tools"

rem --- read version from csproj (single source of truth) ---
for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "(Select-Xml -Path 'SlashOne.csproj' -XPath '//Version').Node.InnerText"`) do set "VERSION=%%v"
if not defined VERSION (
  echo [ERROR] Cannot read Version from SlashOne.csproj
  exit /b 1
)

rem --- release output folder sits next to the codes folder ---
set "OUT=..\release%VERSION%"
set "OUTABS=%CD%\%OUT%"
echo Version: %VERSION%
echo Output : %OUTABS%
echo.

set "MODE=%~1"
if /i "%MODE%"=="portable" goto portable

rem ======================= MSI installer ===================================
where wix >nul 2>nul
if errorlevel 1 (
  echo [ERROR] WiX Toolset not found in PATH.
  echo.
  echo Install the free v5 release ^(v7+ demands a paid OSMF license^):
  echo     dotnet tool install --global wix --version 5.0.2
  echo.
  exit /b 1
)

echo [1/2] Publishing self-contained single-file exe ^(end user needs no .NET^)...
dotnet publish SlashOne.csproj -p:PublishProfile=win-x64 -p:Version=%VERSION% --nologo
if errorlevel 1 goto fail

echo.
echo [2/2] Building MSI...
if not exist "%OUT%" mkdir "%OUT%"
wix build packaging\SlashOne.wxs -d Version=%VERSION% -pdb "obj\SlashOne.wixpdb" -o "%OUT%\SlashOne-%VERSION%-win-x64.msi"
if errorlevel 1 goto fail

echo.
echo Done: %OUT%\SlashOne-%VERSION%-win-x64.msi
exit /b 0

rem ==================== portable single exe =================================
:portable
echo [1/1] Publishing compressed portable exe...
if not exist "%OUT%" mkdir "%OUT%"
if exist "obj\portable-tmp" rmdir /s /q "obj\portable-tmp"
dotnet publish SlashOne.csproj -p:PublishProfile=win-x64 -p:Version=%VERSION% -p:EnableCompressionInSingleFile=true -o "obj\portable-tmp" --nologo
if errorlevel 1 goto fail
move /y "obj\portable-tmp\SlashOne.exe" "%OUT%\SlashOne-%VERSION%-win-x64-portable.exe" >nul
if errorlevel 1 goto fail
rmdir /s /q "obj\portable-tmp"

echo.
echo Done: %OUT%\SlashOne-%VERSION%-win-x64-portable.exe
exit /b 0

:fail
echo.
echo [FAILED] Build aborted.
exit /b 1
