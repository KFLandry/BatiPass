#Requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('start', 'stop')]
    [string] $Action = 'start',
    [switch] $NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/AppHost/BatiPass.AppHost.csproj'
$target = @('--non-interactive', '--apphost', $project)
$site = 'https://localhost:7240/'

function Test-DockerReady {
    docker version --format '{{.Server.Version}}' *> $null
    return $LASTEXITCODE -eq 0
}

function Start-BatiPassDocker {
    if (Test-DockerReady) { return }

    $rancher = Join-Path $env:ProgramFiles 'Rancher Desktop\Rancher Desktop.exe'
    if (!(Test-Path -LiteralPath $rancher)) {
        throw 'Démarrez votre moteur Docker Linux puis relancez BatiPass.'
    }
    Write-Host 'Démarrage de Rancher Desktop sur WSL 2...'
    if (!(Get-Process -Name 'Rancher Desktop' -ErrorAction SilentlyContinue)) {
        Start-Process -FilePath $rancher -WindowStyle Hidden
    }
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 3
        if (Test-DockerReady) { return }
    } while ((Get-Date) -lt $deadline)
    throw 'Docker reste inaccessible. Vérifiez le moteur Moby dans Rancher Desktop et l’’état de WSL 2.'
}

Push-Location -LiteralPath $root
try {
    $sdk = Join-Path $env:USERPROFILE '.dotnet'
    if (Test-Path -Path "$sdk\sdk\10.0.4*") {
        $env:DOTNET_ROOT = $sdk
        $env:DOTNET_ROOT_X64 = $sdk
        $env:PATH = "$sdk;$env:PATH"
    }
    foreach ($tool in 'dotnet', 'aspire', 'docker') {
        if (!(Get-Command $tool -ErrorAction SilentlyContinue)) {
            throw "Commande manquante ($tool). Consultez le démarrage local dans README.md."
        }
    }

    $hostsJson = aspire ps --non-interactive --format Json
    if ($LASTEXITCODE -ne 0) { throw 'Impossible de vérifier les applications Aspire.' }
    $running = $hostsJson | ConvertFrom-Json | Where-Object { $_.appHostPath -eq $project }
    if ($Action -eq 'stop') {
        if (!$running) {
            Write-Host 'BatiPass est déjà arrêté.'
            return
        }
        aspire stop @target
        if ($LASTEXITCODE -ne 0) { throw 'Échec de l’’arrêt de BatiPass.' }
        Write-Host 'BatiPass arrêté. Les volumes PostgreSQL et Keycloak sont conservés.'
        return
    }

    Start-BatiPassDocker
    if (!$running) {
        $ports = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
        $busy = 8090, 5376, 7379, 5062, 7240 | Where-Object { $_ -in $ports }
        if ($busy) {
            throw "Ports occupés ($busy). Vérifiez les lancements manuels ou Compose avant de relancer BatiPass."
        }
        Write-Host 'Démarrage de BatiPass avec Aspire...'
        aspire start @target
        if ($LASTEXITCODE -ne 0) { throw 'Échec du démarrage Aspire.' }
    }
    else {
        Write-Host 'BatiPass est déjà lancé. Vérification des services...'
        $state = aspire describe @target --format Json | ConvertFrom-Json
        if ($LASTEXITCODE -ne 0) { throw 'Impossible de consulter les ressources Aspire.' }
        foreach ($name in 'postgres', 'keycloak', 'apiservice', 'web') {
            $resource = $state.resources | Where-Object displayName -eq $name
            if ($resource.state -in 'Stopped', 'Exited', 'Finished', 'FailedToStart') {
                aspire resource $name start @target
                if ($LASTEXITCODE -ne 0) { throw "Échec de la reprise du service $name." }
            }
        }
    }

    foreach ($name in 'postgres', 'keycloak', 'apiservice', 'web') {
        $debut = Get-Date
        aspire wait $name @target --timeout 300
        if ($LASTEXITCODE -eq 0) { continue }

        # Aspire peut signaler un premier échec avant que Docker termine la création du conteneur.
        $reste = 300 - [int]((Get-Date) - $debut).TotalSeconds
        if ($reste -gt 10) {
            Write-Host "Nouvelle vérification de $name dans 10 secondes..."
            Start-Sleep -Seconds 10
            aspire wait $name @target --timeout ($reste - 10)
        }
        if ($LASTEXITCODE -ne 0) { throw "Service indisponible. Diagnostic avec aspire logs $name" }
    }
    foreach ($url in $site, 'https://localhost:7379/api/public/regles', 'https://localhost:8090/realms/batipass/.well-known/openid-configuration') {
        Invoke-WebRequest -Uri $url -TimeoutSec 20 | Out-Null
    }
    Write-Host "BatiPass est prêt sur $site"
    if (!$NoBrowser) { Start-Process -FilePath $site }
}
finally {
    Pop-Location
}
