@echo off
powershell.exe -STA -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -ShowAccounts
if errorlevel 1 (
    pause
    exit /b 1
)
