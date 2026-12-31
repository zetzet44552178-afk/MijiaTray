@echo off
setlocal
cd /d "%~dp0"
for %%S in (build.cmd wizard.cmd test.cmd test-lan.cmd test-recovery.cmd) do (
    call %%S
    if errorlevel 1 exit /b 1
)
echo All checks passed.
