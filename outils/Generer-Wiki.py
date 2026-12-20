# -*- coding: utf-8 -*-
"""Pages de réglages du wiki GitHub (wiki/Settings-<Mod>.md et wiki/FR-Reglages-<Mod>.md), générées depuis le code.

Lit les appels Config.Bind(...) de mods/<Mod>/Plugin.cs pour chaque mod publié (versions_mods.mods_publies()) :
section, clé, valeur par défaut, plage acceptée et description française. Les descriptions anglaises viennent de
wiki/sources/reglages-en.json (clé "<Mod>/<Section>/<Clé>"), tenu à la main ; une clé sans traduction garde le texte
français et donne un avertissement. Le code des versions d'essai (#if CSR_ESSAI) est ignoré, comme dans les paquets.

    python outils/Generer-Wiki.py              écrit les pages de réglages
    python outils/Generer-Wiki.py --verifier   n'écrit rien ; code de sortie 1 si une page n'est pas à jour
    python outils/Generer-Wiki.py --publier    recopie wiki/*.md dans le dépôt du wiki GitHub et pousse
                                               (action publique : seulement avec l'accord de l'utilisateur ;
                                               normalement fait par .github/workflows/wiki.yml à la fusion)
"""
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import versions_mods as vm  # noqa: E402

RACINE = vm.RACINE
WIKI = RACINE / "wiki"
TRADUCTIONS = WIKI / "sources" / "reglages-en.json"

# Nom de chaque mod dans les noms de pages : (anglais, français). Pas d'accent dans les noms de fichiers.
NOM_PAGE = {"AI": ("AI", "IA"), "Logistique": ("Logistique", "Logistique"), "Magique": ("Magique", "Magique"),
            "Meteo": ("Meteo", "Meteo"), "Perf": ("Perf", "Perf"), "Diag": ("Diag", "Diag"),
            "Agriculture": ("Agriculture", "Agriculture"), "Ennemis": ("Ennemis", "Ennemis"),
            "Rival": ("Rival", "Rival"), "Garderobe": ("Garderobe", "Garderobe")}


def page_reglages(mod, francais):
    return ("FR-Reglages-" + NOM_PAGE[mod][1]) if francais else ("Settings-" + NOM_PAGE[mod][0])


def page_mod(mod, francais):
    return ("FR-Mod-" + NOM_PAGE[mod][1]) if francais else ("Mod-" + NOM_PAGE[mod][0])


# --------------------------------------------------------------------------- lecture du C#

def sans_essai(texte):
    """Retire les blocs #if CSR_ESSAI (garde leur #else) et garde les blocs #if !CSR_ESSAI : la compilation des paquets."""
    sortie, pile = [], []  # pile de booléens : la ligne courante est-elle compilée ?
    for ligne in texte.split("\n"):
        s = ligne.strip()
        if s.startswith("#if"):
            cond = s[3:].split("//")[0].strip()
            pile.append(cond != "CSR_ESSAI")  # « !CSR_ESSAI » et toute autre constante : compilé
            continue
        if s.startswith("#else"):
            pile[-1] = not pile[-1]
            continue
        if s.startswith("#endif"):
            pile.pop()
            continue
        if all(pile):
            sortie.append(ligne)
    return "\n".join(sortie)


def arguments(texte, debut):
    """Arguments de premier niveau de l'appel dont la parenthèse ouvrante est à texte[debut] ; (liste, fin)."""
    args, prof, i, courant = [], 0, debut + 1, []
    while i < len(texte):
        c = texte[i]
        if c == '"' or (c == "@" and texte[i + 1:i + 2] == '"'):
            verbatim = c == "@"
            j = i + (2 if verbatim else 1)
            while True:
                if texte[j] == "\\" and not verbatim:
                    j += 2
                    continue
                if texte[j] == '"':
                    if verbatim and texte[j + 1:j + 2] == '"':
                        j += 2
                        continue
                    break
                j += 1
            courant.append(texte[i:j + 1])
            i = j + 1
            continue
        if c == "/" and texte[i + 1:i + 2] == "/":
            i = texte.index("\n", i)
            continue
        if c in "([{":
            prof += 1
        elif c in ")]}":
            if prof == 0:
                args.append("".join(courant).strip())
                return args, i
            prof -= 1
        elif c == "," and prof == 0:
            args.append("".join(courant).strip())
            courant = []
            i += 1
            continue
        courant.append(c)
        i += 1
    raise ValueError("parenthèse non fermée")


