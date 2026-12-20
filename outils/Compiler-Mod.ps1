<#
.SYNOPSIS
  Compile un plugin et, avec -Installer, le copie dans la copie de travail du jeu (work\Castle Story).

.DESCRIPTION
  Logique commune des mods\<Mod>\build.bat (qui ne font plus qu'appeler ce script) :
    1. vérifie que BepInEx est installé dans work\Castle Story (avec -Installer) ;
    2. compile d'abord Smarter Bricktrons (mods\AI) si le csproj du mod déclare <CsrDependIA>true</CsrDependIA> ;
    3. compile le mod en Release (-Essai : -p:Essai=true, fonctions non publiées de Logistique) ;
    4. avec -Installer : copie CastleStoryRework.<Id>.dll dans BepInEx\plugins (et le patcher de l'IA dans
       BepInEx\patchers), retire l'ancienne DLL au nom français, rappelle le fichier de réglages.
  <Id> est le nom anglais sans espaces (table $Ident, la même que IDENT de outils\versions_mods.py).
  Le Configuration Manager (mods\ConfigManager) garde son propre build.bat.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File outils\Compiler-Mod.ps1 -Mod AI -Installer
  powershell -ExecutionPolicy Bypass -File outils\Compiler-Mod.ps1 -Mod Logistique -Installer -Essai
  powershell -ExecutionPolicy Bypass -File outils\Compiler-Mod.ps1 -Mod Meteo
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('AI', 'Logistique', 'Magique', 'Meteo', 'Perf', 'Diag', 'Agriculture', 'Ennemis', 'Rival', 'Garderobe')]
    [string]$Mod,
    [switch]$Installer,
    [switch]$Essai
)

$ErrorActionPreference = 'Stop'
$Racine = Split-Path -Parent $PSScriptRoot
$Ident = @{ AI = 'SmarterBricktrons'; Logistique = 'Logistics'; Magique = 'Arcane'; Perf = 'Performance'; Diag = 'Diagnostics';
            Meteo = 'Weather'; Agriculture = 'Farming'; Ennemis = 'Enemies'; Rival = 'Rival'; Garderobe = 'Wardrobe' }
$Jeu = Join-Path $Racine 'work\Castle Story'

function Stop-Erreur([string]$Message) {
    Write-Host "[ERREUR] $Message" -ForegroundColor Red
    exit 1
}

function Invoke-Compilation([string]$Csproj, [string[]]$Options) {
    & dotnet build $Csproj -c Release -nologo @Options
    if ($LASTEXITCODE -ne 0) { Stop-Erreur "La compilation de $(Split-Path -Leaf $Csproj) a échoué : copie le texte ci-dessus à Claude." }
}

if ($Installer -and -not (Test-Path (Join-Path $Jeu 'BepInEx\core\BepInEx.dll'))) {
    Stop-Erreur ("BepInEx n'est pas installé dans work\Castle Story. Dézippe BepInEx 5 x64 à côté de " +
                 "« Castle Story.exe », lance le jeu une fois, puis relance ce script.")
}

$Dossier = Join-Path $Racine "mods\$Mod"
$Csproj = Get-ChildItem -Path $Dossier -Filter '*.csproj' | Select-Object -First 1
if (-not $Csproj) { Stop-Erreur "Aucun csproj dans mods\$Mod." }

if ((Get-Content -Raw $Csproj.FullName) -match '<CsrDependIA>\s*true\s*</CsrDependIA>') {
    Write-Host "Compilation de Smarter Bricktrons (mods\AI), référencé par $Mod..."
    Invoke-Compilation (Join-Path $Racine 'mods\AI\CastleStoryRework.AI.csproj') @()
}

$Options = @()
if ($Essai) { $Options += '-p:Essai=true' }
Write-Host ("Compilation de $Mod ($($Ident[$Mod]))" + $(if ($Essai) { ', version d''essai' } else { '' }) + '...')
Invoke-Compilation $Csproj.FullName $Options

$Dll = Join-Path $Dossier "bin\Release\CastleStoryRework.$($Ident[$Mod]).dll"
if (-not (Test-Path $Dll)) { Stop-Erreur "DLL introuvable après compilation : $Dll" }
if (-not $Installer) {
    Write-Host "OK : $Dll"
    exit 0
}

$Plugins = Join-Path $Jeu 'BepInEx\plugins'
New-Item -ItemType Directory -Force $Plugins | Out-Null
Copy-Item -Force $Dll $Plugins
if ($Mod -eq 'AI') {
    # Patcher (réparation de BepInEx.cfg et numéro Steam), chargé par le préchargeur avant les plugins.
    $Patchers = Join-Path $Jeu 'BepInEx\patchers'
    New-Item -ItemType Directory -Force $Patchers | Out-Null
    Copy-Item -Force (Join-Path $Dossier "bin\Release\CastleStoryRework.$($Ident['AI']).Patcher.dll") $Patchers
}
# Ancien nom de la DLL (avant le renommage anglais) : BepInEx l'écarte (même GUID, version plus ancienne), on la retire.
if ($Ident[$Mod] -ne $Mod) {
    $Ancienne = Join-Path $Plugins "CastleStoryRework.$Mod.dll"
    if (Test-Path $Ancienne) { Remove-Item -Force $Ancienne }
}

Write-Host ''
Write-Host "OK : CastleStoryRework.$($Ident[$Mod]).dll installé dans work\Castle Story\BepInEx\plugins" -ForegroundColor Green
if ((Get-Content -Raw $Csproj.FullName) -match '<CsrDependIA>\s*true\s*</CsrDependIA>') {
    Write-Host 'Smarter Bricktrons doit aussi être installé : mods\AI\build.bat'
}
if ($Mod -eq 'Diag') {
    Write-Host 'Lance work\Castle Story\Castle Story.exe, puis F10 en jeu pour le panneau.'
} else {
    Write-Host ("Lance work\Castle Story\Castle Story.exe, réglages : work\Castle Story\BepInEx\config\" +
                "fr.kiwisavage.castlestoryrework.$($Mod.ToLower()).cfg")
}
