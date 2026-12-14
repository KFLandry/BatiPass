@echo off
setlocal
title BatiPass - Connexion de demonstration
echo 1. camille - Sous-traitant
echo 2. nabil   - Sous-traitant
echo 3. ines    - Controleuse (acces refuse a la fiche)
choice /C 123 /N /M "Choisir un profil [1, 2, 3] : "
set "choix=%errorlevel%"
set "profil="
if "%choix%"=="1" set "profil=camille"
if "%choix%"=="2" set "profil=nabil"
if "%choix%"=="3" set "profil=ines"
if not defined profil exit /b 1
powershell.exe -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -CopyPassword %profil%
if errorlevel 1 (
    echo Echec de la copie. Verifiez le message ci-dessus.
    pause
    exit /b 1
)
echo Tapez %profil% au clavier. Collez le mot de passe avec Ctrl+V.
start "" "https://localhost:7240/connexion"
pause