RE_CHAINE = re.compile(r'@"(?:[^"]|"")*"|"(?:\\.|[^"\\])*"')
ECHAPPEMENTS = {"n": " ", "t": " ", '"': '"', "\\": "\\", "'": "'", "r": ""}


def valeur_entiere(expr, boucle):
    """Petite expression entière d'une boucle dépliée : « i », « i + 1 », « Tableau[i] », nombres, + et -."""
    e = expr.strip()
    while e.startswith("(") and e.endswith(")") and arguments(e, 0)[1] == len(e) - 1:
        e = e[1:-1].strip()
    termes = re.split(r"\s*([+-])\s*", e)
    total, signe = 0, 1
    for k, terme in enumerate(termes):
        if k % 2:
            signe = 1 if terme == "+" else -1
            continue
        m = re.fullmatch(r"(\w+)\s*\[\s*(\w+)\s*\]", terme)
        if re.fullmatch(r"\d+", terme):
            v = int(terme)
        elif terme == boucle["var"]:
            v = boucle["i"]
        elif m and m.group(1) in boucle["tableaux"] and m.group(2) == boucle["var"]:
            v = boucle["tableaux"][m.group(1)][boucle["i"]]
        else:
            raise ValueError("expression entière inconnue : " + expr[:60])
        total += signe * v
    return total


def valeur_chaine(expr, constantes, boucle=None):
    """Évalue une concaténation de chaînes littérales et de constantes (« "a" + B + "c" »).

    Dans une boucle dépliée (boucle = {"var", "i", "tableaux"}), accepte aussi « (i + 1) », « Tableau[i] » et remplace
    un appel de méthode qu'on ne sait pas évaluer (« Catalogue.Contenu(…) ») par « … »."""
    morceaux, reste = [], expr.strip()
    while reste:
        m = RE_CHAINE.match(reste)
        if m:
            lit = m.group(0)
            if lit.startswith("@"):
                morceaux.append(lit[2:-1].replace('""', '"'))
            else:
                morceaux.append(re.sub(r"\\(.)", lambda e: ECHAPPEMENTS.get(e.group(1), e.group(1)), lit[1:-1]))
            reste = reste[m.end():].lstrip()
        elif boucle is not None and reste.startswith("("):
            _, fin = arguments(reste, 0)
            morceaux.append(str(valeur_entiere(reste[:fin + 1], boucle)))
            reste = reste[fin + 1:].lstrip()
        else:
            m = re.match(r"[A-Za-z_][A-Za-z_0-9]*", reste)
            mt = re.match(r"(\w+)\s*\[\s*\w+\s*\]", reste)
            mc = re.match(r"[A-Za-z_][\w.]*\s*\(", reste)
            if m and m.group(0) in constantes:
                morceaux.append(constantes[m.group(0)])
                reste = reste[m.end():].lstrip()
            elif boucle is not None and mt and mt.group(1) in boucle["tableaux"]:
                morceaux.append(str(valeur_entiere(mt.group(0), boucle)))
                reste = reste[mt.end():].lstrip()
            elif boucle is not None and m and m.group(0) == boucle["var"]:
                morceaux.append(str(boucle["i"]))
                reste = reste[m.end():].lstrip()
            elif boucle is not None and mc:
                _, fin = arguments(reste, mc.end() - 1)
                morceaux.append("…")
                reste = reste[fin + 1:].lstrip()
            else:
                raise ValueError("expression de chaîne inconnue : " + reste[:60])
        if reste.startswith("+"):
            reste = reste[1:].lstrip()
        elif reste:
            raise ValueError("expression de chaîne inattendue : " + reste[:60])
    return "".join(morceaux)


