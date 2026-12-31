@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:RecoveryTest.exe LanRecovery.cs RecoveryTest.cs
if errorlevel 1 exit /b 1
RecoveryTest.exe
