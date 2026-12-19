#Requires -Version 5.1
[CmdletBinding()]
param([switch] $PourCompose)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/AppHost/BatiPass.AppHost.csproj'
$id = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.UserSecretsId
$file = Join-Path $env:APPDATA "Microsoft\UserSecrets\$id\secrets.json"
if (!(Test-Path -LiteralPath $file)) {
    throw 'Paramètres Aspire absents. Utilisez le profil Windows ayant lancé BatiPass.'
}

try {
    $settings = Get-Content -LiteralPath $file -Encoding UTF8 -Raw | ConvertFrom-Json
}
catch {
    throw 'Impossible de lire les paramètres locaux de BatiPass.'
}
$postgres = $settings.'Parameters:postgres-password'
$keycloak = $settings.'Parameters:keycloak-password'
if ([string]::IsNullOrWhiteSpace($postgres) -or [string]::IsNullOrWhiteSpace($keycloak)) {
    throw 'Paramètres PostgreSQL ou Keycloak manquants dans les secrets utilisateur de la configuration AppHost.'
}

if ($PourCompose) {
    $env:POSTGRES_PASSWORD = $postgres
    $env:KC_BOOTSTRAP_ADMIN_PASSWORD = $keycloak
    Write-Host 'POSTGRES_PASSWORD et KC_BOOTSTRAP_ADMIN_PASSWORD chargés pour ce terminal.'
    return
}

. (Join-Path $PSScriptRoot 'Comptes.ps1')
$accounts = @{
    postgres = [pscredential]::new('postgres', (ConvertTo-SecureString $postgres -AsPlainText -Force))
    admin = [pscredential]::new('admin', (ConvertTo-SecureString $keycloak -AsPlainText -Force))
}
Show-BatiPassAccounts -Title 'BatiPass | PostgreSQL (postgres) et Keycloak (admin) | Aspire' -Names 'postgres','admin' -Values $accounts