def valeur_defaut(expr, constantes, boucle=None):
    """Valeur par défaut lisible : 6f -> 6, true, "texte", KeyCode.F8 -> F8, new KeyboardShortcut(KeyCode.F8) -> F8."""
    e = expr.strip()
    mt = re.fullmatch(r"(\w+)\s*\[\s*(\w+)\s*\]", e)
    if boucle is not None and mt and mt.group(1) in boucle["tableaux"]:
        return str(valeur_entiere(e, boucle))
    if RE_CHAINE.fullmatch(e) or e in constantes:
        return valeur_chaine(e, constantes)
    m = re.fullmatch(r"(-?\d+(?:\.\d+)?)[fFdDmM]?", e)
    if m:
        return m.group(1)
    m = re.fullmatch(r"new\s+KeyboardShortcut\s*\((.*)\)", e, re.S)
    if m:
        touches = [t.strip().split(".")[-1] for t in m.group(1).split(",") if t.strip()]
        return " + ".join(touches[1:] + touches[:1]) if touches else "(aucune)"
    if re.fullmatch(r"KeyboardShortcut\.Empty", e):
        return "(aucune)"
    m = re.fullmatch(r"[A-Za-z_][\w]*\.([A-Za-z_]\w*)", e)
    if m:
        return m.group(1)
    return e


def type_lisible(defaut_expr, valeur, francais):
    e = defaut_expr.strip()
    if re.fullmatch(r"\w+\s*\[\s*\w+\s*\]", e) and re.fullmatch(r"-?\d+", valeur):
        e = valeur  # élément d'un tableau d'entiers (boucle dépliée)
    if e in ("true", "false"):
        return "booléen" if francais else "boolean"
    if re.fullmatch(r"-?\d+(?:\.\d+)?[fFdD]", e) or re.fullmatch(r"-?\d+\.\d+", e):
        return "décimal" if francais else "decimal"
    if re.fullmatch(r"-?\d+", e):
        return "entier" if francais else "integer"
    if "KeyboardShortcut" in e:
        return "raccourci" if francais else "shortcut"
    if RE_CHAINE.fullmatch(e):
        return "texte" if francais else "text"
    return "liste" if francais else "choice"


def reglages(mod):
    """Liste de dict (section, cle, defaut, type_fr, type_en, plage, description) dans l'ordre du code."""
    texte = sans_essai((RACINE / "mods" / mod / "Plugin.cs").read_text(encoding="utf-8-sig").replace("\r\n", "\n"))
    constantes = {}
    for m in re.finditer(r'\bconst\s+string\s+(\w+)\s*=\s*((?:@"(?:[^"]|"")*"|"(?:\\.|[^"\\])*"|\s|\+|\w)+?);', texte):
        try:
            constantes[m.group(1)] = valeur_chaine(m.group(2), constantes)
        except ValueError:
            pass
    # Tableaux d'entiers initialisés dans le code (« int[] PrixDefaut = { 800, 2000 } ») : valeurs des boucles dépliées.
    tableaux = {m.group(1): [int(v) for v in re.findall(r"-?\d+", m.group(2))]
                for m in re.finditer(r"\bint\s*\[\]\s*(\w+)\s*=\s*(?:new\s+int\s*\[\s*\]\s*)?\{([^}]*)\}", texte)}
    resultat = []
    for m in re.finditer(r"\bConfig\.Bind\s*(?:<[^>]*>)?\s*\(", texte):
        args, _ = arguments(texte, m.end() - 1)
        if len(args) < 4:
            raise ValueError(f"{mod} : Config.Bind à {len(args)} arguments (ligne {texte[:m.start()].count(chr(10)) + 1})")
        # Clé construite dans une boucle simple (« for (int i = 0; i < T.Length; i++) T[i] = Config.Bind(…, "Prix" + (i + 1), D[i], …) ») :
        # la boucle est dépliée, une ligne par valeur de i. Le nombre de tours vient du tableau d'entiers de la valeur par
        # défaut (ou de la borne si c'est un nombre).
        avant = texte[max(0, m.start() - 300):m.start()]
        mb = re.search(r"for\s*\(\s*int\s+(\w+)\s*=\s*0\s*;\s*\1\s*<\s*([\w.]+)\s*;\s*\1\s*\+\+\s*\)\s*"
                       r"(?:\{\s*)?\w+\s*\[\s*\1\s*\]\s*=\s*$", avant)
        tours = [None]
        if mb:
            var, borne = mb.group(1), mb.group(2)
            md_ = re.fullmatch(r"(\w+)\s*\[\s*" + var + r"\s*\]", args[2].strip())
            if re.fullmatch(r"\d+", borne):
                n = int(borne)
            elif md_ and md_.group(1) in tableaux:
                n = len(tableaux[md_.group(1)])
            else:
                raise ValueError(f"{mod} : nombre de tours inconnu pour la boucle de la ligne "
                                 f"{texte[:m.start()].count(chr(10)) + 1}")
            tours = [{"var": var, "i": i, "tableaux": tableaux} for i in range(n)]
        for boucle in tours:
            section, cle = valeur_chaine(args[0], constantes, boucle), valeur_chaine(args[1], constantes, boucle)
            desc, plage = args[3], ""
            md = re.match(r"new\s+ConfigDescription\s*\(", desc)
            if md:
                sous, _ = arguments(desc, md.end() - 1)
                desc = sous[0]
                for s in sous[1:]:
                    mr = re.match(r"new\s+AcceptableValueRange\s*<\w+>\s*\((.*)\)\s*$", s, re.S)
                    ml = re.match(r"new\s+AcceptableValueList\s*<\w+>\s*\((.*)\)\s*$", s, re.S)
                    if mr:
                        bornes = [valeur_defaut(b, constantes) for b in arguments("(" + mr.group(1) + ")", 0)[0]]
                        plage = f"{bornes[0]} – {bornes[1]}"
                    elif ml:
                        plage = ", ".join(valeur_defaut(b, constantes) for b in arguments("(" + ml.group(1) + ")", 0)[0])
            valeur = valeur_defaut(args[2], constantes, boucle)
            resultat.append({"section": section, "cle": cle, "defaut": valeur,
                             "type_fr": type_lisible(args[2], valeur, True), "type_en": type_lisible(args[2], valeur, False),
                             "plage": plage, "description": " ".join(valeur_chaine(desc, constantes, boucle).split())})
    return resultat


