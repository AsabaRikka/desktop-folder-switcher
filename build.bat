@echo off
setlocal
powershell.exe -NoLogo -NoProfile -NoExit -ExecutionPolicy Bypass -File "%~dp0scripts\build.ps1" -PauseOnExit
endlocal
