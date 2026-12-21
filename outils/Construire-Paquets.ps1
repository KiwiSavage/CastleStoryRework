<#
.SYNOPSIS
  Construit les paquets de publication des mods (Thunderstore, GitHub Releases, Nexus Mods) dans dist\.

.DESCRIPTION
  Pour chaque mod demandé :
    1. compile le plugin en Release (sauf -SansCompiler) ;
    2. lit la version dans Plugin.cs (constante Version) : c'est la seule source de vérité ;
    3. vérifie le dossier mods\<Mod>\publication : même version dans manifest.json et en tête du CHANGELOG.md,
       nom et description conformes à Thunderstore, icon.png en 256x256, aucun fichier inattendu ;
    4. produit dans dist\ :
         CastleStoryRework_<Id>-<v>-thunderstore.zip  (manifest, README, CHANGELOG, icon à la racine, DLL dans plugins\)
         CastleStoryRework_<Id>-<v>-manuel.zip        (BepInEx\plugins\CastleStoryRework.<Id>\… à extraire dans le jeu)
       <Id> est le nom anglais du mod sans espaces (table $Ident, la même que IDENT de outils\versions_mods.py) :
       le dossier mods\<Mod> et le paramètre -Mod gardent le nom français (AI, Logistique…).
         <Mod>\nexus-description.txt                   (README converti en BBCode pour la page Nexus)
         <Mod>\notes-de-version.md                     (entrée du CHANGELOG, pour la release GitHub)
         SHA256SUMS.txt                                (empreintes de tous les zips de dist\)
  Ne publie rien : la mise en ligne se fait à la main ou par le workflow GitHub (voir docs\PUBLICATION.md).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod AI -SansCompiler
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod Logistique,Magique

  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod Pack -SansCompiler

  -Mod Pack (jamais construit par défaut) : Complete Pack, décrit par mods\Pack\composition.json.
         CastleStoryRework_CompletePack-<v>-thunderstore.zip  (manifest, README, CHANGELOG, icon : aucune DLL)
         CastleStoryRework_CompletePack-<v>-tout-en-un.zip    (à extraire dans le jeu : BepInEx 5 pris dans la copie
             locale du jeu (winhttp.dll, doorstop_config.ini, BepInEx\core seulement), DLL des mods publiés de la
             composition, ConfigurationManager et ses traductions, licences de mods\Pack\licences)
         Pack\nexus-description.txt, Pack\notes-de-version.md
  -Mod ConfigManager : menu F1 (copie LGPL de BepInEx.ConfigurationManager, noms français intégrés), version lue
  dans mods\ConfigManager\publication\manifest.json (pas de Plugin.cs) :
         CastleStoryRework_ConfigurationManager-<v>-thunderstore.zip  (DLL dans plugins\, LICENSE.txt)
         CastleStoryRework_ConfigurationManager-<v>-manuel.zip        (BepInEx\plugins\ConfigurationManager\…)
  Smarter Bricktrons livre aussi son patcher CastleStoryRework.SmarterBricktrons.Patcher.dll (patchers\ dans le zip
  Thunderstore, BepInEx\patchers\CastleStoryRework.SmarterBricktrons\ dans les zips manuel et tout-en-un).
  Diag n'est jamais dans le pack. Aucun fichier du jeu : chaque entrée est vérifiée (liste blanche, absence du même
  chemin et de la même empreinte SHA-256 dans original\Castle Story). Le zip tout-en-un est écrit sous un nom
  temporaire et ne prend son nom (et sa place dans SHA256SUMS) qu'une fois ce contrôle réussi. Sans original\, c'est
  une erreur, sauf avec -SansOriginal (contrôle par empreinte sauté). Une erreur dans un mod de la composition
  construit dans la même commande (-Mod AI,Pack) bloque le pack.

  Logistique, Magique, Agriculture, Ennemis, Rival et Garderobe dépendent du plugin IA : leur compilation compile d'abord l'IA (référence à sa DLL), et leur
  manifest doit dépendre de KiwiSavage-CastleStoryRework_SmarterBricktrons-<version de l'IA dans Plugin.cs>.
