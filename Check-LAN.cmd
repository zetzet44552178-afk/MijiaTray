@echo off
cd /d "%~dp0"
start "" /wait "%~dp0MijiaTray.exe" --check-lan
if errorlevel 3 goto error
if not exist LAN-status.txt goto error
start "" notepad.exe "%~dp0LAN-status.txt"
exit /b
:error
echo LAN check failed.
pause
