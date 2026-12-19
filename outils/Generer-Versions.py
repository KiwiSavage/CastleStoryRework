# -*- coding: utf-8 -*-
"""Génère VERSIONS.md (versions et historique des mods), le journal détaillé de chaque mod (docs/changelog/<mod>.md,
extrait de docs/CHANGELOG.md) et les badges de version des README (README.md anglais, README.fr.md).

  python outils/Generer-Versions.py             # réécrit VERSIONS.md, docs/changelog/ et les badges des README
  python outils/Generer-Versions.py --verifier  # code 1 s'ils ne sont pas à jour (utilisé par Verifier-Depot.py)

Sources : la constante Version de mods/<Mod>/Plugin.cs et les titres « ## <version> » de
mods/<Mod>/publication/CHANGELOG.md, et les entrées de docs/CHANGELOG.md dont le titre nomme le mod
(« ## AI 0.41.0 / Logistique 0.1.0 — … », « ## 29/11/2026 – … (plugin IA 0.6) »). Le résultat ne dépend que des fichiers (ni date ni état de GitHub).
"""
import argparse
import json
import re
import sys
from urllib.parse import quote

from versions_mods import (CM, DEPENDENT_DE_L_IA, DEPOT_GITHUB, MODS, NOM_AFFICHE, PACK, RACINE, entrees_changelog, tag,
                           source_version, version_actuelle)

COULEUR = {"AI": "2f6fb3", "Logistique": "a0703c", "Magique": "7b3fb3", "Perf": "2e8b57", "Diag": "6c757d", "Meteo": "4a90b8",
           "Agriculture": "6b8e23", "Pack": "b8860b", "ConfigManager": "34495e", "Ennemis": "8b2e2e", "Rival": "c0392b", "Garderobe": "b5527f"}
DEBUT_BADGES, FIN_BADGES = "<!-- versions:debut -->", "<!-- versions:fin -->"


# Noms par lesquels docs/CHANGELOG.md désigne un mod dans ses titres
ALIAS = {"AI": "AI", "IA": "AI", "Logistique": "Logistique", "Magique": "Magique", "Perf": "Perf", "Diag": "Diag",
         "Météo": "Meteo", "Meteo": "Meteo", "Agriculture": "Agriculture", "Ennemis": "Ennemis", "Rival": "Rival", "Garderobe": "Garderobe",
         # noms anglais, depuis le renommage
         "Smarter Bricktrons": "AI", "Logistics": "Logistique", "Arcane": "Magique", "Performance": "Perf",
         "Diagnostics": "Diag", "Weather": "Meteo", "Farming": "Agriculture", "Enemies": "Ennemis", "Wardrobe": "Garderobe"}
RE_MOD_VERSION = re.compile(r"\b(" + "|".join(ALIAS) + r")\s+(\d+\.\d+(?:\.\d+)?)\b")


def fichier_journal(mod):
    return f"docs/changelog/{mod.lower()}.md"


def cle_version(v):
    return tuple(int(x) for x in v.split(".")) + (0,) * (3 - v.count(".") - 1)


def journal_du_mod(mod):
    """docs/changelog/<mod>.md : entrées de docs/CHANGELOG.md qui nomment le mod, de la plus récente à la plus ancienne."""
    texte = lire(RACINE / "docs" / "CHANGELOG.md")
    titres = list(re.finditer(r"^##\s+(.+)$", texte, re.M))
    entrees = []
    for i, m in enumerate(titres):
        titre = m.group(1).strip()
        versions = [v for nom, v in RE_MOD_VERSION.findall(titre) if ALIAS[nom] == mod]
        if not versions:
            continue
        fin = titres[i + 1].start() if i + 1 < len(titres) else len(texte)
        entrees.append((cle_version(versions[0]), i, titre, texte[m.end():fin].strip()))
    entrees.sort(key=lambda e: (e[0], -e[1]), reverse=True)   # version décroissante, ordre du fichier à égalité
    nom = NOM_AFFICHE[mod]
    l = [
        f"# Journal détaillé : {nom}",
        "",
        f"Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les",
        f"entrées dont le titre nomme {nom}) : ne pas la modifier à la main. Version actuelle : **{version_actuelle(mod)}**.",
        f"Résumé pour les joueurs : [CHANGELOG de publication](../../mods/{mod}/publication/CHANGELOG.md) ; versions et",
        f"liens « comparer » : [VERSIONS.md](../../VERSIONS.md#{ancre(mod)}).",
    ]
    if mod == "AI":
        l += ["", "Avant la 0.41.0, l'IA contenait aussi la brouette, les échelles, le cristal bleu et les portails, "
                  "repris depuis par Logistique et Magique."]
    for _, _, titre, corps in entrees:
        l += ["", f"## {titre}", ""]
        if corps:
            l.append(corps)
    return "\n".join(l).rstrip() + "\n"


