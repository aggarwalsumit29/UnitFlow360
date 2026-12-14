@echo off
setlocal
set "SOURCE=%~dp0"
set "TARGET=%LOCALAPPDATA%\Programs\UnitFlow360"
set "SHORTCUT=%APPDATA%\Microsoft\Windows\Start Menu\Programs\UnitFlow360.lnk"

if not exist "%SOURCE%UnitFlow360.App.exe" (
  echo UnitFlow360.App.exe was not found. Extract the complete ZIP package first.
  pause
  exit /b 1
)

if not exist "%TARGET%" mkdir "%TARGET%"
robocopy "%SOURCE%" "%TARGET%" /E /R:1 /W:1
if %ERRORLEVEL% GEQ 8 (
  echo Installation copy failed.
  pause
  exit /b 1
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$shell = New-Object -ComObject WScript.Shell; $link = $shell.CreateShortcut($env:APPDATA + '\Microsoft\Windows\Start Menu\Programs\UnitFlow360.lnk'); $link.TargetPath = $env:LOCALAPPDATA + '\Programs\UnitFlow360\UnitFlow360.App.exe'; $link.WorkingDirectory = $env:LOCALAPPDATA + '\Programs\UnitFlow360'; $link.Save()"
if %ERRORLEVEL% NEQ 0 (
  echo Application files were copied, but the Start Menu shortcut could not be created.
  echo You can start UnitFlow360.App.exe from: %TARGET%
  pause
  exit /b 0
)

echo.
echo UnitFlow360 installed for the current Windows user.
echo Application: %TARGET%
echo Business data and backups remain in: %LOCALAPPDATA%\UnitFlow360
echo.
pause
