@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize /codepage:65001 /win32manifest:app.manifest /win32icon:lamp.ico /r:System.Security.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /out:RouterSetup.exe Version.cs Wizard.cs Wifi.cs Config.cs HomeNetwork.cs Mi.cs Lamp.cs LanStore.cs Yeelight.cs LanRecovery.cs RouterStatus.cs
if errorlevel 1 exit /b 1
rem The wizard selects paired-device recovery by executable name.
copy /b /y RouterSetup.exe RestoreLamp.exe >nul || exit /b 1