def ancre(mod):
    return NOM_AFFICHE[mod].lower().replace(" ", "-")


def titres_journal():
    """Titres de docs/CHANGELOG.md : « ## Smarter Bricktrons 0.42.0 / Logistics 0.2.0 — titre » donne
    {("AI", "0.42.0"): "titre", ("Logistique", "0.2.0"): "titre"} (noms anglais ou anciens, par ALIAS)."""
    titres = {}
    for ligne in re.findall(r"^##\s+(.+)$", lire(RACINE / "docs" / "CHANGELOG.md"), re.M):
        versions, _, titre = ligne.partition("—")
        for nom, v in RE_MOD_VERSION.findall(versions):
            titres.setdefault((ALIAS[nom], v), titre.strip())
    return titres


def resume(mod, v, sous_titre, corps, journal):
    """Titre français de l'entrée de docs/CHANGELOG.md, sinon sous-titre ou rubriques du CHANGELOG de publication."""
    if journal.get((mod, v)):
        return journal[(mod, v)]
    if sous_titre:
        return sous_titre
    rubriques = re.findall(r"^###\s+(.+)$", corps, re.M)
    return ", ".join(r.strip() for r in rubriques) or "—"


def versions_md():
    l = [
        "# Versions des mods",
        "",
        "Page générée par `python outils/Generer-Versions.py` à partir des `Plugin.cs` et des `CHANGELOG.md` de",
        "publication : ne pas la modifier à la main.",
        "",
        "La branche `main` ne reçoit que des versions validées en jeu, par une pull request depuis `development`. À la",
        "fusion, chaque nouvelle version y reçoit un tag `<mod>-v<version>` : les liens « comparer » montrent tout ce qui a",
        "changé dans le dépôt entre deux versions d'un mod.",
        "",
        "| Mod | Version | Nécessite | Journaux | Présentation |",
        "|---|---|---|---|---|",
    ]
    v_ia = version_actuelle("AI")
    journal = titres_journal()
    for mod in MODS:
        v = version_actuelle(mod)
        dep = f"{NOM_AFFICHE['AI']} {v_ia} ou plus récente" if mod in DEPENDENT_DE_L_IA else "—"
        l.append(f"| [{NOM_AFFICHE[mod]}](#{ancre(mod)}) | [{v}]({DEPOT_GITHUB}/tree/{tag(mod, v)}) | {dep} "
                 f"| [joueurs](mods/{mod}/publication/CHANGELOG.md) · [détaillé]({fichier_journal(mod)}) | [README](mods/{mod}/publication/README.md) |")
    # Complete Pack : version de son manifest.json, tag pack-v<version>, pas de journal détaillé (badge en fin de ligne).
    avec_pack = (RACINE / source_version(PACK)).exists()  # absent d'une branche de sortie d'un seul mod
    v = version_actuelle(PACK) if avec_pack else None
    if avec_pack:
        l.append(f"| [{NOM_AFFICHE[PACK]}](#{ancre(PACK)}) | [{v}]({DEPOT_GITHUB}/tree/{tag(PACK, v)}) | mods publiés "
                 f"([composition](mods/{PACK}/composition.json)) | [joueurs](mods/{PACK}/publication/CHANGELOG.md) "
                 f"| [README](mods/{PACK}/publication/README.md) |")
    # Configuration Manager : version de son manifest.json (celle de la version amont), tag configmanager-v<version>.
    avec_cm = (RACINE / source_version(CM)).exists()
    if avec_cm:
        v = version_actuelle(CM)
        l.append(f"| [{NOM_AFFICHE[CM]}](#{ancre(CM)}) | [{v}]({DEPOT_GITHUB}/tree/{tag(CM, v)}) | — "
                 f"| [joueurs](mods/{CM}/publication/CHANGELOG.md) | [README](mods/{CM}/publication/README.md) |")
    for mod in MODS + ([PACK] if avec_pack else []) + ([CM] if avec_cm else []):
        entrees = entrees_changelog(mod)
        l += ["", f"## {NOM_AFFICHE[mod]}", "", "| Version | Contenu | Dans le dépôt |", "|---|---|---|"]
        for i, (v, sous_titre, corps) in enumerate(entrees):
            liens = [f"[tag]({DEPOT_GITHUB}/tree/{tag(mod, v)})"]
            if i + 1 < len(entrees):
                precedente = entrees[i + 1][0]
                liens.append(f"[comparer avec {precedente}]({DEPOT_GITHUB}/compare/{tag(mod, precedente)}...{tag(mod, v)})")
            l.append(f"| {v} | {resume(mod, v, sous_titre, corps, journal).replace('|', '/')} | {' · '.join(liens)} |")
    return "\n".join(l) + "\n"


