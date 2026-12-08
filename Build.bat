@echo off
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
 echo Install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0 then run this again.
 pause
 exit /b 1
)
dotnet publish Baseline.csproj -c Release -r win-x64 --self-contained true -o Browser
if errorlevel 1 (
 echo Build failed. Check the error above.
 pause
 exit /b 1
)
echo Build complete. Open the Browser folder to launch Baseline Entertainment.
start "" "%~dp0Browser\Baseline Entertainment.exe"
pause
