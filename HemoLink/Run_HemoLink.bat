@echo off
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK was not found. Install the .NET 11 SDK, then try again.
  pause
  exit /b 1
)
echo Starting HemoLink at http://localhost:5080
echo Keep this window open while using the website.
dotnet run --urls http://localhost:5080
pause
