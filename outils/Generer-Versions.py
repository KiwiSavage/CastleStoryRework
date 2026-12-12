# -*- coding: utf-8 -*-
"""Génère VERSIONS.md (versions et historique des mods) et les badges de version des README (README.md anglais, README.fr.md).

  python outils/Generer-Versions.py             # réécrit VERSIONS.md et les badges des README
  python outils/Generer-Versions.py --verifier  # code 1 s'ils ne sont pas à jour (utilisé par Verifier-Depot.py)

Sources : la constante Version de mods/<Mod>/Plugin.cs et les titres « ## <version> » de
mods/<Mod>/publication/CHANGELOG.md. Le résultat ne dépend que des fichiers (ni date ni état de GitHub).
"""
import argparse
import re
import sys

from versions_mods import (DEPENDENT_DE_L_IA, DEPOT_GITHUB, MODS, NOM_AFFICHE, RACINE, entrees_changelog, tag,
                           version_actuelle)

COULEUR = {"AI": "2f6fb3", "Logistique": "a0703c", "Magique": "7b3fb3", "Perf": "2e8b57", "Diag": "6c757d"}
DEBUT_BADGES, FIN_BADGES = "<!-- versions:debut -->", "<!-- versions:fin -->"


def ancre(mod):
    return NOM_AFFICHE[mod].lower()


def titres_journal():
    """Titres de docs/CHANGELOG.md : « ## AI 0.41.0 / Logistique 0.1.0 — titre » donne {("AI", "0.41.0"): "titre"}."""
    titres = {}
    for ligne in re.findall(r"^##\s+(.+)$", lire(RACINE / "docs" / "CHANGELOG.md"), re.M):
        versions, _, titre = ligne.partition("—")
        for mod, v in re.findall(r"(\w+)\s+(\d+\.\d+\.\d+)", versions):
            titres.setdefault((mod, v), titre.strip())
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
        "| Mod | Version | Nécessite | Journal | Présentation |",
        "|---|---|---|---|---|",
    ]
    v_ia = version_actuelle("AI")
    journal = titres_journal()
    for mod in MODS:
        v = version_actuelle(mod)
        dep = f"IA {v_ia} ou plus récente" if mod in DEPENDENT_DE_L_IA else "—"
        l.append(f"| [{NOM_AFFICHE[mod]}](#{ancre(mod)}) | [{v}]({DEPOT_GITHUB}/tree/{tag(mod, v)}) | {dep} "
                 f"| [CHANGELOG](mods/{mod}/publication/CHANGELOG.md) | [README](mods/{mod}/publication/README.md) |")
    for mod in MODS:
        entrees = entrees_changelog(mod)
        l += ["", f"## {NOM_AFFICHE[mod]}", "", "| Version | Contenu | Dans le dépôt |", "|---|---|---|"]
        for i, (v, sous_titre, corps) in enumerate(entrees):
            liens = [f"[tag]({DEPOT_GITHUB}/tree/{tag(mod, v)})"]
            if i + 1 < len(entrees):
                precedente = entrees[i + 1][0]
                liens.append(f"[comparer avec {precedente}]({DEPOT_GITHUB}/compare/{tag(mod, precedente)}...{tag(mod, v)})")
            l.append(f"| {v} | {resume(mod, v, sous_titre, corps, journal).replace('|', '/')} | {' · '.join(liens)} |")
    return "\n".join(l) + "\n"


def badges():
    return " ".join(
        f"[![{NOM_AFFICHE[m]} {version_actuelle(m)}](https://img.shields.io/badge/{NOM_AFFICHE[m]}-{version_actuelle(m)}-{COULEUR[m]})]"
        f"(VERSIONS.md#{ancre(m)})" for m in MODS)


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
            with open(chemin, "w", encoding="utf-8", newline="\n") as fh:
                fh.write(texte)
            print(f"{nom} réécrit.")
    if not a_faire:
        print("VERSIONS.md et badges des README à jour.")
    return 1 if (args.verifier and a_faire) else 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
