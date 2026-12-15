@echo off
setlocal
set "root=%~dp0"
if not exist "%root%UniPass.slnx" set "root=%USERPROFILE%\Desktop\unipass\"
pwsh.exe -NoProfile -File "%root%Stop-UniPass.ps1"
if errorlevel 1 pause
