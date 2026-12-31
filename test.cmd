@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:RepeatTest.exe HoldRepeat.cs RepeatTest.cs
if errorlevel 1 exit /b 1
RepeatTest.exe
if errorlevel 1 exit /b 1
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /target:exe /platform:x64 /main:LinkTest /codepage:65001 /lib:"%fx%\WPF" /r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /out:LinkTest.exe Core.cs Config.cs HomeNetwork.cs Extras.cs FirstGen.cs Panel.cs Health.cs Caps.cs HoldRepeat.cs Settings.cs Native.cs LinkTest.cs
if errorlevel 1 exit /b 1
LinkTest.exe
