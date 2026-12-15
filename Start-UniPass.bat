@echo off
setlocal
set "root=%~dp0"
if not exist "%root%UniPass.slnx" set "root=%USERPROFILE%\Desktop\unipass\"
pwsh.exe -NoProfile -File "%root%Start-UniPass.ps1" -Station -BuiltUI
if errorlevel 1 pause
