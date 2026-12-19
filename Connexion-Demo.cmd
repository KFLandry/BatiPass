@echo off
setlocal
title BatiPass - Connexion de demonstration
echo 1. camille - Sous-traitant
echo 2. nabil   - Sous-traitant
echo 3. ines    - Controleuse (acces refuse a la fiche)
echo 4. Voir les trois comptes et leurs mots de passe
choice /C 1234 /N /M "Choisir un profil [1, 2, 3] ou afficher les comptes [4] : "
set "choix=%errorlevel%"
if "%choix%"=="4" (
    powershell.exe -STA -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -ShowAccounts
    if errorlevel 1 (
        pause
        exit /b 1
    )
    exit /b 0
)
set "profil="
if "%choix%"=="1" set "profil=camille"
if "%choix%"=="2" set "profil=nabil"
if "%choix%"=="3" set "profil=ines"
if not defined profil exit /b 1
powershell.exe -STA -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -CopyPassword %profil%
if errorlevel 1 (
    echo Copie impossible. Consultez le mot de passe dans la fenetre des comptes.
    powershell.exe -STA -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -ShowAccounts
    pause
    exit /b 1
)
echo Tapez %profil% au clavier. Collez le mot de passe avec Ctrl+V.
choice /C ON /T 10 /D N /N /M "Afficher le mot de passe de %profil% sur cet ecran ? [O/N] "
if "%errorlevel%"=="1" powershell.exe -STA -NoProfile -File "%~dp0scripts\Start-Keycloak.ps1" -CopyPassword %profil% -ShowPassword
start "" "https://localhost:7240/connexion"
