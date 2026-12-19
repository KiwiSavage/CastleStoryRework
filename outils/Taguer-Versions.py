# -*- coding: utf-8 -*-
"""Pose les tags <mod>-v<version> (et pack-v<version> du Complete Pack) sur la branche main (lancé par .github/workflows/tags.yml à chaque fusion).

  python outils/Taguer-Versions.py              # simulation : affiche les tags qui manquent, ne crée rien
  python outils/Taguer-Versions.py --pousser    # crée les tags annotés et les pousse sur origin

Parcourt l'historique « first-parent » de la référence (HEAD par défaut, --ref pour une autre) du plus ancien au plus
récent, et pose chaque tag sur le premier commit où la version apparaît dans mods/<Mod>/Plugin.cs. Sur main, ce
premier commit est le commit de fusion de la pull request. Pour le Complete Pack, la version est celle de
mods/Pack/publication/manifest.json. Seules les versions qui ont une entrée « ## <version> » dans
mods/<Mod>/publication/CHANGELOG.md sont taguées (pas les versions internes d'avant la publication), et seulement
pour les mods publiés (« publie » vrai dans mods/Pack/composition.json, ou « exclus » du pack comme Diag).
Un tag qui existe déjà n'est jamais déplacé.
"""
import argparse
import sys

from versions_mods import CM, NOM_AFFICHE, PACK, RACINE, entrees_changelog, git, mods_publies, tag, version_au_commit


def tags_manquants(ref):
    existants = set((git("tag", "--list") or "").split())
    # le Complete Pack (tag pack-v<version>, version lue dans son manifest.json), seulement s'il est présent
    avec_pack = (RACINE / "mods" / PACK / "publication" / "CHANGELOG.md").exists()
    # seuls les mods publiés (composition.json : « publie » vrai, ou publiés hors du pack comme Diag)
    paquets = mods_publies() + ([PACK] if avec_pack else [])
    # le Configuration Manager (tag configmanager-v<version>), publié seul sur Thunderstore
    if (RACINE / "mods" / CM / "publication" / "CHANGELOG.md").exists():
        paquets.append(CM)
    changelogs = {m: {v: (st, corps) for v, st, corps in entrees_changelog(m)} for m in paquets}
    vus = set()
    a_creer = []
    for commit in git("rev-list", "--first-parent", "--reverse", ref).split():
        for mod in paquets:
            v = version_au_commit(mod, commit)
            if not v or (mod, v) in vus:
                continue
            vus.add((mod, v))
            if v in changelogs[mod] and tag(mod, v) not in existants:
                a_creer.append((mod, v, commit, changelogs[mod][v]))
    return a_creer


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--ref", default="HEAD", help="branche ou commit à parcourir (HEAD par défaut)")
    p.add_argument("--pousser", action="store_true", help="créer les tags et les pousser sur origin")
    args = p.parse_args()

    a_creer = tags_manquants(args.ref)
    if not a_creer:
        print("Aucun tag à créer.")
        return 0
    for mod, v, commit, (sous_titre, corps) in a_creer:
        nom = tag(mod, v)
        titre = f"{NOM_AFFICHE[mod]} {v}" + (f" — {sous_titre}" if sous_titre else "")
        print(f"{'Création' if args.pousser else 'À créer'} : {nom} sur {commit[:7]} ({titre})")
        if args.pousser:
            git("tag", "-a", nom, commit, "-m", titre + "\n\n" + corps)
    if args.pousser:
        # Un par un : GitHub refuse au jeton du workflow (GITHUB_TOKEN, sans permission « workflows ») un tag posé sur
        # un commit qui modifie .github/workflows/ ; les autres tags passent quand même.
        refuses = []
        for mod, v, _, _ in a_creer:
            nom = tag(mod, v)
            try:
                git("push", "origin", nom)
            except RuntimeError as e:
                print(f"Refusé : {nom}\n  {e}")
                git("tag", "-d", nom)
                refuses.append(nom)
        print(f"{len(a_creer) - len(refuses)} tag(s) poussé(s).")
        if refuses:
            print("::error::Tags refusés : " + ", ".join(refuses) + ". Si le commit modifie un workflow, les poser "
                  "depuis un poste dont le jeton a la portée « workflow » : git fetch origin --tags, puis "
                  "python outils/Taguer-Versions.py --ref origin/main --pousser")
            return 1
    else:
        print("Simulation : rien n'est créé (--pousser pour créer et pousser).")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
