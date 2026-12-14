@echo off
setlocal
set "TARGET=%LOCALAPPDATA%\Programs\UnitFlow360"
set "SHORTCUT=%APPDATA%\Microsoft\Windows\Start Menu\Programs\UnitFlow360.lnk"

echo This removes the UnitFlow360 application files and Start Menu shortcut.
echo Your database, logs and backups in %LOCALAPPDATA%\UnitFlow360 will be preserved.
choice /C YN /M "Continue with uninstall"
if errorlevel 2 exit /b 0

if exist "%TARGET%" rmdir /S /Q "%TARGET%"
if exist "%SHORTCUT%" del "%SHORTCUT%"

echo.
echo UnitFlow360 application files removed.
echo Your business data and backups were not deleted:
echo %LOCALAPPDATA%\UnitFlow360
pause
