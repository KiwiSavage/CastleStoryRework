# Castle Story Rework - prépare un paquet de mise à jour à donner à un autre joueur (ex. pour jouer à deux).
# Le paquet contient tout ce qui diffère du jeu d'origine : BepInEx + plugins + réglages, la DLL patchée,
# les fichiers Lua modifiés. Il se décompresse directement dans le dossier « Castle Story » de l'autre PC.
# Usage : double-clic sur Exporter-MAJ.bat (ou powershell -ExecutionPolicy Bypass -File Exporter-MAJ.ps1)
param(
    [string]$Work = (Join-Path $PSScriptRoot 'work\Castle Story'),
    [string]$Original = (Join-Path $PSScriptRoot 'original\Castle Story'),
    [string]$OutDir = (Join-Path $PSScriptRoot 'partage')
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath (Join-Path $Work 'Castle Story.exe'))) { throw "Copie de travail introuvable : $Work" }
if (-not (Test-Path -LiteralPath (Join-Path $Original 'Castle Story.exe'))) { throw "Copie d'origine introuvable : $Original" }

$stamp = Get-Date -Format 'yyyy-MM-dd_HH-mm'
$stage = Join-Path $env:TEMP "csr-maj-$stamp"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage | Out-Null

function Put($rel) {
    $src = Join-Path $Work $rel
    $dst = Join-Path $stage $rel
    New-Item -ItemType Directory -Path (Split-Path $dst) -Force | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
}
function Rel($full) { $full.Substring($Work.Length).TrimStart('\') }

# 1. chargeur de mods (BepInEx) et lanceur
foreach ($f in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'steam_appid.txt') {
    if (Test-Path -LiteralPath (Join-Path $Work $f)) { Put $f }
}
Get-ChildItem -LiteralPath (Join-Path $Work 'BepInEx') -Recurse -File -Force |
    Where-Object { $_.FullName -notmatch '\\BepInEx\\cache\\' -and $_.Name -notmatch '^LogOutput.*\.log$' } |
    ForEach-Object { Put (Rel $_.FullName) }

# 2. fichiers du jeu modifiés (comparés à la copie d'origine)
$changed = 0
foreach ($dir in 'Castle Story_Data\Managed', 'Info\Lua', 'Info\Languages', 'Info\Livre', 'Info\Blueprints') {
    if (-not (Test-Path -LiteralPath (Join-Path $Work $dir))) { continue }
    Get-ChildItem -LiteralPath (Join-Path $Work $dir) -Recurse -File |
        Where-Object { $_.Extension -ne '.orig' } |
        ForEach-Object {
            $r = Rel $_.FullName
            $o = Join-Path $Original $r
            if (-not (Test-Path -LiteralPath $o) -or
                (Get-FileHash -LiteralPath $_.FullName).Hash -ne (Get-FileHash -LiteralPath $o).Hash) {
                Put $r; $changed++
            }
        }
}

# 3. notice
$lisez = @"
Castle Story Rework - mise a jour du $stamp

INSTALLATION (a refaire a chaque nouvelle mise a jour) :
1. Ferme le jeu.
2. Clic droit sur ce .zip > Extraire tout... > choisis ton dossier "Castle Story"
   (celui qui contient "Castle Story.exe"), puis accepte de remplacer les fichiers.
3. Lance Steam, puis "Castle Story.exe".

Premiere fois : utilise une COPIE du jeu (pas le dossier Steam) : copie le dossier
"Castle Story" de Steam ailleurs (ex. D:\Castle Story), puis extrais ce .zip dedans.

Pour jouer ensemble, les deux PC doivent avoir la meme mise a jour.
"@
[System.IO.File]::WriteAllText((Join-Path $stage 'LISEZMOI-MAJ.txt'), $lisez, [System.Text.Encoding]::UTF8)

New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
$zip = Join-Path $OutDir "CastleStory-MAJ-$stamp.zip"
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
Remove-Item $stage -Recurse -Force
$size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host ""
Write-Host "Paquet cree : $zip ($size Mo, $changed fichier(s) du jeu modifie(s))" -ForegroundColor Green
Write-Host "Envoie-le (cle USB, Discord, Drive...) : il suffit de l'extraire dans le dossier Castle Story de l'autre PC."
Start-Process explorer.exe "/select,`"$zip`""
