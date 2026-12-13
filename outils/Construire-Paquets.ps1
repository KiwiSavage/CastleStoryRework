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
         CastleStoryRework_<Mod>-<v>-thunderstore.zip  (manifest, README, CHANGELOG, icon à la racine, DLL dans plugins\)
         CastleStoryRework_<Mod>-<v>-manuel.zip        (BepInEx\plugins\CastleStoryRework.<Mod>\… à extraire dans le jeu)
         <Mod>\nexus-description.txt                   (README converti en BBCode pour la page Nexus)
         <Mod>\notes-de-version.md                     (entrée du CHANGELOG, pour la release GitHub)
         SHA256SUMS.txt                                (empreintes de tous les zips de dist\)
  Ne publie rien : la mise en ligne se fait à la main ou par le workflow GitHub (voir docs\PUBLICATION.md).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod AI -SansCompiler
  powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod Logistique,Magique

  Logistique et Magique dépendent du plugin IA : leur compilation compile d'abord l'IA (référence à sa DLL), et leur
  manifest doit dépendre de KiwiSavage-CastleStoryRework_AI-<version de l'IA dans Plugin.cs>.
#>
param(
    [ValidateSet('AI', 'Perf', 'Diag', 'Logistique', 'Magique', 'Meteo')]
    [string[]] $Mod = @('AI', 'Perf', 'Diag', 'Logistique', 'Magique', 'Meteo'),
    [switch] $SansCompiler,
    [string] $GameDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$Racine = Split-Path -Parent $PSScriptRoot
$Dist = Join-Path $Racine 'dist'
$Utf8 = New-Object System.Text.UTF8Encoding($false)
$Erreurs = New-Object System.Collections.Generic.List[string]

function Ajouter-Erreur([string] $m) { $Erreurs.Add($m); Write-Host "  ERREUR : $m" -ForegroundColor Red }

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
function Markdown-Vers-BBCode([string] $md) {
    $sortie = New-Object System.Collections.Generic.List[string]
    $dansListe = $false
    $dansCode = $false
    foreach ($l in ($md -split "`r?`n")) {
        if ($l -match '^\s*```') {
            if ($dansCode) { $sortie.Add('[/code]'); $dansCode = $false } else { $sortie.Add('[code]'); $dansCode = $true }
            continue
        }
        if ($dansCode) { $sortie.Add($l); continue }

        $estPuce = $l -match '^\s*[-*]\s+(.*)$'
        if ($estPuce -and -not $dansListe) { $sortie.Add('[list]'); $dansListe = $true }
        if (-not $estPuce -and $dansListe -and $l -notmatch '^\s{2,}\S') { $sortie.Add('[/list]'); $dansListe = $false }

        $t = $l
        # Ligne de séparation de tableau : supprimée ; lignes de tableau : cellules séparées par « — ».
        if ($t -match '^\s*\|?[\s:\-|]+\|[\s:\-|]*$') { continue }
        if ($t -match '^\s*\|(.*)\|\s*$') { $t = (($Matches[1] -split '\|') | ForEach-Object { $_.Trim() }) -join ' — ' }

        $t = [regex]::Replace($t, '!\[([^\]]*)\]\(([^)]+)\)', '[img]$2[/img]')
        $t = [regex]::Replace($t, '\[([^\]]+)\]\(#[^)]*\)', '$1')   # ancre interne : sans objet sur Nexus
        $t = [regex]::Replace($t, '\[([^\]]+)\]\(([^)]+)\)', '[url=$2]$1[/url]')
        # Gras : peut contenir un italique *…* (ex. « **nécessite le plugin *X*** »).
        $t = [regex]::Replace($t, '\*\*((?:[^*]|\*[^*]+\*)+)\*\*', '[b]$1[/b]')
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
$DependantsIA = @('Logistique', 'Magique')
$Mod = @($Mod | Sort-Object { if ($_ -eq 'AI') { 0 } else { 1 } })
$VersionIA = $null
if ((Lire-Texte (Join-Path $Racine 'mods\AI\Plugin.cs')) -match 'const\s+string\s+Version\s*=\s*"([^"]+)"') { $VersionIA = $Matches[1] }
$IACompilee = $false

foreach ($m in $Mod) {
    Write-Host "=== $m ===" -ForegroundColor Cyan
    $dossierMod = Join-Path $Racine "mods\$m"
    $pub = Join-Path $dossierMod 'publication'
    $csproj = Join-Path $dossierMod "CastleStoryRework.$m.csproj"
    $dll = Join-Path $dossierMod "bin\Release\CastleStoryRework.$m.dll"
    $nbErreurs = $Erreurs.Count

    # 1. Compilation
    if (-not $SansCompiler) {
        $aCompiler = @($csproj)
        # Logistique et Magique référencent mods\AI\bin\Release\CastleStoryRework.AI.dll : la compiler d'abord.
        if ($m -in $DependantsIA -and -not $IACompilee) { $aCompiler = @((Join-Path $Racine 'mods\AI\CastleStoryRework.AI.csproj'), $csproj) }
        $echec = $false
        foreach ($projet in $aCompiler) {
            $arguments = @('build', $projet, '-c', 'Release', '-nologo', '-v', 'q')
            if ($GameDir) {
                # Le csproj attend une barre finale ; doublée pour que PowerShell 5.1 ne la lise pas comme \" .
                $arguments += "-p:GameDir=$($GameDir.TrimEnd('\', '/'))\\"
            }
            & dotnet @arguments
            if ($LASTEXITCODE -ne 0) { $echec = $true; break }
            if ($projet -like '*CastleStoryRework.AI.csproj') { $IACompilee = $true }
        }
        if ($echec) { Ajouter-Erreur "$m : la compilation a échoué"; continue }
    }
    if (-not (Test-Path -LiteralPath $dll)) { Ajouter-Erreur "$m : DLL introuvable ($dll)"; continue }
    # Avec -SansCompiler, la DLL pourrait dater d'avant la dernière modification du code (donc d'une autre version).
    $sources = @(Get-ChildItem -LiteralPath $dossierMod -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $sources += @(Get-ChildItem -LiteralPath (Join-Path $Racine 'mods\Commun') -File -Filter '*.cs')
    $plusRecent = $sources | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($plusRecent -and $plusRecent.LastWriteTime -gt (Get-Item -LiteralPath $dll).LastWriteTime) {
        Ajouter-Erreur "$m : la DLL est plus ancienne que $($plusRecent.Name) : recompiler (sans -SansCompiler)"; continue
    }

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
    if ($manifeste.name -cne "CastleStoryRework_$m") { Ajouter-Erreur "$m : nom « $($manifeste.name) » dans le manifest, attendu CastleStoryRework_$m" }
    if (-not $manifeste.description) { Ajouter-Erreur "$m : description vide" }
    elseif ($manifeste.description.Length -gt 250) { Ajouter-Erreur "$m : description de $($manifeste.description.Length) caractères (250 au plus)" }
    if (-not $manifeste.website_url) { Ajouter-Erreur "$m : website_url vide" }
    if ($null -eq $manifeste.dependencies) { Ajouter-Erreur "$m : dependencies absent du manifest" }
    foreach ($dep in @($manifeste.dependencies)) {
        if ($dep -notmatch '^[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+$') { Ajouter-Erreur "$m : dépendance « $dep » mal formée (Auteur-Nom-X.Y.Z)" }
    }
    if ($m -in $DependantsIA) {
        $depIA = @($manifeste.dependencies) | Where-Object { $_ -like '*-CastleStoryRework_AI-*' }
        if (-not $depIA) { Ajouter-Erreur "$m : le manifest doit dépendre de CastleStoryRework_AI" }
        elseif ($VersionIA -and ($depIA -notlike "*-CastleStoryRework_AI-$VersionIA")) {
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

    if ($Erreurs.Count -gt $nbErreurs) { Write-Host "  Paquets non construits." -ForegroundColor Yellow; continue }

    # 4. Paquets
    $base = "$($manifeste.name)-$version"
    $zipTs = Join-Path $Dist "$base-thunderstore.zip"
    $zipManuel = Join-Path $Dist "$base-manuel.zip"

    Ecrire-Zip $zipTs @(
        @{ Nom = 'manifest.json'; Source = (Join-Path $pub 'manifest.json') },
        @{ Nom = 'README.md'; Source = (Join-Path $pub 'README.md') },
        @{ Nom = 'CHANGELOG.md'; Source = (Join-Path $pub 'CHANGELOG.md') },
        @{ Nom = 'icon.png'; Source = (Join-Path $pub 'icon.png') },
        @{ Nom = "plugins/$nomDll"; Source = $dll }
    )
    $prefixe = "BepInEx/plugins/CastleStoryRework.$m"
    Ecrire-Zip $zipManuel @(
        @{ Nom = "$prefixe/$nomDll"; Source = $dll },
        @{ Nom = "$prefixe/README.md"; Source = (Join-Path $pub 'README.md') },
        @{ Nom = "$prefixe/CHANGELOG.md"; Source = (Join-Path $pub 'CHANGELOG.md') }
    )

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
    [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'nexus-description.txt'), (Markdown-Vers-BBCode (Lire-Texte (Join-Path $pub 'README.md'))), $Utf8)
    [System.IO.File]::WriteAllText((Join-Path $dossierTextes 'notes-de-version.md'), (Entree-Changelog $changelog $version), $Utf8)

    Write-Host "  $(Split-Path -Leaf $zipTs)"
    Write-Host "  $(Split-Path -Leaf $zipManuel)"
    Write-Host "  $m\nexus-description.txt, $m\notes-de-version.md"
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
