@echo off
powershell.exe -STA -NoProfile -File "%~dp0scripts\Acces-Docker.ps1"
if errorlevel 1 (
    pause
    exit /b 1
)
