@echo off
setlocal
cd /d "%~dp0"
echo Mijia Tray - private local remote
echo Use only on trusted Wi-Fi. HTTP is not encrypted. Never forward this port.
echo Stop with Ctrl+C. Do not share the link or the QR image.
choice /C YN /M "Start the remote on this PC"
if errorlevel 2 exit /b
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop';$ip=[Net.IPAddress]::Parse((Get-Content -Raw -Encoding UTF8 MijiaTray.json | ConvertFrom-Json).Local);if($ip.ToString() -eq '10.10.1.2'){throw 'Use router mode'};& '.\Bridge\MijiaBridge.exe' serve $ip.ToString()"
pause
