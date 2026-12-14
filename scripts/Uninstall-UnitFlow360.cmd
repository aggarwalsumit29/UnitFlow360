@echo off
setlocal
set "TARGET=%LOCALAPPDATA%\Programs\UnitFlow360"
set "SHORTCUT=%APPDATA%\Microsoft\Windows\Start Menu\Programs\UnitFlow360.lnk"

echo This removes the UnitFlow360 application files and Start Menu shortcut.
echo Your database, logs and backups in %LOCALAPPDATA%\UnitFlow360 will be preserved.
choice /C YN /M "Continue with uninstall"
if errorlevel 2 exit /b 0

rem Schedule removal in a separate process so this script can safely run from the install folder.
start "" /min powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Start-Sleep -Seconds 2; Remove-Item -LiteralPath (Join-Path $env:LOCALAPPDATA 'Programs\UnitFlow360') -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item -LiteralPath (Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\UnitFlow360.lnk') -Force -ErrorAction SilentlyContinue"

echo.
echo UnitFlow360 uninstall has been started.
echo Your business data and backups were not deleted:
echo %LOCALAPPDATA%\UnitFlow360
exit /b 0