def mods_publies():
    """Mods en ligne : « publie » vrai dans mods/Pack/composition.json, plus les exclus du pack (Diag). Les autres
    (Agriculture, Ennemis, Rival, Garde-robe) n'ont pas de badge tant qu'ils ne sont pas publiés."""
    compo = json.loads((RACINE / "mods" / "Pack" / "composition.json").read_text(encoding="utf-8"))
    publies = {m["dossier"] for m in compo["mods"] if m.get("publie")} | set(compo.get("exclus", {}))
    return [m for m in MODS if m in publies]


def badges():
    """Un badge par mod publié, puis celui du Complete Pack (s'il est présent sur la branche)."""
    mods = mods_publies() + [m for m in (PACK, CM) if (RACINE / source_version(m)).exists()]
    return " ".join(
        f"[![{NOM_AFFICHE[m]} {version_actuelle(m)}](https://img.shields.io/badge/{quote(NOM_AFFICHE[m])}-{version_actuelle(m)}-{COULEUR[m]})]"
        f"(VERSIONS.md#{ancre(m)})" for m in mods)


def readme_avec_badges(texte):
    bloc = f"{DEBUT_BADGES}\n{badges()}\n{FIN_BADGES}"
    if DEBUT_BADGES in texte:
        return re.sub(re.escape(DEBUT_BADGES) + r".*?" + re.escape(FIN_BADGES), lambda _: bloc, texte, flags=re.S)
    # Première fois : juste sous le titre du README.
    titre, reste = texte.split("\n", 1)
    return f"{titre}\n\n{bloc}\n{reste}"


def lire(p):
    return p.read_text(encoding="utf-8-sig").replace("\r\n", "\n") if p.is_file() else ""


def ecarts():
    """Liste des fichiers pas à jour, avec leur contenu attendu."""
    attendus = {RACINE / "VERSIONS.md": versions_md()}
    for mod in MODS:
        attendus[RACINE / fichier_journal(mod)] = journal_du_mod(mod)
    for nom in ("README.md", "README.fr.md"):  # README anglais (page d'accueil) et français : mêmes badges
        attendus[RACINE / nom] = readme_avec_badges(lire(RACINE / nom))
    return {p: t for p, t in attendus.items() if lire(p) != t}


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--verifier", action="store_true", help="ne rien écrire, code 1 si un fichier n'est pas à jour")
    args = p.parse_args()
    a_faire = ecarts()
    for chemin, texte in a_faire.items():
        nom = chemin.relative_to(RACINE).as_posix()
        if args.verifier:
            print(f"ERREUR : {nom} n'est pas à jour (python outils/Generer-Versions.py)")
        else:
            chemin.parent.mkdir(parents=True, exist_ok=True)
            with open(chemin, "w", encoding="utf-8", newline="\n") as fh:
                fh.write(texte)
            print(f"{nom} réécrit.")
    if not a_faire:
        print("VERSIONS.md, journaux par mod et badges des README à jour.")
    return 1 if (args.verifier and a_faire) else 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
