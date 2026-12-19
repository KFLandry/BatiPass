@echo off
setlocal
set "shell=%ProgramFiles%\PowerShell\7\pwsh.exe"
if not exist "%shell%" set "shell=pwsh.exe"
"%shell%" -NoProfile -File "%~dp0scripts\BatiPass.ps1" start %*
if errorlevel 1 (
    echo Verifiez les messages ci-dessus. PowerShell 7.2 ou superieur est requis.
    pause
    exit /b 1
)
