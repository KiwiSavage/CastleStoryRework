# -*- coding: utf-8 -*-
"""Lecture des versions des mods, partagée par Verifier-Depot.py, Generer-Versions.py et Taguer-Versions.py."""
import re
import subprocess
from pathlib import Path

RACINE = Path(__file__).resolve().parent.parent
DEPOT_GITHUB = "https://github.com/KiwiSavage/CastleStoryRework"
MODS = [m for m in ["AI", "Logistique", "Magique", "Perf", "Diag", "Meteo", "Agriculture", "Ennemis", "Rival", "Garderobe"]
        if (RACINE / "mods" / m / "Plugin.cs").exists()]  # branche de sortie : seuls les mods présents
DEPENDENT_DE_L_IA = ["Logistique", "Magique", "Agriculture", "Ennemis", "Rival", "Garderobe"]
# Noms anglais publics (décision du 18/12/2026, cycle du renommage) : nom des paquets Thunderstore
# (CastleStoryRework_<IDENT>), des DLL (CastleStoryRework.<IDENT>.dll), des titres et des tags. Les dossiers, les
# namespaces C#, les GUID BepInEx (réglages) et les clés Csr… (sauvegardes) gardent leurs noms français.
NOM_ANGLAIS = {"AI": "Smarter Bricktrons", "Logistique": "Logistics", "Magique": "Arcane", "Perf": "Performance",
               "Diag": "Diagnostics", "Meteo": "Weather", "Agriculture": "Farming", "Ennemis": "Enemies",
               "Rival": "Rival", "Garderobe": "Wardrobe"}
IDENT = {m: n.replace(" ", "") for m, n in NOM_ANGLAIS.items()}
# Préfixe des tags (<prefixe>-v<version>), le même que celui attendu par .github/workflows/publier.yml.
PREFIXE_TAG = {"AI": "smarter", "Logistique": "logistics", "Magique": "arcane", "Perf": "performance",
               "Diag": "diagnostics", "Meteo": "weather", "Agriculture": "farming", "Ennemis": "enemies",
               "Rival": "rival", "Garderobe": "wardrobe"}
# Avant le renommage : anciens préfixes, valables pour les versions inférieures à RENOMMAGE[mod] (tags déjà posés).
ANCIEN_PREFIXE_TAG = {"AI": "ia", "Logistique": "logistique", "Magique": "magique", "Perf": "perf", "Diag": "diag",
                      "Meteo": "meteo"}
RENOMMAGE = {"AI": "0.42.0", "Logistique": "0.2.0", "Magique": "0.3.0", "Perf": "0.10.0", "Diag": "0.15.0",
             "Meteo": "0.2.0"}
# Anciens noms des DLL, signalés au démarrage par mods/Commun/Rapport.cs s'ils traînent dans BepInEx\plugins.
ANCIENNE_DLL = {m: f"CastleStoryRework.{m}.dll" for m in MODS if IDENT[m] != m}
# Nom affiché (badges, VERSIONS.md, titres des releases) : le nom anglais, dans les deux langues, depuis le renommage.
NOM_AFFICHE = dict(NOM_ANGLAIS)


def paquet(mod):
    """Nom du paquet Thunderstore (et des zips) d'un mod."""
    return f"CastleStoryRework_{IDENT[mod]}"


def nom_dll(mod):
    return f"CastleStoryRework.{IDENT[mod]}.dll"

