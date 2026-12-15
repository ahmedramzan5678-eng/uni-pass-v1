@echo off
setlocal
echo Use only a trusted private Wi-Fi network. Press Enter at the first prompt for emulator mode.
pwsh.exe -NoProfile -File "%~dp0Connect-UniPass.ps1"
if errorlevel 1 pause
