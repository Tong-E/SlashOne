@echo off
setlocal
set "SLASHONE_PROJECT=%~dp0SlashOne.csproj"
set "SLASHONE_EXE=%~dp0bin\Debug\net10.0-windows\SlashOne.exe"

echo [1/2] Building SlashOne...
dotnet build "%SLASHONE_PROJECT%" --configuration Debug --nologo
set "SLASHONE_RESULT=%ERRORLEVEL%"
if not "%SLASHONE_RESULT%"=="0" goto result
if /i "%~1"=="--build-only" goto result

echo [2/2] Starting SlashOne. See the bottom of the app window for operation results.
start "" /wait "%SLASHONE_EXE%"
set "SLASHONE_RESULT=%ERRORLEVEL%"

:result
echo.
echo Exit code: %SLASHONE_RESULT%
if /i not "%~1"=="--build-only" pause
exit /b %SLASHONE_RESULT%
