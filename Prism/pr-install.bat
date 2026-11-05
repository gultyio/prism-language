@echo off
setlocal
if exist "%~dp0Prism.exe" (
    "%~dp0Prism.exe" pr-install %*
    if not errorlevel 1 exit /b 0
    echo Prism.exe could not install the library. Trying the local package...
) else (
    python "%~dp0prism_ide.py" pr-install %*
    if not errorlevel 1 exit /b 0
)

if not "%~2"=="" goto usage
set "LIBRARY_NAME="
if /I "%~1"=="WC" set "LIBRARY_NAME=WC"
if /I "%~1"=="WC+" set "LIBRARY_NAME=WC+"
if /I "%~1"=="WCPLUS" set "LIBRARY_NAME=WC+"
if /I "%~1"=="BITWIN" set "LIBRARY_NAME=Bitwin"
if /I "%~1"=="IAF" set "LIBRARY_NAME=IAF"
if /I "%~1"=="C-S" set "LIBRARY_NAME=C-S"
if /I "%~1"=="CS" set "LIBRARY_NAME=C-S"
if /I "%~1"=="C-S+" set "LIBRARY_NAME=C-S+"
if /I "%~1"=="CS+" set "LIBRARY_NAME=C-S+"
if /I "%~1"=="CSPLUS" set "LIBRARY_NAME=C-S+"
if /I "%~1"=="C-SPLUS" set "LIBRARY_NAME=C-S+"
if /I "%~1"=="PLATFORMERX" set "LIBRARY_NAME=PlatformerX"
if /I "%~1"=="PX" set "LIBRARY_NAME=PlatformerX"
if /I "%~1"=="MOVEMENTS+" set "LIBRARY_NAME=Movements+"
if /I "%~1"=="MMPLUS" set "LIBRARY_NAME=Movements+"
if /I "%~1"=="MM+" set "LIBRARY_NAME=Movements+"
if /I "%~1"=="CLICKTOSET" set "LIBRARY_NAME=ClickToSet"
if /I "%~1"=="CLICK-TO-SET" set "LIBRARY_NAME=ClickToSet"
if /I "%~1"=="CTS" set "LIBRARY_NAME=ClickToSet"
if /I "%~1"=="ARGON" set "LIBRARY_NAME=Argon"
if /I "%~1"=="PLM_KIT" set "LIBRARY_NAME=PLM_Kit"
if /I "%~1"=="PLM-KIT" set "LIBRARY_NAME=PLM_Kit"
if /I "%~1"=="PLMKIT" set "LIBRARY_NAME=PLM_Kit"
if /I "%~1"=="PLM" set "LIBRARY_NAME=PLM_Kit"

if not defined LIBRARY_NAME (
    echo Unknown library "%~1". Run "prism --help" for supported libraries.
    exit /b 2
)
if not exist "%~dp0libraries\%LIBRARY_NAME%.prism" (
    echo Local package not found: "%~dp0libraries\%LIBRARY_NAME%.prism"
    exit /b 1
)
if not defined APPDATA set "APPDATA=%USERPROFILE%\AppData\Roaming"
set "LIBRARY_DIRECTORY=%APPDATA%\Prism\libraries"
if not exist "%LIBRARY_DIRECTORY%" mkdir "%LIBRARY_DIRECTORY%"
if errorlevel 1 (
    echo Could not create library directory: "%LIBRARY_DIRECTORY%"
    exit /b 1
)
copy /Y "%~dp0libraries\%LIBRARY_NAME%.prism" "%LIBRARY_DIRECTORY%\%LIBRARY_NAME%.prism" >nul
if errorlevel 1 (
    echo Could not install "%LIBRARY_NAME%" to "%LIBRARY_DIRECTORY%".
    exit /b 1
)
echo Installed %LIBRARY_NAME% to "%LIBRARY_DIRECTORY%\%LIBRARY_NAME%.prism"
exit /b 0

:usage
echo Usage: pr-install ^<library-name^>
exit /b 2