# Complete Pack (mods/Pack) : pas de Plugin.cs, sa version est celle de mods/Pack/publication/manifest.json ;
# sa composition (mods publiés, noms des paquets) est dans mods/Pack/composition.json. Tag pack-v<version>.
PACK = "Pack"
PREFIXE_TAG[PACK] = "pack"
NOM_ANGLAIS[PACK] = NOM_AFFICHE[PACK] = "Complete Pack"
IDENT[PACK] = "CompletePack"
# Configuration Manager (mods/ConfigManager) : copie LGPL de BepInEx.ConfigurationManager, publiée seule sur Thunderstore
# (menu F1) depuis le cycle de Smarter Bricktrons 0.43.0. Comme le pack : pas de Plugin.cs, version dans
# mods/ConfigManager/publication/manifest.json (celle de la version amont), tag configmanager-v<version>.
CM = "ConfigManager"
PREFIXE_TAG[CM] = "configmanager"
NOM_ANGLAIS[CM] = NOM_AFFICHE[CM] = "Configuration Manager"
IDENT[CM] = "ConfigurationManager"
SANS_PLUGIN = (PACK, CM)
def mods_publies():
    """Mods publiés (ou publiables) : « publie » vrai dans mods/Pack/composition.json, plus ceux qui sont publiés hors du
    pack (« exclus », comme Diag). Sans composition.json, tous les mods présents. Les autres (Agriculture, Ennemis…,
    « publie » faux) ne reçoivent pas de tag tant qu'ils ne sont pas publiés."""
    import json
    f = RACINE / "mods" / PACK / "composition.json"
    if not f.exists():
        return list(MODS)
    compo = json.loads(f.read_text(encoding="utf-8-sig"))
    publies = {m.get("dossier") for m in compo.get("mods", []) if m.get("publie")} | set(compo.get("exclus", {}))
    return [m for m in MODS if m in publies]


RE_VERSION_MANIFEST = re.compile(r'"version_number"\s*:\s*"([^"]+)"')

RE_VERSION = re.compile(r'const\s+string\s+Version\s*=\s*"([^"]+)"')
RE_TITRE = re.compile(r"^##\s+(\d+\.\d+\.\d+)(.*)$", re.M)


def git(*args, check=True):
    r = subprocess.run(["git", "-c", "safe.directory=*", *args], cwd=RACINE, capture_output=True)
    if check and r.returncode != 0:
        raise RuntimeError("git " + " ".join(args) + " : " + r.stderr.decode("utf-8", "replace").strip())
    return r.stdout.decode("utf-8", "replace") if r.returncode == 0 else None


def version_dans(texte):
    m = RE_VERSION.search(texte or "")
    return m.group(1) if m else None


def source_version(mod):
    """Fichier qui porte la version : Plugin.cs pour un mod, manifest.json pour le pack et le Configuration Manager."""
    return f"mods/{mod}/publication/manifest.json" if mod in SANS_PLUGIN else f"mods/{mod}/Plugin.cs"


def _version(mod, texte):
    if mod in SANS_PLUGIN:
        m = RE_VERSION_MANIFEST.search(texte or "")
        return m.group(1) if m else None
    return version_dans(texte)


def version_actuelle(mod):
    return _version(mod, (RACINE / source_version(mod)).read_text(encoding="utf-8-sig"))


def version_au_commit(mod, ref):
    """Version du mod (ou du pack) dans ref, ou None s'il n'existe pas encore à ce commit."""
    return _version(mod, git("show", f"{ref}:{source_version(mod)}", check=False))


def version_tuple(v):
    return tuple(int(x) for x in v.split("."))


def tag(mod, version):
    """Tag d'une version : ancien préfixe (ia-, logistique-…) avant le renommage, nouveau ensuite."""
    if mod in RENOMMAGE and version_tuple(version) < version_tuple(RENOMMAGE[mod]):
        return f"{ANCIEN_PREFIXE_TAG[mod]}-v{version}"
    return f"{PREFIXE_TAG[mod]}-v{version}"


def entrees_changelog(mod, texte=None):
    """Entrées du CHANGELOG de publication, de la plus récente à la plus ancienne :
    liste de (version, sous-titre, corps)."""
    if texte is None:
        texte = (RACINE / "mods" / mod / "publication" / "CHANGELOG.md").read_text(encoding="utf-8-sig")
    texte = texte.replace("\r\n", "\n")
    titres = list(RE_TITRE.finditer(texte))
    entrees = []
    for i, m in enumerate(titres):
        fin = titres[i + 1].start() if i + 1 < len(titres) else len(texte)
        sous_titre = m.group(2).strip().lstrip("—-").strip()
        entrees.append((m.group(1), sous_titre, texte[m.end():fin].strip()))
    return entrees
