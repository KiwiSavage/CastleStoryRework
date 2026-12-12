# Castle Story Rework - installation en un clic.
# Crée un dossier de jeu prêt à jouer à partir de TA copie Steam de Castle Story (v1.8.8), sans jamais la modifier :
#   1. copie du jeu Steam vers le dossier de destination
#   2. BepInEx (repris d'une installation existante ou d'un zip BepInEx 5 x64)
#   3. compilation et installation des plugins (IA, Perf, Diag) et du menu de réglages (F1)
#   4. application des patchs (patches\Appliquer-Patchs.ps1)
# Prérequis : SDK .NET 8 (winget install Microsoft.DotNet.SDK.8), Castle Story installé via Steam.
#
# Exemples :
#   powershell -ExecutionPolicy Bypass -File Installer.ps1
#   powershell -ExecutionPolicy Bypass -File Installer.ps1 -Dest "D:\Jeux\CastleStoryRework" -BepInExZip "C:\Users\moi\Downloads\BepInEx_win_x64_5.4.23.3.zip"
param(
    [string]$Source = "",
    [string]$Dest = "",
    [string]$BepInExDir = "",
    [string]$BepInExZip = "",
    [switch]$SansDiag,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
$Repo = $PSScriptRoot

function Etape($t) { Write-Host ""; Write-Host "=== $t ===" -ForegroundColor Cyan }

# --- Dossier Steam du jeu ----------------------------------------------------------------------
if (-not $Source) {
    $candidats = @()
    try {
        $steam = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath
        if ($steam) {
            $candidats += (Join-Path $steam 'steamapps\common\Castle Story')
            $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
            if (Test-Path $vdf) {
                foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                    $candidats += (Join-Path ($m.Groups[1].Value -replace '\\\\', '\') 'steamapps\common\Castle Story')
                }
            }
        }
    } catch { }
    $candidats += 'E:\steam\steamapps\common\Castle Story', 'C:\Program Files (x86)\Steam\steamapps\common\Castle Story'
    foreach ($c in $candidats) { if (Test-Path (Join-Path $c 'Castle Story.exe')) { $Source = $c; break } }
}
if (-not $Source -or -not (Test-Path (Join-Path $Source 'Castle Story.exe'))) {
    throw "Castle Story introuvable. Indique son dossier : -Source `"...\steamapps\common\Castle Story`""
}
if (-not $Dest) { $Dest = Join-Path (Split-Path $Repo -Parent) 'CastleStoryRework-jeu' }
$Dest = [System.IO.Path]::GetFullPath($Dest)
if ($Dest -match '\\steamapps\\common\\') { throw "Refus : la destination ne doit pas être dans le dossier Steam." }
Write-Host "Jeu Steam   : $Source"
Write-Host "Destination : $Dest"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "SDK .NET introuvable. Installe-le : winget install Microsoft.DotNet.SDK.8"
}

# --- 1. Copie du jeu ---------------------------------------------------------------------------
Etape "1/4 Copie du jeu"
if ((Test-Path $Dest) -and (Get-ChildItem $Dest -Force | Select-Object -First 1)) {
    if (-not $Force) { throw "Le dossier $Dest existe déjà et n'est pas vide. Relance avec -Force pour le mettre à jour." }
    Write-Host "Dossier existant : mise à jour (les sauvegardes et réglages déjà présents sont conservés)."
}
robocopy "$Source" "$Dest" /E /NFL /NDL /NJH /NJS /NP /XO | Out-Null
if ($LASTEXITCODE -ge 8) { throw "La copie a échoué (robocopy code $LASTEXITCODE)." }
Write-Host "OK"

# --- 2. BepInEx --------------------------------------------------------------------------------
Etape "2/4 BepInEx"
if (Test-Path (Join-Path $Dest 'BepInEx\core\BepInEx.dll')) {
    Write-Host "Déjà présent."
} else {
    if (-not $BepInExDir -and -not $BepInExZip) {
        $work = Join-Path (Split-Path $Repo -Parent) 'work\Castle Story'
        if (Test-Path (Join-Path $work 'BepInEx\core\BepInEx.dll')) { $BepInExDir = $work }
    }
    if ($BepInExZip) {
        Expand-Archive -LiteralPath $BepInExZip -DestinationPath $Dest -Force
    } elseif ($BepInExDir) {
        foreach ($f in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version') {
            $p = Join-Path $BepInExDir $f
            if (Test-Path $p) { Copy-Item $p $Dest -Force }
        }
        foreach ($d in 'core', 'patchers') {
            $p = Join-Path $BepInExDir "BepInEx\$d"
            if (Test-Path $p) { robocopy "$p" (Join-Path $Dest "BepInEx\$d") /E /NFL /NDL /NJH /NJS /NP | Out-Null }
        }
    } else {
        throw "BepInEx manquant. Télécharge BepInEx 5 x64 (github.com/BepInEx/BepInEx/releases, fichier BepInEx_win_x64_5.4.x.zip) et relance avec -BepInExZip `"chemin\du\zip`"."
    }
    if (-not (Test-Path (Join-Path $Dest 'BepInEx\core\BepInEx.dll'))) { throw "Installation de BepInEx incomplète." }
    Write-Host "OK"
}
New-Item -ItemType Directory -Force -Path (Join-Path $Dest 'BepInEx\plugins') | Out-Null

# --- 3. Plugins --------------------------------------------------------------------------------
Etape "3/4 Compilation des plugins"
$gameDirProp = "-p:GameDir=$Dest\"
$mods = @('AI', 'Perf')
if (-not $SansDiag) { $mods += 'Diag' }
foreach ($m in $mods) {
    $proj = Get-ChildItem (Join-Path $Repo "mods\$m") -Filter *.csproj | Select-Object -First 1
    Write-Host "- $m"
    & dotnet build $proj.FullName -c Release -nologo -v q $gameDirProp
    if ($LASTEXITCODE -ne 0) { throw "La compilation de $m a échoué." }
    $dll = Get-ChildItem (Join-Path $Repo "mods\$m\bin\Release") -Filter "CastleStoryRework.*.dll" | Select-Object -First 1
    Copy-Item $dll.FullName (Join-Path $Dest 'BepInEx\plugins') -Force
}
Write-Host "- Menu de réglages (F1)"
$cm = Join-Path $Repo 'mods\ConfigManager\src\ConfigurationManager\ConfigurationManager.csproj'
& dotnet build $cm -c Release -nologo -v q "-p:SolutionDir=$(Join-Path $Repo 'mods\ConfigManager\src')\"
if ($LASTEXITCODE -ne 0) { throw "La compilation du menu de réglages a échoué." }
$cmOut = Join-Path $Dest 'BepInEx\plugins\ConfigurationManager'
New-Item -ItemType Directory -Force -Path $cmOut | Out-Null
Copy-Item (Join-Path $Repo 'mods\ConfigManager\src\bin\BepInEx5\ConfigurationManager.dll') $cmOut -Force
Write-Host "OK"

# --- 4. Patchs ---------------------------------------------------------------------------------
Etape "4/4 Patchs"
& (Join-Path $Repo 'patches\Appliquer-Patchs.ps1') -GameDir $Dest

Write-Host ""
Write-Host "Installation terminée." -ForegroundColor Green
Write-Host "Steam ouvert, lance : $Dest\Castle Story.exe   (F1 en jeu : réglages)"
