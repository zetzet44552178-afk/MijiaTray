@echo off
cd /d "%~dp0"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /target:winexe /platform:x64 /optimize /codepage:65001 /win32manifest:app.manifest /win32icon:lamp.ico /lib:"%fx%\WPF" /r:System.Security.dll,System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /out:MijiaTray.exe Version.cs Config.cs HomeNetwork.cs Core.cs Extras.cs Caps.cs FirstGen.cs Health.cs HoldRepeat.cs Lamp.cs LanRecovery.cs LanStore.cs Mi.cs Native.cs Panel.cs RouterStatus.cs Settings.cs Wifi.cs Yeelight.cs
