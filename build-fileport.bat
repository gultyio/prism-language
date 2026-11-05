@echo off
setlocal
pushd "%~dp0"
dotnet publish FilePort.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o "publish\win-x64"
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
