#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('camille','nabil','ines','admin')]
    [string] $CopyPassword,
    [switch] $ShowPassword,
    [switch] $ShowAccounts
)

$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Utiliser Compose ou Aspire hors Windows.' }
$root = Join-Path $env:LOCALAPPDATA 'BatiPass'
$accounts = Join-Path $root 'comptes.xml'
$version = '26.6.4'
$directory = Join-Path $root "keycloak-$version"
$repo = Split-Path $PSScriptRoot -Parent

. (Join-Path $PSScriptRoot 'Comptes.ps1')

if ($ShowPassword -and -not $CopyPassword) { throw 'Précisez le profil avec -CopyPassword.' }
if ($ShowAccounts -or $PSBoundParameters.ContainsKey('CopyPassword')) {
    if (-not (Test-Path -LiteralPath $accounts)) {
        throw 'Comptes locaux absents. Utilisez le compte Windows qui a démarré Keycloak avec ce script.'
    }
    $values = Import-Clixml -LiteralPath $accounts
    if ($ShowAccounts) {
        Show-BatiPassAccounts -Title 'BatiPass | Comptes de test' -Names 'camille','nabil','ines' -Values $values
        return
    }
    $credential = $values[$CopyPassword]
    if ($credential -isnot [pscredential] -or $credential.Password.Length -eq 0) {
        throw 'Impossible de lire ce compte local. Vérifiez le profil Windows et comptes.xml.'
    }
    if ($ShowPassword) {
        Add-Type -AssemblyName System.Windows.Forms
        [System.Windows.Forms.MessageBox]::Show(
            $credential.GetNetworkCredential().Password,
            "BatiPass - Mot de passe local de $CopyPassword"
        ) | Out-Null
        return
    }
    Copy-BatiPassPassword -Value ($credential.GetNetworkCredential().Password)
    $url = if ($CopyPassword -eq 'admin') { 'http://localhost:8090/admin/' } else { 'https://localhost:7240/connexion' }
    Write-Host "Mot de passe copié pour $url"
    Write-Host "Tapez $CopyPassword au clavier. Utilisez Ctrl+V dans le champ du mot de passe, puis videz le presse-papiers."
    return
}

if ($PSVersionTable.PSVersion -lt [version]'7.2') {
    throw 'Pour démarrer le serveur, utilisez PowerShell 7.2 ou ultérieur (pwsh.exe).'
}

if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains 8090) {
    throw 'Port 8090 déjà utilisé. Ne pas cumuler Keycloak local, Aspire et Compose.'
}

# Rider fournit un environnement Java récent sur les postes du cours.
$runtime = Join-Path $env:LOCALAPPDATA 'Programs/Rider/jbr'
if (Test-Path "$runtime/bin/java.exe") { $env:JAVA_HOME = $runtime }
if (-not $env:JAVA_HOME) { throw 'Configurer JAVA_HOME pour un JDK 21 ou 25.' }

New-Item -ItemType Directory -Force -Path $root | Out-Null
if (-not (Test-Path "$directory/bin/kc.bat")) {
    $archive = Join-Path $root "keycloak-$version.zip"
    $url = "https://repo.maven.apache.org/maven2/org/keycloak/keycloak-quarkus-dist/$version/keycloak-quarkus-dist-$version.zip"
    Invoke-WebRequest -Uri $url -OutFile $archive
    $expected = 'B00D79CA3AFD94BF431D2C3AFB2A5AF695DA813017C434DE7240790DE6490779'
    if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne $expected) { throw 'Archive Keycloak invalide.' }
    [IO.Compression.ZipFile]::ExtractToDirectory($archive, $root)
}

$realm = Get-Content -Raw -LiteralPath "$repo/src/AppHost/Keycloak/batipass-realm.json" | ConvertFrom-Json
if (-not (Test-Path $accounts)) {
    if (Test-Path "$directory/data/h2/keycloakdb.mv.db") {
        throw 'Données Keycloak existantes sans comptes.xml. Restaurer les identifiants locaux.'
    }
    # Export-Clixml chiffre les mots de passe via DPAPI pour cet utilisateur Windows.
    $values = @{}
    foreach ($name in @('admin','client') + $realm.users.username) {
        $password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(20))
        $values[$name] = [pscredential]::new($name, (ConvertTo-SecureString $password -AsPlainText -Force))
    }
    $values | Export-Clixml -LiteralPath $accounts
}
$values = Import-Clixml -LiteralPath $accounts

# Le fichier importé ne contient que des références aux variables du processus.
$client = $realm.clients | Where-Object clientId -EQ 'batipass-web'
$client | Add-Member secret '${BATIPASS_WEB_SECRET}'
$env:BATIPASS_WEB_SECRET = $values.client.GetNetworkCredential().Password
$env:KC_BOOTSTRAP_ADMIN_USERNAME = 'admin'
$env:KC_BOOTSTRAP_ADMIN_PASSWORD = $values.admin.GetNetworkCredential().Password
foreach ($user in $realm.users) {
    $key = 'BATIPASS_' + $user.username.ToUpperInvariant()
    [Environment]::SetEnvironmentVariable($key, $values[$user.username].GetNetworkCredential().Password)
    $user.requiredActions = @()
    $user | Add-Member credentials @(@{ type = 'password'; temporary = $false; value = '${' + $key + '}' })
}
$import = New-Item -ItemType Directory -Force -Path "$directory/data/import"
$realm | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath "$import/batipass-realm.json" -Encoding utf8

@{ 'Authentication:LocalClientSecret' = $env:BATIPASS_WEB_SECRET } | ConvertTo-Json |
    dotnet user-secrets set --project "$repo/src/Web" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Impossible de configurer les secrets .NET du Web.' }
Write-Host 'Keycloak local · http://localhost:8090 · Ctrl+C pour arrêter'
& "$directory/bin/kc.bat" start-dev --http-host=127.0.0.1 --http-port=8090 --import-realm
exit $LASTEXITCODE
