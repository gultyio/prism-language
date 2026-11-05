@echo off
setlocal

set "ENGINE_SOURCE=Prism Engine.zig"
set "ENGINE_EXE=zig-out\bin\PrismEngine.exe"

if "%~1"=="" (
    set /p "SCRIPT_PATH=Enter the path to a Prism scene script: "
) else (
    set "SCRIPT_PATH=%~1"
)

if not defined SCRIPT_PATH (
    echo No Prism scene script was provided.
    pause
    exit /b 2
)

for %%F in ("%SCRIPT_PATH%") do set "SCRIPT_PATH=%%~fF"
if not exist "%SCRIPT_PATH%" (
    echo Prism scene script not found: "%SCRIPT_PATH%"
    pause
    exit /b 2
)

pushd "%~dp0"
if not exist "zig-out\bin" mkdir "zig-out\bin"
where zig >nul 2>nul
if errorlevel 1 (
    echo Zig was not found on PATH. Install Zig 0.17 or newer.
    popd
    pause
    exit /b 1
)

echo Building Prism Engine from "%ENGINE_SOURCE%"...
zig build-exe "%ENGINE_SOURCE%" -O ReleaseFast -femit-bin="%ENGINE_EXE%"
if errorlevel 1 (
    echo Failed to build Prism Engine.
    popd
    pause
    exit /b 1
)

for %%F in ("%SCRIPT_PATH%") do set "PREVIEW_PATH=%%~dpnF.svg"
echo Running "%SCRIPT_PATH%"...
"%ENGINE_EXE%" "%SCRIPT_PATH%" "%PREVIEW_PATH%"
if errorlevel 1 (
    echo Prism Engine failed to run the scene.
    popd
    pause
    exit /b 1
)

if exist "%PREVIEW_PATH%" start "" "%PREVIEW_PATH%"
popd
exit /b 0
