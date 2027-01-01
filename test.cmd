@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:RepeatTest.exe HoldRepeat.cs RepeatTest.cs
if errorlevel 1 exit /b 1
RepeatTest.exe
if errorlevel 1 exit /b 1
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /target:exe /platform:x64 /main:LinkTest /codepage:65001 /lib:"%fx%\WPF" /r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll /r:"%windir%\System32\WinMetadata\Windows.Media.winmd" /r:"%windir%\System32\WinMetadata\Windows.Foundation.winmd" /r:System.Runtime.WindowsRuntime.dll,System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll,System.Collections.dll,System.Threading.Tasks.dll /out:LinkTest.exe Pipe.cs Field.cs Controls.cs Plus.cs Locale.cs Session.cs Input.cs Dial.cs Activity.cs Daily.cs Core.cs Config.cs HomeNetwork.cs Extras.cs FirstGen.cs Panel.cs Health.cs Caps.cs HoldRepeat.cs Settings.cs Native.cs LinkTest.cs
if errorlevel 1 exit /b 1
LinkTest.exe