#>
param(
    [ValidateSet('AI', 'Perf', 'Diag', 'Logistique', 'Magique', 'Meteo', 'Agriculture', 'Ennemis', 'Rival', 'Garderobe', 'ConfigManager', 'Pack')]
    [string[]] $Mod = @('AI', 'Perf', 'Diag', 'Logistique', 'Magique', 'Meteo', 'Agriculture', 'Ennemis', 'Rival', 'Garderobe', 'ConfigManager'),
    [switch] $SansCompiler,
    [switch] $SansOriginal,   # -Mod Pack : accepter l'absence de original\Castle Story (contrôle contre le jeu sauté)
    [string] $GameDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$Racine = Split-Path -Parent $PSScriptRoot
$Dist = Join-Path $Racine 'dist'
$Utf8 = New-Object System.Text.UTF8Encoding($false)
$Erreurs = New-Object System.Collections.Generic.List[string]

# Mods en erreur pendant cette commande : un mod de la composition en erreur bloque le pack.
$ModsEnErreur = @{}
$ModCourant = $null
function Ajouter-Erreur([string] $m) {
    $Erreurs.Add($m); Write-Host "  ERREUR : $m" -ForegroundColor Red
    if ($script:ModCourant) { $ModsEnErreur[$script:ModCourant] = $true }
}

function Lire-Texte([string] $p) { [System.IO.File]::ReadAllText($p, [System.Text.Encoding]::UTF8) }

function Taille-Png([string] $p) {
    $o = [System.IO.File]::ReadAllBytes($p)
    if ($o.Length -lt 24 -or $o[1] -ne 0x50 -or $o[2] -ne 0x4E -or $o[3] -ne 0x47) { return $null }
    $l = ([int]$o[16] * 16777216) + ([int]$o[17] * 65536) + ([int]$o[18] * 256) + [int]$o[19]
    $h = ([int]$o[20] * 16777216) + ([int]$o[21] * 65536) + ([int]$o[22] * 256) + [int]$o[23]
    return @($l, $h)
}

# Zip avec des séparateurs « / » (Compress-Archive de PowerShell 5.1 écrit des « \ », refusés par certains outils).
function Ecrire-Zip([string] $destination, [object[]] $entrees) {
    if (Test-Path $destination) { Remove-Item $destination -Force }
    $flux = [System.IO.File]::Open($destination, [System.IO.FileMode]::CreateNew)
    try {
        $zip = New-Object System.IO.Compression.ZipArchive($flux, [System.IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($e in $entrees) {
                $entree = $zip.CreateEntry($e.Nom, [System.IO.Compression.CompressionLevel]::Optimal)
                $entree.LastWriteTime = (Get-Item $e.Source).LastWriteTime
                $s = $entree.Open()
                try { $octets = [System.IO.File]::ReadAllBytes($e.Source); $s.Write($octets, 0, $octets.Length) }
                finally { $s.Dispose() }
            }
        } finally { $zip.Dispose() }
    } finally { $flux.Dispose() }
}

# Entrée du CHANGELOG pour une version : de « ## <v> » jusqu'au titre « ## » suivant.
function Entree-Changelog([string] $texte, [string] $version) {
    $lignes = $texte -split "`r?`n"
    $sortie = New-Object System.Collections.Generic.List[string]
    $dedans = $false
    foreach ($l in $lignes) {
        if ($l -match '^##\s+(\S+)') {
            if ($dedans) { break }
            if ($Matches[1] -eq $version) { $dedans = $true }
        }
        if ($dedans) { $sortie.Add($l) }
    }
    return ($sortie -join "`r`n").Trim()
}

# Conversion Markdown -> BBCode Nexus (titres, gras, italique, code, liens, listes, tableaux simples).
# Nombre d'images gardées sur la page Nexus (le README Thunderstore les garde toutes) ; absent = toutes.
# Magique : seulement le portail (choix de l'utilisateur du 19/12/2026).
$ImagesNexus = @{ Magique = 1 }

# Pages Nexus des mods (castlestory/mods/<n>). Les README de publication lient les pages Thunderstore, pour que le
# joueur Thunderstore reste sur Thunderstore ; la description Nexus remplace ces liens par la page Nexus du même mod
# (décision de l'utilisateur du 19/12/2026). Un mod absent d'ici garde son lien Thunderstore (avertissement).
# Clé : nom du paquet sans « CastleStoryRework_ » (nom anglais depuis le renommage).
$PagesNexus = @{ SmarterBricktrons = 5; Logistics = 6; Arcane = 7; Performance = 8; Diagnostics = 9; Weather = 10; CompletePack = 11; Wardrobe = 12 }

# Prépare le Markdown pour Nexus : le BBCode affiche chaque retour à la ligne, donc les lignes d'un même paragraphe (ou
# d'une même puce) sont recollées ; les tableaux de texte deviennent des listes « **1re cellule** — Colonne : valeur ».
# Un tableau qui contient des images (Complete Pack) est laissé tel quel.
function Recoller-Lignes([string] $md) {
    $lignes = $md -split "`r?`n"
    $sortie = New-Object System.Collections.Generic.List[string]
    $dansCode = $false
    $joindre = $false     # la ligne précédente accepte une suite
    $citation = $false    # la ligne précédente est une citation « > »
    $deuxPoints = ': '; $pointVirgule = '; '
    for ($n = 0; $n -lt $lignes.Count; $n++) {
        $l = $lignes[$n]
        if ($l -match '^\s*```') { $dansCode = -not $dansCode; $sortie.Add($l); $joindre = $false; continue }
        if ($dansCode) { $sortie.Add($l); continue }
        if ($l -match '^#+\s+Français\s*$') { $deuxPoints = ' : '; $pointVirgule = ' ; ' }

        if ($l -match '^\s*\|.*\|\s*$') {
            $table = @()
            while ($n -lt $lignes.Count -and $lignes[$n] -match '^\s*\|.*\|\s*$') { $table += $lignes[$n]; $n++ }
            $n--
            $joindre = $false
            if ($table.Count -lt 3 -or ($table -join '') -match '!\[') { foreach ($x in $table) { $sortie.Add($x) }; continue }
            $titres = @($table[0].Trim().Trim('|') -split '\|' | ForEach-Object { $_.Trim() })
            foreach ($x in $table[2..($table.Count - 1)]) {
                $c = @(($x.Trim() -replace '^\||\|$', '') -split '\|' | ForEach-Object { $_.Trim() })
                $tete = if ($c[0] -match '^\d+$') { "$($titres[0]) $($c[0])" } else { $c[0] }
                $reste = @(for ($k = 1; $k -lt $c.Count; $k++) {
                    if ($c[$k] -ne '') { if ($titres[$k]) { $titres[$k] + $deuxPoints + $c[$k].TrimEnd('.') } else { $c[$k].TrimEnd('.') } }
                })
                $sortie.Add("- **$($tete -replace '\*\*', '')**" + $(if ($reste.Count) { ' — ' + ($reste -join $pointVirgule) }))
            }
            continue
        }

        # Citation : une seule phrase suivie, sans le « > » (le BBCode ne le connaît pas).
        $estCitation = $l -match '^\s*>'
        $suite = $estCitation -and $citation
        if ($estCitation) { $l = $l -replace '^\s*>\s?', '' }
        $citation = $estCitation

        $seule = $l -match '^\s*$|^#|^\s*---+\s*$|^\s*!\[[^\]]*\]\([^)]+\)\s*$'
        $debut = $l -match '^\s*([-*]|\d+\.)\s+' -or ($estCitation -and -not $suite)
        if ($joindre -and -not $seule -and -not $debut) { $sortie[$sortie.Count - 1] = $sortie[$sortie.Count - 1].TrimEnd() + ' ' + $l.Trim() }
        else { $sortie.Add($l) }
        $joindre = -not $seule -and $l -notmatch '(  |\\)$'
    }
    return ($sortie -join "`n")
}

function Markdown-Vers-BBCode([string] $md, [int] $imagesMax = -1) {
    $sortie = New-Object System.Collections.Generic.List[string]
    $dansListe = $false
    $dansCode = $false
    $images = 0
    $sauterVide = $false
    $grasOuvert = $false
    foreach ($l in ((Recoller-Lignes $md) -split "`r?`n")) {
        # Image seule sur sa ligne au-delà de la limite : retirée, avec la ligne vide qui la suit.
        if ($sauterVide) { $sauterVide = $false; if ($l -match '^\s*$') { continue } }
        if (-not $dansCode -and $l -match '^\s*!\[[^\]]*\]\([^)]+\)\s*$') {
            $images++
            if ($imagesMax -ge 0 -and $images -gt $imagesMax) { $sauterVide = $true; continue }
        }
        if ($l -match '^\s*```') {
            if ($dansCode) { $sortie.Add('[/code]'); $dansCode = $false } else { $sortie.Add('[code]'); $dansCode = $true }
            continue
        }
        if ($dansCode) { $sortie.Add($l); continue }

        $estPuce = $l -match '^\s*[-*]\s+(.*)$'
        if ($estPuce -and -not $dansListe) { $sortie.Add('[list]'); $dansListe = $true }
        if (-not $estPuce -and $dansListe -and $l -notmatch '^\s{2,}\S') { $sortie.Add('[/list]'); $dansListe = $false }

        $t = $l
        # Ligne de séparation de tableau : supprimée ; lignes de tableau : cellules non vides séparées par « — ».
        if ($t -match '^\s*\|?[\s:\-|]+\|[\s:\-|]*$') { continue }
        if ($t -match '^\s*\|(.*)\|\s*$') { $t = (($Matches[1] -split '\|') | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' }) -join ' — ' }

        # Image cliquable [![texte](image)](lien) avant l'image seule (tableau du Complete Pack).
        $t = [regex]::Replace($t, '\[!\[([^\]]*)\]\(([^)]+)\)\]\(([^)]+)\)', '[url=$3][img]$2[/img][/url]')
        $t = [regex]::Replace($t, '!\[([^\]]*)\]\(([^)]+)\)', '[img]$2[/img]')
        # Lien vers la page Thunderstore d'un mod -> sa page Nexus.
        $t = [regex]::Replace($t, 'https://thunderstore\.io/c/castle-story/p/KiwiSavage/CastleStoryRework_(\w+)/?', {
            param($c)
            $n = $c.Groups[1].Value
            if ($PagesNexus.ContainsKey($n)) { return "https://www.nexusmods.com/castlestory/mods/$($PagesNexus[$n])" }
            Write-Warning "description Nexus : pas de page Nexus connue pour $n, lien Thunderstore gardé"
            return $c.Value
        })
        $t = [regex]::Replace($t, '\[([^\]]+)\]\(#[^)]*\)', '$1')   # ancre interne : sans objet sur Nexus
        $t = [regex]::Replace($t, '\[([^\]]+)\]\(([^)]+)\)', '[url=$2]$1[/url]')
        # Gras : peut contenir un italique *…* (ex. « **nécessite le plugin *X*** »).
        # Un gras ouvert à la ligne précédente (« **Vider dès que » / « possible** ») se ferme au premier « ** ».
        if ($grasOuvert) {
            $i = $t.IndexOf('**')
            if ($i -ge 0) { $t = $t.Substring(0, $i) + '[/b]' + $t.Substring($i + 2); $grasOuvert = $false }
        }
        $t = [regex]::Replace($t, '\*\*((?:[^*]|\*[^*]+\*)+)\*\*', '[b]$1[/b]')
        # « ** » restant seul : gras qui continue sur la ligne suivante.
        $i = $t.IndexOf('**')
        if ($i -ge 0) { $t = $t.Substring(0, $i) + '[b]' + $t.Substring($i + 2); $grasOuvert = $true }
        $t = [regex]::Replace($t, '(?<![\w*])\*([^*\s][^*]*)\*(?![\w*])', '[i]$1[/i]')
        $t = [regex]::Replace($t, '`([^`]+)`', '[font=Courier New]$1[/font]')

        if ($t -match '^#\s+(.*)$') { $t = "[size=6][b]$($Matches[1])[/b][/size]" }
        elseif ($t -match '^##\s+(.*)$') { $t = "[size=5][b]$($Matches[1])[/b][/size]" }
        elseif ($t -match '^###+\s+(.*)$') { $t = "[size=4][b]$($Matches[1])[/b][/size]" }
        elseif ($t -match '^\s*[-*]\s+(.*)$') { $t = "[*]$($Matches[1])" }
        elseif ($t -match '^\s*---+\s*$') { $t = '[line]' }
        elseif ($t.StartsWith('[b]' + [char]0x26A0)) { $t = "[size=4][color=#e05050]$t[/color][/size]" }   # avertissement en tête (mod requis)

        $sortie.Add($t)
    }
    if ($dansListe) { $sortie.Add('[/list]') }
    if ($dansCode) { $sortie.Add('[/code]') }
    return ($sortie -join "`r`n")
}

if (-not (Test-Path $Dist)) { New-Item -ItemType Directory -Path $Dist | Out-Null }

# Mods qui dépendent du plugin IA (référence à sa DLL, dépendance Thunderstore) ; l'IA est traitée en premier.
$DependantsIA = @('Logistique', 'Magique', 'Agriculture', 'Ennemis', 'Rival', 'Garderobe')

# Dossier -> nom anglais sans espaces : paquet CastleStoryRework_<Id>, DLL CastleStoryRework.<Id>.dll (renommage de
# décembre 2026). Doit rester égal à IDENT de outils\versions_mods.py (Verifier-Depot.py compare csproj et manifests).
$Ident = @{ AI = 'SmarterBricktrons'; Logistique = 'Logistics'; Magique = 'Arcane'; Perf = 'Performance'; Diag = 'Diagnostics';
    Meteo = 'Weather'; Agriculture = 'Farming'; Ennemis = 'Enemies'; Rival = 'Rival'; Garderobe = 'Wardrobe' }
$DllIA = "CastleStoryRework.$($Ident['AI']).dll"
$PaquetIA = "CastleStoryRework_$($Ident['AI'])"
$Mod = @($Mod | Sort-Object { if ($_ -eq 'AI') { 0 } elseif ($_ -eq 'Pack') { 2 } else { 1 } })
$VersionIA = $null
if ((Lire-Texte (Join-Path $Racine 'mods\AI\Plugin.cs')) -match 'const\s+string\s+Version\s*=\s*"([^"]+)"') { $VersionIA = $Matches[1] }
$IACompilee = $false

# Compile un projet (dotnet build Release) ; renvoie $false en cas d'échec.
function Compiler-Projet([string] $projet, [string[]] $extra = @()) {
    $arguments = @('build', $projet, '-c', 'Release', '-nologo', '-v', 'q') + $extra
    if ($GameDir) {
        # Le csproj attend une barre finale ; doublée pour que PowerShell 5.1 ne la lise pas comme \" .
        $arguments += "-p:GameDir=$($GameDir.TrimEnd('\', '/'))\\"
    }
    & dotnet @arguments | Out-Host   # sortie affichée, pas renvoyée (sinon elle se mêle au booléen)
    return ($LASTEXITCODE -eq 0)
}

# Source .cs la plus récente d'un dossier (bin et obj exclus), pour repérer une DLL périmée.
# Une DLL compilée avec -p:Essai=true (contenu non testé en jeu : pont-levis, herse, rails, wagons) porte
# ce marqueur dans ses chaînes (UTF-16) : elle ne doit jamais partir dans un paquet.
function Est-VersionEssai([string] $dll) {
    $octets = [System.IO.File]::ReadAllBytes($dll)
    $motif = [System.Text.Encoding]::Unicode.GetBytes("version d'essai")
    $texte = [System.BitConverter]::ToString($octets)
    return $texte.Contains([System.BitConverter]::ToString($motif))
}

function Source-PlusRecente([string] $dossier) {
    Get-ChildItem -LiteralPath $dossier -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj|Amorce)\\' } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
}

$ModsSeuls = @($Mod | Where-Object { $_ -notin 'Pack', 'ConfigManager' })
# Patcher BepInEx de l'IA (mods\AI\Amorce) : répare BepInEx.cfg et fournit le numéro Steam (voir Amorce.cs).
$NomPatcherIA = "CastleStoryRework.$($Ident['AI']).Patcher.dll"
$DllPatcherIA = Join-Path $Racine "mods\AI\bin\Release\$NomPatcherIA"
function Verifier-PatcherIA([string] $qui) {
    if (-not (Test-Path -LiteralPath $DllPatcherIA)) { Ajouter-Erreur "$qui : $NomPatcherIA introuvable ($DllPatcherIA)"; return $false }
    $recent = Source-PlusRecente (Join-Path $Racine 'mods\AI\Amorce')
    if ($recent -and $recent.LastWriteTime -gt (Get-Item -LiteralPath $DllPatcherIA).LastWriteTime) {
        Ajouter-Erreur "$qui : $NomPatcherIA est plus ancienne que $($recent.Name) : recompiler (sans -SansCompiler)"; return $false
    }
    return $true
}
foreach ($m in $ModsSeuls) {
    $ModCourant = $m
    Write-Host "=== $m ===" -ForegroundColor Cyan
    $dossierMod = Join-Path $Racine "mods\$m"
    $pub = Join-Path $dossierMod 'publication'
    $csproj = Join-Path $dossierMod "CastleStoryRework.$m.csproj"
    $dll = Join-Path $dossierMod "bin\Release\CastleStoryRework.$($Ident[$m]).dll"
    $nbErreurs = $Erreurs.Count

    # 1. Compilation
    if (-not $SansCompiler) {
        $aCompiler = @($csproj)
        # Logistique, Magique, Agriculture, Ennemis, Rival et Garderobe référencent mods\AI\bin\Release\$DllIA : la compiler d'abord.
        if ($m -in $DependantsIA -and -not $IACompilee) { $aCompiler = @((Join-Path $Racine 'mods\AI\CastleStoryRework.AI.csproj'), $csproj) }
        $echec = $false
        foreach ($projet in $aCompiler) {
            if (-not (Compiler-Projet $projet)) { $echec = $true; break }
            if ($projet -like '*CastleStoryRework.AI.csproj') { $IACompilee = $true }
        }
        if ($echec) { Ajouter-Erreur "$m : la compilation a échoué"; continue }
    }
    if (-not (Test-Path -LiteralPath $dll)) { Ajouter-Erreur "$m : DLL introuvable ($dll)"; continue }
    # Avec -SansCompiler, la DLL pourrait dater d'avant la dernière modification du code (donc d'une autre version).
    $sources = @(Get-ChildItem -LiteralPath $dossierMod -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj|Amorce)\\' })
    $sources += @(Get-ChildItem -LiteralPath (Join-Path $Racine 'mods\Commun') -File -Filter '*.cs')
    $plusRecent = $sources | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($plusRecent -and $plusRecent.LastWriteTime -gt (Get-Item -LiteralPath $dll).LastWriteTime) {
        Ajouter-Erreur "$m : la DLL est plus ancienne que $($plusRecent.Name) : recompiler (sans -SansCompiler)"; continue
    }
    if (Est-VersionEssai $dll) { Ajouter-Erreur "$m : la DLL est une version d'essai (compilée avec -p:Essai=true) : recompiler sans -SansCompiler"; continue }

    # 2. Version (source unique : Plugin.cs)
    $plugin = Lire-Texte (Join-Path $dossierMod 'Plugin.cs')
    if ($plugin -notmatch 'const\s+string\s+Version\s*=\s*"([^"]+)"') { Ajouter-Erreur "$m : constante Version introuvable dans Plugin.cs"; continue }
    $version = $Matches[1]
    Write-Host "  Version : $version"
    if ($version -notmatch '^\d+\.\d+\.\d+$') { Ajouter-Erreur "$m : la version « $version » n'est pas au format X.Y.Z exigé par Thunderstore" }

    # 3. Vérifications du dossier publication
    foreach ($f in 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png') {
        if (-not (Test-Path (Join-Path $pub $f))) { Ajouter-Erreur "$m : publication\$f manquant" }
    }
    if ($Erreurs.Count -gt $nbErreurs) { continue }

    $inattendus = Get-ChildItem -LiteralPath $pub -Recurse -Force | Where-Object {
        $_.PSIsContainer -or $_.DirectoryName -ne (Get-Item -LiteralPath $pub).FullName -or
        $_.Name -notin 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png' }
    foreach ($f in $inattendus) { Ajouter-Erreur "$m : élément inattendu dans publication : $($f.FullName.Substring($pub.Length + 1))" }

    $manifeste = (Lire-Texte (Join-Path $pub 'manifest.json')) | ConvertFrom-Json
    if ($manifeste.version_number -ne $version) { Ajouter-Erreur "$m : manifest.json a la version $($manifeste.version_number), Plugin.cs a $version" }
    # Le workflow de publication suppose ce nom (zips et paquet Thunderstore).
    if ($manifeste.name -cne "CastleStoryRework_$($Ident[$m])") { Ajouter-Erreur "$m : nom « $($manifeste.name) » dans le manifest, attendu CastleStoryRework_$($Ident[$m])" }
    if (-not $manifeste.description) { Ajouter-Erreur "$m : description vide" }
    elseif ($manifeste.description.Length -gt 250) { Ajouter-Erreur "$m : description de $($manifeste.description.Length) caractères (250 au plus)" }
    if (-not $manifeste.website_url) { Ajouter-Erreur "$m : website_url vide" }
    if ($null -eq $manifeste.dependencies) { Ajouter-Erreur "$m : dependencies absent du manifest" }
    foreach ($dep in @($manifeste.dependencies)) {
        if ($dep -notmatch '^[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+$') { Ajouter-Erreur "$m : dépendance « $dep » mal formée (Auteur-Nom-X.Y.Z)" }
    }
    if ($m -in $DependantsIA) {
        $depIA = @($manifeste.dependencies) | Where-Object { $_ -like "*-$PaquetIA-*" }
        if (-not $depIA) { Ajouter-Erreur "$m : le manifest doit dépendre de $PaquetIA" }
        elseif ($VersionIA -and ($depIA -notlike "*-$PaquetIA-$VersionIA")) {
            Ajouter-Erreur "$m : dépendance « $depIA », alors que l'IA est en $VersionIA (Plugin.cs) : publier l'IA d'abord ou corriger le manifest"
        }
    }

    $changelog = Lire-Texte (Join-Path $pub 'CHANGELOG.md')
    if ($changelog -match '(?m)^##\s+(\S+)') {
        if ($Matches[1] -ne $version) { Ajouter-Erreur "$m : la première entrée du CHANGELOG est $($Matches[1]), attendu $version" }
    } else { Ajouter-Erreur "$m : aucune entrée « ## <version> » dans le CHANGELOG" }

    $taille = Taille-Png (Join-Path $pub 'icon.png')
    if ($null -eq $taille) { Ajouter-Erreur "$m : icon.png n'est pas un PNG" }
    elseif ($taille[0] -ne 256 -or $taille[1] -ne 256) { Ajouter-Erreur "$m : icon.png fait $($taille[0])x$($taille[1]), attendu 256x256" }

    $nomDll = Split-Path -Leaf $dll
    if ($nomDll -notlike 'CastleStoryRework.*.dll') { Ajouter-Erreur "$m : DLL inattendue $nomDll" }
    if ($m -eq 'AI') { [void](Verifier-PatcherIA $m) }

    if ($Erreurs.Count -gt $nbErreurs) { Write-Host "  Paquets non construits." -ForegroundColor Yellow; continue }

    # 4. Paquets
    $base = "$($manifeste.name)-$version"
    $zipTs = Join-Path $Dist "$base-thunderstore.zip"
    $zipManuel = Join-Path $Dist "$base-manuel.zip"

    $entreesTs = @(
        @{ Nom = 'manifest.json'; Source = (Join-Path $pub 'manifest.json') },
        @{ Nom = 'README.md'; Source = (Join-Path $pub 'README.md') },
        @{ Nom = 'CHANGELOG.md'; Source = (Join-Path $pub 'CHANGELOG.md') },
        @{ Nom = 'icon.png'; Source = (Join-Path $pub 'icon.png') },
        @{ Nom = "plugins/$nomDll"; Source = $dll }
    )
    $prefixe = "BepInEx/plugins/CastleStoryRework.$($Ident[$m])"
    $entreesManuel = @(
        @{ Nom = "$prefixe/$nomDll"; Source = $dll },
        @{ Nom = "$prefixe/README.md"; Source = (Join-Path $pub 'README.md') },
        @{ Nom = "$prefixe/CHANGELOG.md"; Source = (Join-Path $pub 'CHANGELOG.md') }
    )
    if ($m -eq 'AI') {
        # Thunderstore : patchers\ est installé dans BepInEx\patchers\<paquet>\ par les gestionnaires de mods.
        $entreesTs += @{ Nom = "patchers/$NomPatcherIA"; Source = $DllPatcherIA }
        $entreesManuel += @{ Nom = "BepInEx/patchers/CastleStoryRework.$($Ident[$m])/$NomPatcherIA"; Source = $DllPatcherIA }
    }
    Ecrire-Zip $zipTs $entreesTs
    Ecrire-Zip $zipManuel $entreesManuel

    # Contrôle final : le contenu des zips ne doit contenir que nos fichiers.
    foreach ($z in $zipTs, $zipManuel) {
        $archive = [System.IO.Compression.ZipFile]::OpenRead($z)
        try {
            foreach ($e in $archive.Entries) {
                $ext = [System.IO.Path]::GetExtension($e.Name).ToLowerInvariant()
                $ok = ($ext -in '.md', '.json', '.png') -or ($ext -eq '.dll' -and $e.Name -like 'CastleStoryRework.*.dll')
                if (-not $ok) { Ajouter-Erreur "$m : fichier interdit dans $(Split-Path -Leaf $z) : $($e.FullName)" }
            }
        } finally { $archive.Dispose() }
    }

    $dossierTextes = Join-Path $Dist $m
    if (-not (Test-Path $dossierTextes)) { New-Item -ItemType Directory -Path $dossierTextes | Out-Null }
    [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'nexus-description.txt'), (Markdown-Vers-BBCode (Lire-Texte (Join-Path $pub 'README.md')) $(if ($ImagesNexus.ContainsKey($m)) { $ImagesNexus[$m] } else { -1 })), $Utf8)
    [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'notes-de-version.md'), (Entree-Changelog $changelog $version), $Utf8)

    Write-Host "  $(Split-Path -Leaf $zipTs)"
    Write-Host "  $(Split-Path -Leaf $zipManuel)"
    Write-Host "  $m\nexus-description.txt, $m\notes-de-version.md"
}

$ModCourant = $null

# ---------------------------------------------------------------- ConfigurationManager (-Mod ConfigManager)
$VersionCM = $null
$PaquetCM = $null
$CMCompile = $false
if ($Mod -contains 'ConfigManager') {
    $ModCourant = 'ConfigManager'
    Write-Host "=== ConfigManager ===" -ForegroundColor Cyan
    $nbErreurs = $Erreurs.Count
    $compoCm = ((Lire-Texte (Join-Path $Racine 'mods\Pack\composition.json')) | ConvertFrom-Json).configmanager
    $pub = Join-Path $Racine 'mods\ConfigManager\publication'
    $srcCm = Join-Path $Racine 'mods\ConfigManager\src'
    $dllCm = Join-Path $Racine $compoCm.dll
    $licenceCm = Join-Path $srcCm 'LICENSE'
    if (-not $SansCompiler) {
        if (Compiler-Projet (Join-Path $Racine $compoCm.projet) @("-p:SolutionDir=$srcCm\\")) { $CMCompile = $true }
        else { Ajouter-Erreur "ConfigManager : la compilation a échoué" }
    }
    if (-not (Test-Path -LiteralPath $dllCm)) { Ajouter-Erreur "ConfigManager : ConfigurationManager.dll introuvable ($dllCm)" }
    else {
        $recent = Source-PlusRecente $srcCm
        if ($recent -and $recent.LastWriteTime -gt (Get-Item -LiteralPath $dllCm).LastWriteTime) {
            Ajouter-Erreur "ConfigManager : ConfigurationManager.dll est plus ancienne que $($recent.Name) : recompiler (sans -SansCompiler)"
        }
    }
    if (-not (Test-Path -LiteralPath $licenceCm)) { Ajouter-Erreur "ConfigManager : licence introuvable ($licenceCm)" }
    foreach ($f in 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png') {
        if (-not (Test-Path (Join-Path $pub $f))) { Ajouter-Erreur "ConfigManager : publication\$f manquant" }
    }
    if ($Erreurs.Count -eq $nbErreurs) {
        $inattendus = Get-ChildItem -LiteralPath $pub -Recurse -Force | Where-Object {
            $_.PSIsContainer -or $_.Name -notin 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png' }
        foreach ($f in $inattendus) { Ajouter-Erreur "ConfigManager : élément inattendu dans publication : $($f.Name)" }
        $manifeste = (Lire-Texte (Join-Path $pub 'manifest.json')) | ConvertFrom-Json
        $version = $manifeste.version_number
        $VersionCM = $version
        $PaquetCM = $manifeste.name
        Write-Host "  Version : $version"
        if ($version -notmatch '^\d+\.\d+\.\d+$') { Ajouter-Erreur "ConfigManager : la version « $version » n'est pas au format X.Y.Z" }
        if ($manifeste.name -cne $compoCm.thunderstore) { Ajouter-Erreur "ConfigManager : nom « $($manifeste.name) », attendu « $($compoCm.thunderstore) » (composition.json, configmanager.thunderstore)" }
        if (-not $manifeste.description -or $manifeste.description.Length -gt 250) { Ajouter-Erreur "ConfigManager : description vide ou de plus de 250 caractères" }
        if (-not (@($manifeste.dependencies) | Where-Object { $_ -like 'BepInEx-BepInExPack-*' })) { Ajouter-Erreur "ConfigManager : le manifest doit dépendre de BepInEx-BepInExPack" }
        $vDll = (Get-Item -LiteralPath $dllCm -ErrorAction SilentlyContinue).VersionInfo.FileVersion
        # FileVersion = <Version> de src\Directory.Build.props : la changer en même temps que le manifest.
        $vDll3 = if ($vDll) { (($vDll -split '\.') + @('0', '0', '0'))[0..2] -join '.' }
        if ($vDll -and $version -and $vDll3 -ne $version) {
            Ajouter-Erreur "ConfigManager : ConfigurationManager.dll en $vDll, manifest en $version"
        }
        $changelog = Lire-Texte (Join-Path $pub 'CHANGELOG.md')
        if ($changelog -match '(?m)^##\s+(\S+)') {
            if ($Matches[1] -ne $version) { Ajouter-Erreur "ConfigManager : la première entrée du CHANGELOG est $($Matches[1]), attendu $version" }
        } else { Ajouter-Erreur "ConfigManager : aucune entrée « ## <version> » dans le CHANGELOG" }
        $taille = Taille-Png (Join-Path $pub 'icon.png')
        if ($null -eq $taille -or $taille[0] -ne 256 -or $taille[1] -ne 256) { Ajouter-Erreur "ConfigManager : icon.png absent ou pas en 256x256" }
    }
    if ($Erreurs.Count -gt $nbErreurs) { Write-Host "  Paquets non construits." -ForegroundColor Yellow }
    else {
        $base = "$($manifeste.name)-$version"
        $zipTs = Join-Path $Dist "$base-thunderstore.zip"
        $zipManuel = Join-Path $Dist "$base-manuel.zip"
        Ecrire-Zip $zipTs @(
            @{ Nom = 'manifest.json'; Source = (Join-Path $pub 'manifest.json') },
            @{ Nom = 'README.md'; Source = (Join-Path $pub 'README.md') },
            @{ Nom = 'CHANGELOG.md'; Source = (Join-Path $pub 'CHANGELOG.md') },
            @{ Nom = 'icon.png'; Source = (Join-Path $pub 'icon.png') },
            @{ Nom = 'LICENSE.txt'; Source = $licenceCm },
            @{ Nom = 'plugins/ConfigurationManager.dll'; Source = $dllCm }
        )
        $prefixe = 'BepInEx/plugins/ConfigurationManager'
        Ecrire-Zip $zipManuel @(
            @{ Nom = "$prefixe/ConfigurationManager.dll"; Source = $dllCm },
            @{ Nom = "$prefixe/LICENSE.txt"; Source = $licenceCm },
            @{ Nom = "$prefixe/README.md"; Source = (Join-Path $pub 'README.md') },
            @{ Nom = "$prefixe/CHANGELOG.md"; Source = (Join-Path $pub 'CHANGELOG.md') }
        )
        $permis = @('manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png', 'LICENSE.txt', 'plugins/ConfigurationManager.dll',
            "$prefixe/ConfigurationManager.dll", "$prefixe/LICENSE.txt", "$prefixe/README.md", "$prefixe/CHANGELOG.md")
        foreach ($z in $zipTs, $zipManuel) {
            $archive = [System.IO.Compression.ZipFile]::OpenRead($z)
            try {
                foreach ($e in $archive.Entries) {
                    if ($e.FullName -cnotin $permis) { Ajouter-Erreur "ConfigManager : fichier interdit dans $(Split-Path -Leaf $z) : $($e.FullName)" }
                }
            } finally { $archive.Dispose() }
        }
        $dossierTextes = Join-Path $Dist 'ConfigManager'
        if (-not (Test-Path $dossierTextes)) { New-Item -ItemType Directory -Path $dossierTextes | Out-Null }
        [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'notes-de-version.md'), (Entree-Changelog $changelog $version), $Utf8)
        Write-Host "  $(Split-Path -Leaf $zipTs)"
        Write-Host "  $(Split-Path -Leaf $zipManuel)"
        Write-Host "  ConfigManager\notes-de-version.md"
    }
    $ModCourant = $null
}

# ---------------------------------------------------------------- Complete Pack (-Mod Pack)
if ($Mod -contains 'Pack') {
    Write-Host "=== Pack ===" -ForegroundColor Cyan
    $nbErreurs = $Erreurs.Count
    $dossierPack = Join-Path $Racine 'mods\Pack'
    $pub = Join-Path $dossierPack 'publication'
    $compo = (Lire-Texte (Join-Path $dossierPack 'composition.json')) | ConvertFrom-Json
    foreach ($f in 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png') {
        if (-not (Test-Path (Join-Path $pub $f))) { Ajouter-Erreur "Pack : publication\$f manquant" }
    }
    $inattendus = Get-ChildItem -LiteralPath $pub -Recurse -Force | Where-Object {
        $_.PSIsContainer -or $_.Name -notin 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png' }
    foreach ($f in $inattendus) { Ajouter-Erreur "Pack : élément inattendu dans publication : $($f.Name)" }
    if ($Erreurs.Count -gt $nbErreurs) { Write-Host "  Paquets non construits." -ForegroundColor Yellow }
    else {
        $manifeste = (Lire-Texte (Join-Path $pub 'manifest.json')) | ConvertFrom-Json
        $version = $manifeste.version_number
        Write-Host "  Version : $version"
        if ($version -notmatch '^\d+\.\d+\.\d+$') { Ajouter-Erreur "Pack : la version « $version » n'est pas au format X.Y.Z" }
        if ($manifeste.name -cne $compo.paquet) { Ajouter-Erreur "Pack : nom « $($manifeste.name) », attendu $($compo.paquet) (composition.json)" }
        if (-not $manifeste.description -or $manifeste.description.Length -gt 250) { Ajouter-Erreur "Pack : description vide ou de plus de 250 caractères" }
        $changelog = Lire-Texte (Join-Path $pub 'CHANGELOG.md')
        if ($changelog -match '(?m)^##\s+(\S+)') {
            if ($Matches[1] -ne $version) { Ajouter-Erreur "Pack : la première entrée du CHANGELOG est $($Matches[1]), attendu $version" }
        } else { Ajouter-Erreur "Pack : aucune entrée « ## <version> » dans le CHANGELOG" }
        $taille = Taille-Png (Join-Path $pub 'icon.png')
        if ($null -eq $taille -or $taille[0] -ne 256 -or $taille[1] -ne 256) { Ajouter-Erreur "Pack : icon.png absent ou pas en 256x256" }

        # Mods du pack : seulement ceux marqués publiés dans composition.json ; jamais Diag.
        $membres = @($compo.mods | Where-Object { $_.publie })
        $attendues = @($compo.bepinex)
        $entreesMods = New-Object System.Collections.Generic.List[object]
        foreach ($mb in $membres) {
            $d = $mb.dossier
            if ($d -eq 'Diag') { Ajouter-Erreur "Pack : Diag ne doit pas être dans le pack"; continue }
            if ($ModsEnErreur.ContainsKey($d)) { Ajouter-Erreur "Pack : $d est en erreur plus haut dans cette commande : pack non construit"; continue }
            $dossierMod = Join-Path $Racine "mods\$d"
            if ((Lire-Texte (Join-Path $dossierMod 'Plugin.cs')) -notmatch 'const\s+string\s+Version\s*=\s*"([^"]+)"') {
                Ajouter-Erreur "Pack : version introuvable dans mods\$d\Plugin.cs"; continue
            }
            $attendues += "$($compo.equipe)-$($mb.paquet)-$($Matches[1])"
            $dllMod = Join-Path $dossierMod "bin\Release\$($mb.dll)"
            if (-not $SansCompiler -and $d -notin $ModsSeuls) {
                $projets = @(Join-Path $dossierMod "CastleStoryRework.$d.csproj")
                if ($d -in $DependantsIA -and -not $IACompilee) { $projets = @((Join-Path $Racine 'mods\AI\CastleStoryRework.AI.csproj')) + $projets }
                foreach ($projet in $projets) {
                    if (-not (Compiler-Projet $projet)) { Ajouter-Erreur "Pack : la compilation de $(Split-Path -Leaf $projet) a échoué"; break }
                    if ($projet -like '*CastleStoryRework.AI.csproj') { $IACompilee = $true }
                }
            }
            if (-not (Test-Path -LiteralPath $dllMod)) { Ajouter-Erreur "Pack : DLL introuvable ($dllMod)"; continue }
            $recent = @((Source-PlusRecente $dossierMod), (Source-PlusRecente (Join-Path $Racine 'mods\Commun'))) |
                Where-Object { $_ } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
            if ($recent -and $recent.LastWriteTime -gt (Get-Item -LiteralPath $dllMod).LastWriteTime) {
                Ajouter-Erreur "Pack : $($mb.dll) est plus ancienne que $($recent.Name) : recompiler (sans -SansCompiler)"; continue
            }
            if (Est-VersionEssai $dllMod) { Ajouter-Erreur "Pack : $($mb.dll) est une version d'essai (compilée avec -p:Essai=true) : recompiler sans -SansCompiler"; continue }
            $prefixe = "BepInEx/plugins/CastleStoryRework.$($Ident[$d])"
            $entreesMods.Add(@{ Nom = "$prefixe/$($mb.dll)"; Source = $dllMod })
            $entreesMods.Add(@{ Nom = "$prefixe/README.md"; Source = (Join-Path $dossierMod 'publication\README.md') })
            $entreesMods.Add(@{ Nom = "$prefixe/CHANGELOG.md"; Source = (Join-Path $dossierMod 'publication\CHANGELOG.md') })
            if ($d -eq 'AI' -and (Verifier-PatcherIA 'Pack')) {
                $entreesMods.Add(@{ Nom = "BepInEx/patchers/CastleStoryRework.$($Ident[$d])/$NomPatcherIA"; Source = $DllPatcherIA })
            }
        }
        # ConfigurationManager publié à part : dépendance du pack seulement si dependance_pack est vrai
        # (faux depuis le pack 0.3.2 : paquet rejeté par la modération Thunderstore, menu F1 dans le seul zip tout-en-un).
        if ($compo.configmanager.thunderstore -and $compo.configmanager.dependance_pack) {
            $manCm = Join-Path $Racine 'mods\ConfigManager\publication\manifest.json'
            if (-not (Test-Path -LiteralPath $manCm)) { Ajouter-Erreur "Pack : mods\ConfigManager\publication\manifest.json absent" }
            else { $attendues += "$($compo.equipe)-$($compo.configmanager.thunderstore)-$(((Lire-Texte $manCm) | ConvertFrom-Json).version_number)" }
            if ($ModsEnErreur.ContainsKey('ConfigManager')) { Ajouter-Erreur "Pack : ConfigManager est en erreur plus haut dans cette commande : pack non construit" }
        }
        $deps = @($manifeste.dependencies)
        foreach ($a in $attendues) { if ($a -notin $deps) { Ajouter-Erreur "Pack : dépendance « $a » absente du manifest" } }
        foreach ($a in $deps) { if ($a -notin $attendues) { Ajouter-Erreur "Pack : dépendance « $a » inattendue (version périmée ou mod non publié)" } }
        $nonPublies = @($compo.mods | Where-Object { -not $_.publie } | ForEach-Object { $_.dossier })
        if ($nonPublies) { Write-Host "  Non publiés, hors du pack : $($nonPublies -join ', ')" -ForegroundColor Yellow }

        # ConfigurationManager (menu F1) : dans le zip tout-en-un (et dépendance du pack Thunderstore si dependance_pack).
        $cm = $compo.configmanager
        $dllCm = Join-Path $Racine $cm.dll
        $srcCm = Join-Path $Racine 'mods\ConfigManager\src'
        if (-not $SansCompiler -and -not $CMCompile) {
            if (-not (Compiler-Projet (Join-Path $Racine $cm.projet) @("-p:SolutionDir=$srcCm\\"))) { Ajouter-Erreur "Pack : la compilation de ConfigurationManager a échoué" }
        }
        if (-not (Test-Path -LiteralPath $dllCm)) { Ajouter-Erreur "Pack : ConfigurationManager.dll introuvable ($dllCm)" }
        else {
            $recent = Source-PlusRecente $srcCm
            if ($recent -and $recent.LastWriteTime -gt (Get-Item -LiteralPath $dllCm).LastWriteTime) {
                Ajouter-Erreur "Pack : ConfigurationManager.dll est plus ancienne que $($recent.Name) : recompiler (sans -SansCompiler)"
            }
        }

        # BepInEx 5 : fichiers de BepInEx seulement, pris dans la copie locale du jeu (jamais un fichier du jeu).
        $jeu = if ($GameDir) { $GameDir.TrimEnd('\', '/') } else { Join-Path $Racine 'work\Castle Story' }
        $entreesBep = New-Object System.Collections.Generic.List[object]
        foreach ($f in 'winhttp.dll', 'doorstop_config.ini') {
            $p = Join-Path $jeu $f
            if (Test-Path -LiteralPath $p) { $entreesBep.Add(@{ Nom = $f; Source = $p }) } else { Ajouter-Erreur "Pack : $f introuvable dans $jeu" }
        }
        $core = Join-Path $jeu 'BepInEx\core'
        if (-not (Test-Path -LiteralPath (Join-Path $core 'BepInEx.dll'))) { Ajouter-Erreur "Pack : BepInEx\core\BepInEx.dll introuvable dans $jeu" }
        else {
            $vBep = (Get-Item -LiteralPath (Join-Path $core 'BepInEx.dll')).VersionInfo.FileVersion
            Write-Host "  BepInEx : $vBep (copie locale : $jeu)"
            if ($vBep -notlike '5.4.*') { Ajouter-Erreur "Pack : BepInEx $vBep, attendu 5.4.x (comme $($compo.bepinex))" }
            foreach ($f in Get-ChildItem -LiteralPath $core -Recurse -File) {
                $rel = $f.FullName.Substring($core.Length + 1).Replace('\', '/')
                $entreesBep.Add(@{ Nom = "BepInEx/core/$rel"; Source = $f.FullName })
            }
        }

        # doorstop_config.ini : Doorstop actif, qui charge le préchargeur de BepInEx, sans débogueur.
        $ini = Join-Path $jeu 'doorstop_config.ini'
        if (Test-Path -LiteralPath $ini) {
            $texteIni = Lire-Texte $ini
            if ($texteIni -notmatch '(?m)^\s*enabled\s*=\s*true\s*$') { Ajouter-Erreur "Pack : doorstop_config.ini : « enabled = true » attendu" }
            if ($texteIni -notmatch '(?m)^\s*target_assembly\s*=\s*BepInEx[\\/]core[\\/]BepInEx\.Preloader\.dll\s*$') {
                Ajouter-Erreur "Pack : doorstop_config.ini : « target_assembly=BepInEx\core\BepInEx.Preloader.dll » attendu"
            }
            if ($texteIni -match '(?m)^\s*debug_(enabled|suspend)\s*=\s*true\s*$') { Ajouter-Erreur "Pack : doorstop_config.ini : le débogueur Mono doit être désactivé (debug_enabled / debug_suspend = false)" }
        }

        $original = Join-Path $Racine 'original\Castle Story'
        $avecOriginal = Test-Path -LiteralPath $original
        if (-not $avecOriginal) {
            if ($SansOriginal) { Write-Host "  AVERTISSEMENT : $original absent (-SansOriginal) : contrôle contre le jeu d'origine sauté" -ForegroundColor Yellow }
            else { Ajouter-Erreur "Pack : $original absent : impossible de vérifier qu'aucun fichier du jeu n'est inclus (option -SansOriginal pour passer outre)" }
        }

        $base = "$($manifeste.name)-$version"
        $zipTs = Join-Path $Dist "$base-thunderstore.zip"
        $zipTout = Join-Path $Dist "$base-tout-en-un.zip"
        if ($Erreurs.Count -gt $nbErreurs) {
            # Un zip resté d'une construction précédente ne doit pas passer pour celui-ci (ni entrer dans SHA256SUMS).
            foreach ($z in $zipTs, $zipTout) { if (Test-Path -LiteralPath $z) { Remove-Item -LiteralPath $z -Force } }
            Write-Host "  Paquets non construits." -ForegroundColor Yellow
        }
        else {
            $dossierTextes = Join-Path $Dist 'Pack'
            if (-not (Test-Path $dossierTextes)) { New-Item -ItemType Directory -Path $dossierTextes | Out-Null }
            # Écrits sous un nom temporaire (hors du filtre *.zip de SHA256SUMS), renommés seulement après le contrôle.
            $tmpTs = Join-Path $Dist "$base-thunderstore.tmp"
            $tmpTout = Join-Path $Dist "$base-tout-en-un.tmp"
            foreach ($z in $zipTs, $zipTout) { if (Test-Path -LiteralPath $z) { Remove-Item -LiteralPath $z -Force } }
            Ecrire-Zip $tmpTs @(
                @{ Nom = 'manifest.json'; Source = (Join-Path $pub 'manifest.json') },
                @{ Nom = 'README.md'; Source = (Join-Path $pub 'README.md') },
                @{ Nom = 'CHANGELOG.md'; Source = (Join-Path $pub 'CHANGELOG.md') },
                @{ Nom = 'icon.png'; Source = (Join-Path $pub 'icon.png') }
            )
            $entrees = New-Object System.Collections.Generic.List[object]
            $entrees.AddRange($entreesBep)
            $entrees.AddRange($entreesMods)
            $entrees.Add(@{ Nom = 'BepInEx/plugins/ConfigurationManager/ConfigurationManager.dll'; Source = $dllCm })
            $trad = Join-Path $Racine $cm.traductions
            if (Test-Path -LiteralPath $trad) {
                foreach ($f in Get-ChildItem -LiteralPath $trad -Recurse -File) {
                    $entrees.Add(@{ Nom = "BepInEx/Translation/$($f.FullName.Substring($trad.Length + 1).Replace('\', '/'))"; Source = $f.FullName })
                }
            }
            foreach ($f in Get-ChildItem -LiteralPath (Join-Path $dossierPack 'licences') -File -Filter '*.txt') {
                $source = $f.FullName
                if ($f.Name -eq 'LISEZMOI-licences.txt') {
                    # Lien vers la source exacte de cette version (tag pack-v<version>) : construit d'après la version.
                    $source = Join-Path $dossierTextes $f.Name
                    [System.IO.File]::WriteAllText($source, (Lire-Texte $f.FullName).Replace('{VERSION_PACK}', $version), $Utf8)
                    if ((Lire-Texte $source) -notmatch "tree/pack-v$([regex]::Escape($version))/mods/ConfigManager") {
                        Ajouter-Erreur "Pack : LISEZMOI-licences.txt sans lien vers tree/pack-v$version/mods/ConfigManager"
                    }
                }
                $entrees.Add(@{ Nom = "BepInEx/licences/$($f.Name)"; Source = $source })
            }
            $entrees.Add(@{ Nom = "BepInEx/plugins/$($manifeste.name)/README.md"; Source = (Join-Path $pub 'README.md') })
            $entrees.Add(@{ Nom = "BepInEx/plugins/$($manifeste.name)/CHANGELOG.md"; Source = (Join-Path $pub 'CHANGELOG.md') })
            Ecrire-Zip $tmpTout $entrees.ToArray()

            # Contrôle final : liste blanche des chemins ; aucun chemin ni aucune empreinte SHA-256 du jeu d'origine.
            $seg = '[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]+)*'   # segment de chemin : ni « .. », ni « \ », ni « : »
            $autorises = @(
                '^(winhttp\.dll|doorstop_config\.ini)$',
                '^BepInEx/core/(0Harmony|BepInEx|HarmonyX|Mono\.Cecil|MonoMod)[^/]*\.(dll|xml)$',
                '^BepInEx/plugins/CastleStoryRework\.[A-Za-z]+/(CastleStoryRework\.[A-Za-z]+\.dll|README\.md|CHANGELOG\.md)$',
                '^BepInEx/plugins/ConfigurationManager/ConfigurationManager\.dll$',
                '^BepInEx/patchers/CastleStoryRework\.[A-Za-z]+/CastleStoryRework\.[A-Za-z]+\.Patcher\.dll$',
                "^BepInEx/Translation/fr/(?:$seg/)*$seg\.txt$",
                "^BepInEx/plugins/$($manifeste.name)/(README|CHANGELOG)\.md$",
                '^BepInEx/licences/[^/]+\.txt$'
            )
            # Empreintes du jeu d'origine, calculées seulement pour les fichiers de même taille qu'une entrée.
            $parTaille = @{}
            if ($avecOriginal) {
                foreach ($f in Get-ChildItem -LiteralPath $original -Recurse -File -Force) {
                    if (-not $parTaille.ContainsKey($f.Length)) { $parTaille[$f.Length] = New-Object System.Collections.Generic.List[string] }
                    $parTaille[$f.Length].Add($f.FullName)
                }
            }
            $empreintesJeu = @{}
            $sha = [System.Security.Cryptography.SHA256]::Create()
            $nbAvant = $Erreurs.Count
            try {
                foreach ($z in $tmpTs, $tmpTout) {
                    $nomZip = if ($z -eq $tmpTs) { Split-Path -Leaf $zipTs } else { Split-Path -Leaf $zipTout }
                    $archive = [System.IO.Compression.ZipFile]::OpenRead($z)
                    try {
                        foreach ($e in $archive.Entries) {
                            $n = $e.FullName
                            if ($z -eq $tmpTs) { $ok = ([System.IO.Path]::GetExtension($n).ToLowerInvariant() -in '.md', '.json', '.png') -and $n -notmatch '/' }
                            else { $ok = [bool]($autorises | Where-Object { $n -cmatch $_ }) }
                            if ($n -match 'Diag' -or $n.Contains('\') -or $n -match '(^|/)\.\.(/|$)') { $ok = $false }
                            if (-not $ok) { Ajouter-Erreur "Pack : fichier interdit dans $nomZip : $n" }
                            if ($avecOriginal -and (Test-Path -LiteralPath (Join-Path $original $n))) {
                                Ajouter-Erreur "Pack : $n existe dans le jeu d'origine : fichier du jeu interdit dans $nomZip"
                            }
                            if ($parTaille.ContainsKey($e.Length)) {
                                $s = $e.Open()
                                try { $h = [BitConverter]::ToString($sha.ComputeHash($s)) } finally { $s.Dispose() }
                                foreach ($fj in $parTaille[$e.Length]) {
                                    if (-not $empreintesJeu.ContainsKey($fj)) {
                                        $fl = [System.IO.File]::OpenRead($fj)
                                        try { $empreintesJeu[$fj] = [BitConverter]::ToString($sha.ComputeHash($fl)) } finally { $fl.Dispose() }
                                    }
                                    if ($empreintesJeu[$fj] -eq $h) { Ajouter-Erreur "Pack : $n a le même contenu que $($fj.Substring($original.Length + 1)) du jeu d'origine ($nomZip)" }
                                }
                            }
                        }
                        Write-Host "  $nomZip : $($archive.Entries.Count) fichier(s)"
                    } finally { $archive.Dispose() }
                }
            } finally { $sha.Dispose() }
            if ($avecOriginal) { Write-Host "  Contrôle contre le jeu d'origine : $($empreintesJeu.Count) empreinte(s) comparée(s)" }

            if ($Erreurs.Count -gt $nbAvant) {
                Remove-Item -LiteralPath $tmpTs, $tmpTout -Force
                Write-Host "  Contrôle final en échec : zips supprimés." -ForegroundColor Yellow
            } else {
                Move-Item -LiteralPath $tmpTs -Destination $zipTs
                Move-Item -LiteralPath $tmpTout -Destination $zipTout
                [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'nexus-description.txt'), (Markdown-Vers-BBCode (Lire-Texte (Join-Path $pub 'README.md'))), $Utf8)
                [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'notes-de-version.md'), (Entree-Changelog $changelog $version), $Utf8)
                Write-Host "  Pack\nexus-description.txt, Pack\notes-de-version.md"
            }
        }
    }
}

# Empreintes de tous les zips présents (format sha256sum : « empreinte  nom »).
$lignes = Get-ChildItem $Dist -Filter '*.zip' | Sort-Object Name | ForEach-Object {
    "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"
}
[System.IO.File]::WriteAllText((Join-Path $Dist 'SHA256SUMS.txt'), (($lignes -join "`n") + "`n"), $Utf8)

if ($Erreurs.Count -gt 0) {
    Write-Host "`n$($Erreurs.Count) erreur(s) :" -ForegroundColor Red
    $Erreurs | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
Write-Host "`nPaquets prêts dans $Dist (rien n'a été publié)." -ForegroundColor Green