# --------------------------------------------------------------------------- écriture des pages

def cellule(t):
    return (t or "").replace("|", "\\|").replace("\n", " ")


def contenu_page(mod, liste, traductions, francais, avertissements):
    version = vm.version_actuelle(mod)
    nom = vm.NOM_ANGLAIS[mod]  # noms anglais dans les deux langues depuis le renommage
    autre = page_reglages(mod, not francais)
    l = []
    if francais:
        l += [f"[[English|{autre}]] · **Français**", "",
              f"# Réglages — {nom} {version}", "",
              f"<!-- Page générée par outils/Generer-Wiki.py depuis mods/{mod}/Plugin.cs ({mod} {version}) : ne pas modifier à la main. -->",
              "",
              f"Mod : [[{nom}|{page_mod(mod, True)}]]", "",
              "Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier "
              f"`BepInEx/config/fr.kiwisavage.castlestoryrework.{mod.lower()}.cfg`. La plupart s'appliquent tout de suite. "
              "Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».", ""]
    else:
        l += [f"**English** · [[Français|{autre}]]", "",
              f"# Settings — {nom} {version}", "",
              f"<!-- Page generated by outils/Generer-Wiki.py from mods/{mod}/Plugin.cs ({mod} {version}): do not edit by hand. -->",
              "",
              f"Mod: [[{nom}|{page_mod(mod, False)}]]", "",
              "Change these settings in game with **F1** (configuration menu), or in "
              f"`BepInEx/config/fr.kiwisavage.castlestoryrework.{mod.lower()}.cfg`. Most of them apply immediately. "
              "Sections and keys keep their French names, as they appear in the file; the F1 menu shows them in French "
              "too. Descriptions give the original game's value; \"0\" or \"-1\" often means \"off\".", ""]
    sections = []
    for r in liste:
        if r["section"] not in sections:
            sections.append(r["section"])
    for s in sections:
        l += [f"## {s}", ""]
        if francais:
            l += ["| Clé | Type | Défaut | Plage | Description |", "|---|---|---|---|---|"]
        else:
            l += ["| Key | Type | Default | Range | Description |", "|---|---|---|---|---|"]
        for r in (x for x in liste if x["section"] == s):
            desc = r["description"]
            if not francais:
                cle_tr = f"{mod}/{s}/{r['cle']}"
                if cle_tr in traductions:
                    desc = traductions[cle_tr]
                else:
                    avertissements.append(f"{cle_tr} : pas de description anglaise (texte français gardé)")
            defaut = r["defaut"] if francais or r["defaut"] != "(aucune)" else "(none)"
            l.append(f"| `{cellule(r['cle'])}` | {r['type_fr'] if francais else r['type_en']} | `{cellule(defaut)}` "
                     f"| {cellule(r['plage'])} | {cellule(desc)} |")
        l.append("")
    return "\n".join(l)


