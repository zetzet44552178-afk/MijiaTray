@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:OfflineTests /platform:x64 /optimize /codepage:65001 /win32manifest:app.manifest /win32icon:lamp.ico /r:System.Security.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /out:OfflineTests.exe OfflineTests.cs Wizard.cs Wifi.cs Config.cs HomeNetwork.cs Mi.cs Lamp.cs LanStore.cs Yeelight.cs LanRecovery.cs RouterStatus.cs

if errorlevel 1 exit /b 1
OfflineTests.exe
