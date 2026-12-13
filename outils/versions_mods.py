# -*- coding: utf-8 -*-
"""Lecture des versions des mods, partagée par Verifier-Depot.py, Generer-Versions.py et Taguer-Versions.py."""
import re
import subprocess
from pathlib import Path

RACINE = Path(__file__).resolve().parent.parent
DEPOT_GITHUB = "https://github.com/KiwiSavage/CastleStoryRework"
MODS = ["AI", "Logistique", "Magique", "Perf", "Diag", "Meteo"]
DEPENDENT_DE_L_IA = ["Logistique", "Magique"]
# Préfixe des tags (<prefixe>-v<version>), le même que celui attendu par .github/workflows/publier.yml.
PREFIXE_TAG = {"AI": "ia", "Logistique": "logistique", "Magique": "magique", "Perf": "perf", "Diag": "diag", "Meteo": "meteo"}
NOM_AFFICHE = {"AI": "IA", "Logistique": "Logistique", "Magique": "Magique", "Perf": "Perf", "Diag": "Diag", "Meteo": "Météo"}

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


def version_actuelle(mod):
    return version_dans((RACINE / "mods" / mod / "Plugin.cs").read_text(encoding="utf-8-sig"))


def version_au_commit(mod, ref):
    """Version du mod dans ref, ou None si le mod n'existe pas encore à ce commit."""
    return version_dans(git("show", f"{ref}:mods/{mod}/Plugin.cs", check=False))


def version_tuple(v):
    return tuple(int(x) for x in v.split("."))


def tag(mod, version):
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