def pages_attendues():
    """{nom de fichier: contenu} des pages de réglages, plus les avertissements."""
    traductions = json.loads(TRADUCTIONS.read_text(encoding="utf-8")) if TRADUCTIONS.exists() else {}
    traductions = {k: v for k, v in traductions.items() if not k.startswith("_")}
    pages, avertissements, connues = {}, [], set()
    for mod in vm.mods_publies():
        liste = reglages(mod)
        for r in liste:
            connues.add(f"{mod}/{r['section']}/{r['cle']}")
        for fr in (False, True):
            pages[page_reglages(mod, fr) + ".md"] = contenu_page(mod, liste, traductions, fr, avertissements)
    for k in sorted(set(traductions) - connues):
        avertissements.append(f"{k} : traduction d'un réglage qui n'existe plus (à retirer de {TRADUCTIONS.name})")
    return pages, avertissements


def publier():
    """Recopie wiki/*.md dans <dépôt>.wiki.git et pousse (même travail que .github/workflows/wiki.yml)."""
    with tempfile.TemporaryDirectory() as tmp:
        dest = Path(tmp) / "wiki"
        vm.git("clone", "--depth", "1", vm.DEPOT_GITHUB + ".wiki.git", str(dest))
        for f in dest.glob("*.md"):
            f.unlink()
        for f in WIKI.glob("*.md"):
            shutil.copy2(f, dest / f.name)
        g = ["git", "-c", "safe.directory=*", "-C", str(dest)]
        subprocess.run(g + ["add", "-A"], check=True)
        if subprocess.run(g + ["diff", "--cached", "--quiet"]).returncode == 0:
            print("Wiki déjà à jour.")
            return
        subprocess.run(g + ["-c", "user.name=KiwiSavage", "-c",
                            "user.email=125923682+KiwiSavage@users.noreply.github.com",
                            "commit", "-q", "-m", "Wiki : pages recopiées depuis wiki/ du dépôt"], check=True)
        subprocess.run(g + ["push", "-q"], check=True)
        print("Wiki publié.")


def ecarts():
    """Pages de réglages absentes ou pas à jour (pour outils/Verifier-Depot.py) : liste de noms de fichiers."""
    pages, _ = pages_attendues()
    return [nom for nom, contenu in pages.items()
            if not (WIKI / nom).exists() or (WIKI / nom).read_text(encoding="utf-8").replace("\r\n", "\n") != contenu + "\n"]


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    if "--publier" in sys.argv:
        publier()
        return 0
    verifier = "--verifier" in sys.argv
    pages, avertissements = pages_attendues()
    perimees = []
    for nom, contenu in pages.items():
        f = WIKI / nom
        actuel = f.read_text(encoding="utf-8").replace("\r\n", "\n") if f.exists() else None
        if actuel != contenu + "\n":
            perimees.append(nom)
            if not verifier:
                f.parent.mkdir(parents=True, exist_ok=True)
                f.write_text(contenu + "\n", encoding="utf-8", newline="\n")
    for a in avertissements:
        print("Avertissement : " + a)
    if verifier:
        for nom in perimees:
            print(f"Pas à jour : wiki/{nom} (relancer python outils/Generer-Wiki.py)")
        return 1 if perimees else 0
    print(f"{len(pages)} pages de réglages ; {len(perimees)} réécrite(s) ; {len(avertissements)} avertissement(s).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
