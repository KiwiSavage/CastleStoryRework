# -*- coding: utf-8 -*-
"""Vérifications du dépôt, sans le jeu (lancées par .github/workflows/verifications.yml, et en local) :

  python outils/Verifier-Depot.py

1. Aucun fichier du jeu ni code décompilé suivi par git (DLL, EXE, assets, Lua hors liste blanche…).
2. Cohérence des paquets de chaque mod : Plugin.cs (Version) = manifest.json = première entrée du CHANGELOG.md ;
   manifest conforme à Thunderstore ; icon.png en 256x256 ; dépendance de Logistique et Magique à l'IA.
   Complete Pack (mods/Pack) : dépendances du manifest = BepInEx + mods publiés de composition.json à leur Plugin.Version,
   version du manifest en tête de son CHANGELOG.md, tableau du README à jour.
3. Forme des fichiers de superpositions (mods/*/Superpositions/remplacements.txt), comme les lit Superpositions.cs,
   et taille des ancres (« < ») : de courts extraits seulement.
4. Syntaxe des fichiers JSON et Python.
5. VERSIONS.md et badges du README à jour (outils/Generer-Versions.py).
6. Avec --base <réf> (pull request vers main, push sur development) : chaque mod modifié depuis <réf> (mods/<Mod>/ ou
   mods/Commun/, sauf Diag pour Commun seul) a une version plus grande qu'à <réf>, sans tag existant, et une entrée dans docs/CHANGELOG.md ;
   aucune version ne baisse. Une version par cycle : voir « Branches et versions » dans CLAUDE.md.

  python outils/Verifier-Depot.py --base origin/main

Code de sortie 1 s'il y a au moins une erreur. Bibliothèque standard seulement.
"""
import argparse
import ast
import importlib.util
import json
import re
import struct
import subprocess
import sys
from pathlib import Path

RACINE = Path(__file__).resolve().parent.parent
MODS = [m for m in ["AI", "Logistique", "Magique", "Perf", "Diag", "Meteo", "Agriculture", "Ennemis", "Rival", "Garderobe"]
        if (RACINE / "mods" / m / "Plugin.cs").exists()]  # branche de sortie : seuls les mods présents
# Outil de dépannage (décision du 13/12/2026) : republié seulement quand ses propres fichiers changent ; un changement de
# mods/Commun/ seul ne l'oblige pas à changer de version (simple avertissement).
COMMUN_FACULTATIF = {"Diag"}
DEPENDENT_DE_L_IA = ["Logistique", "Magique", "Agriculture", "Ennemis", "Rival", "Garderobe"]
sys.path.insert(0, str(RACINE / "outils"))
import versions_mods  # noqa: E402  (noms anglais publics : paquets, DLL, tags)
NOM_THUNDERSTORE = {m: versions_mods.paquet(m) for m in MODS}
DEP_IA = f"KiwiSavage-{versions_mods.paquet('AI')}-"

# Extensions qui ne doivent jamais être dans le dépôt (binaires et assets du jeu).
EXTENSIONS_INTERDITES = {
    ".dll", ".exe", ".pdb", ".mdb", ".so", ".assets", ".ress", ".resource", ".unity3d", ".bundle",
    ".ogg", ".wav", ".mp3", ".bank", ".fsb", ".orig",
}
# Dossiers interdits (n'importe où dans le chemin).
DOSSIERS_INTERDITS = {"decompiled", "original", "work", "partage", "dist", "bin", "obj", "backup"}
# Les seuls scripts Lua autorisés : écrits pour le projet (infobulles et panneau de coût ajoutés en mémoire par Magique).
LUA_AUTORISES = {
    "mods/Magique/Superpositions/fichiers/Info/Lua/LUI/Article/Tooltip/Task_Quarry_KeepBlueCrystal.lua",
    "mods/Magique/Superpositions/fichiers/Info/Lua/LUI/Article/Tooltip/Task_Tunnel_KeepBlueCrystal.lua",
    "mods/Magique/Superpositions/fichiers/Info/Lua/LUI/Article/Panel/Panel_CsrCout.lua",
    "mods/Magique/Superpositions/fichiers/Info/Lua/LUI/Article/Tooltip/Structure_CsrFournaiseMagique.lua",
    "mods/Magique/Superpositions/fichiers/Info/Lua/LUI/Article/Tooltip/Structure_CsrPortail.lua",
}
TAILLE_MAX = 2 * 1024 * 1024          # au-delà, un fichier suivi est suspect
TAILLE_CAPTURE_MAX = 600 * 1024     # images de docs/captures (JPEG ~1600 px)
TAILLE_GIF_MAX = 2 * 1024 * 1024 - 1024  # GIF animés de docs/captures (~6 s, 480 px)
ANCRE_MAX_LIGNES = 40                 # lignes « < » par bloc de superposition
ANCRE_MAX_TOTAL = 400                 # lignes « < » par fichier remplacements.txt

erreurs = []


def erreur(msg):
    erreurs.append(msg)
    print("ERREUR : " + msg)


def avertir(msg):
    print("AVERTISSEMENT : " + msg)


def lire(p):
    return p.read_text(encoding="utf-8-sig")


def version_tuple(v):
    return tuple(int(x) for x in v.split("."))


# ---------------------------------------------------------------- 1. fichiers suivis
def fichiers_suivis():
    sortie = subprocess.run(["git", "-c", "safe.directory=*", "ls-files", "-z"], cwd=RACINE,
                            capture_output=True, check=True).stdout
    return [f for f in sortie.decode("utf-8").split("\0") if f]


def verifier_fichiers(suivis):
    print("== Fichiers du jeu")
    for f in suivis:
        p = Path(f)
        ext = p.suffix.lower()
        parties = {x.lower() for x in p.parts[:-1]}
        if ext in EXTENSIONS_INTERDITES:
            erreur(f"{f} : extension {ext} interdite dans le dépôt")
        if parties & DOSSIERS_INTERDITS:
            erreur(f"{f} : dossier interdit ({', '.join(sorted(parties & DOSSIERS_INTERDITS))})")
        if ext == ".lua" and f not in LUA_AUTORISES:
            erreur(f"{f} : script Lua hors de la liste blanche (fichier du jeu ?)")
        if "/Superpositions/fichiers/" in f and ext not in {".lua", ".json", ".png"}:
            erreur(f"{f} : type de fichier inattendu dans Superpositions/fichiers")
        chemin = RACINE / f
        if f.startswith("docs/captures/") and p.name != "README.md":
            if ext not in {".jpg", ".png", ".gif"}:
                erreur(f"{f} : capture attendue en .jpg, .png ou .gif")
            else:
                limite = TAILLE_GIF_MAX if ext == ".gif" else TAILLE_CAPTURE_MAX
                if chemin.is_file() and chemin.stat().st_size > limite:
                    erreur(f"{f} : {chemin.stat().st_size // 1024} Kio, capture trop lourde "
                           f"(max {limite // 1024} Kio, à recompresser avec outils/Convertir-Capture.py)")
        if chemin.is_file() and chemin.stat().st_size > TAILLE_MAX:
            erreur(f"{f} : {chemin.stat().st_size // 1024} Kio, fichier trop gros pour ce dépôt")


# ---------------------------------------------------------------- 2. paquets
def taille_png(p):
    with open(p, "rb") as fh:
        tete = fh.read(24)
    if tete[:8] != b"\x89PNG\r\n\x1a\n" or tete[12:16] != b"IHDR":
        return None
    return struct.unpack(">II", tete[16:24])


def version_plugin(mod):
    texte = lire(RACINE / "mods" / mod / "Plugin.cs")
    m = re.search(r'const\s+string\s+Version\s*=\s*"([^"]+)"', texte)
    return (m.group(1) if m else None), texte


def verifier_paquets():
    print("== Paquets")
    version_ia, _ = version_plugin("AI")
    for mod in MODS:
        pub = RACINE / "mods" / mod / "publication"
        version, plugin = version_plugin(mod)
        if not version:
            erreur(f"{mod} : constante Version introuvable dans Plugin.cs")
            continue
        print(f"  {mod} {version}")
        if not re.fullmatch(r"\d+\.\d+\.\d+", version):
            erreur(f"{mod} : version « {version} » pas au format X.Y.Z")
            continue

        # Liens vers les pages des mods : Thunderstore dans le README (Construire-Paquets.ps1 les change en pages
        # Nexus pour la description Nexus), pour que chaque joueur reste sur sa plateforme.
        if re.search(r"nexusmods\.com/castlestory/mods/\d", lire(pub / "README.md")):
            avertir(f"{mod} : le README lie une page Nexus de mod ; lier la page Thunderstore (convertie pour Nexus)")

        # manifest.json
        try:
            man = json.loads(lire(pub / "manifest.json"))
        except Exception as e:
            erreur(f"{mod} : manifest.json illisible ({e})")
            man = {}
        csproj = RACINE / "mods" / mod / f"CastleStoryRework.{mod}.csproj"
        if csproj.is_file():
            nom_asm = re.search(r"<AssemblyName>([^<]+)</AssemblyName>", lire(csproj))
            if not nom_asm or nom_asm.group(1) + ".dll" != versions_mods.nom_dll(mod):
                erreur(f"{mod} : AssemblyName « {nom_asm.group(1) if nom_asm else '?'} » dans {csproj.name}, "
                       f"attendu « {versions_mods.nom_dll(mod)[:-4]} »")
        if man:
            if man.get("name") != NOM_THUNDERSTORE[mod]:
                erreur(f"{mod} : name « {man.get('name')} », attendu « {NOM_THUNDERSTORE[mod]} »")
            if man.get("version_number") != version:
                erreur(f"{mod} : manifest.json en {man.get('version_number')}, Plugin.cs en {version}")
            desc = man.get("description") or ""
            if not desc or len(desc) > 250:
                erreur(f"{mod} : description de {len(desc)} caractères (1 à 250)")
            if not str(man.get("website_url", "")).startswith("https://"):
                erreur(f"{mod} : website_url absent ou pas en https")
            deps = man.get("dependencies")
            if not isinstance(deps, list):
                erreur(f"{mod} : dependencies doit être une liste")
                deps = []
            for d in deps:
                if not re.fullmatch(r"[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+", str(d)):
                    erreur(f"{mod} : dépendance « {d} » pas au format Équipe-Nom-X.Y.Z")
            if not any(str(d).startswith("BepInEx-BepInExPack-") for d in deps):
                erreur(f"{mod} : dépendance BepInEx-BepInExPack absente")
            if mod in DEPENDENT_DE_L_IA:
                # Une dépendance plus ancienne reste valable : un mod non republié garde celle de sa sortie.
                ia_deps = [str(d)[len(DEP_IA):] for d in deps if str(d).startswith(DEP_IA)]
                if not ia_deps:
                    erreur(f"{mod} : le manifest doit dépendre de {DEP_IA}<version>")
                elif version_ia and version_tuple(ia_deps[0]) > version_tuple(version_ia):
                    erreur(f"{mod} : le manifest dépend de l'IA {ia_deps[0]}, plus récente que {version_ia}")
                m = re.search(r'BepInDependency\(\s*CastleStoryRework\.AI\.Plugin\.Guid\s*,\s*"([^"]+)"', plugin)
                if not m:
                    erreur(f"{mod} : [BepInDependency(CastleStoryRework.AI.Plugin.Guid, \"<version>\")] absent de Plugin.cs")
                elif version_ia and version_tuple(m.group(1)) > version_tuple(version_ia):
                    erreur(f"{mod} : exige l'IA {m.group(1)}, plus récente que l'IA du dépôt ({version_ia})")

        # CHANGELOG.md : première entrée « ## <version> »
        try:
            titres = re.findall(r"^##\s+(\S+)", lire(pub / "CHANGELOG.md"), re.M)
            if not titres or titres[0] != version:
                erreur(f"{mod} : la première entrée du CHANGELOG.md est « {titres[0] if titres else '?'} », attendu {version}")
        except FileNotFoundError:
            erreur(f"{mod} : publication/CHANGELOG.md absent")

        if not (pub / "README.md").is_file():
            erreur(f"{mod} : publication/README.md absent")
        icone = pub / "icon.png"
        if not icone.is_file():
            erreur(f"{mod} : publication/icon.png absent")
        elif taille_png(icone) != (256, 256):
            erreur(f"{mod} : icon.png en {taille_png(icone)}, attendu 256x256")


# ---------------------------------------------------------------- 2 bis. Complete Pack
def verifier_anciennes_dll():
    """mods/Commun/Rapport.cs (AnciennesDll) avertit en jeu des DLL d'avant le renommage : même liste que versions_mods."""
    texte = lire(RACINE / "mods" / "Commun" / "Rapport.cs")
    bloc = re.search(r"AnciennesDll\s*=\s*\{(.*?)\}", texte, re.S)
    trouvees = set(re.findall(r'"([^"]+)"', bloc.group(1))) if bloc else set()
    attendues = {n.lower() for n in versions_mods.ANCIENNE_DLL.values()}
    if trouvees != attendues:
        erreur("mods/Commun/Rapport.cs, AnciennesDll ne correspond pas à versions_mods.ANCIENNE_DLL : "
               f"en trop {sorted(trouvees - attendues)}, manquantes {sorted(attendues - trouvees)}")


def verifier_pack():
    """mods/Pack : manifest sans DLL dont les dépendances suivent les Plugin.Version des mods publiés de
    composition.json ; version du manifest = première entrée de son CHANGELOG.md ; README à jour."""
    print("== Complete Pack")
    dossier = RACINE / "mods" / "Pack"
    pub = dossier / "publication"
    if not dossier.is_dir():
        return
    try:
        compo = json.loads(lire(dossier / "composition.json"))
        man = json.loads(lire(pub / "manifest.json"))
    except Exception as e:
        erreur(f"Pack : composition.json ou manifest.json illisible ({e})")
        return
    version = man.get("version_number") or ""
    print(f"  Pack {version}")
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        erreur(f"Pack : version « {version} » pas au format X.Y.Z")
    if man.get("name") != compo.get("paquet"):
        erreur(f"Pack : name « {man.get('name')} », attendu « {compo.get('paquet')} » (composition.json)")
    desc = man.get("description") or ""
    if not desc or len(desc) > 250:
        erreur(f"Pack : description de {len(desc)} caractères (1 à 250)")
    if not str(man.get("website_url", "")).startswith("https://"):
        erreur("Pack : website_url absent ou pas en https")
    deps = man.get("dependencies") if isinstance(man.get("dependencies"), list) else []
    equipe = compo.get("equipe", "KiwiSavage")
    attendues = [compo.get("bepinex")]
    absents = []
    for m in compo.get("mods", []):
        if m.get("dossier") in compo.get("exclus", {}):
            erreur(f"Pack : {m.get('dossier')} est à la fois dans mods et dans exclus (composition.json)")
        if m.get("dossier") not in MODS:
            erreur(f"Pack : mod inconnu « {m.get('dossier')} » dans composition.json")
            continue
        v, _ = version_plugin(m["dossier"])
        if m.get("paquet") != versions_mods.paquet(m["dossier"]) or m.get("dll") != versions_mods.nom_dll(m["dossier"]):
            erreur(f"Pack : {m['dossier']} : paquet « {m.get('paquet')} » / dll « {m.get('dll')} » dans composition.json, "
                   f"attendu « {versions_mods.paquet(m['dossier'])} » / « {versions_mods.nom_dll(m['dossier'])} » "
                   f"(outils/versions_mods.py)")
        if m.get("publie"):
            attendues.append(f"{equipe}-{m['paquet']}-{v}")
        else:
            absents.append(m["paquet"])
    # Configuration Manager publié seul sur Thunderstore : dépendance du pack seulement si dependance_pack est vrai
    # (faux depuis le pack 0.3.2 : paquet rejeté par la modération Thunderstore).
    cm = compo.get("configmanager") or {}
    if cm.get("thunderstore") and cm.get("dependance_pack"):
        try:
            v_cm = json.loads(lire(RACINE / "mods" / "ConfigManager" / "publication" / "manifest.json"))["version_number"]
            attendues.append(f"{equipe}-{cm['thunderstore']}-{v_cm}")
        except Exception as e:
            erreur(f"Pack : version du Configuration Manager illisible ({e})")
    manquants = [d for d in attendues if d not in deps]
    en_trop = [d for d in deps if d not in attendues]
    for d in manquants:
        erreur(f"Pack : dépendance « {d} » absente du manifest (versions des Plugin.cs des mods publiés)")
    for d in en_trop:
        erreur(f"Pack : dépendance « {d} » inattendue (version périmée, mod non publié ou hors composition.json)")
    if absents:
        print(f"  non publiés, hors du pack jusqu'à leur publication : {', '.join(absents)}")
    for m in MODS:
        if m not in {x.get("dossier") for x in compo.get("mods", [])} and m not in compo.get("exclus", {}):
            erreur(f"Pack : {m} n'est ni dans mods ni dans exclus de composition.json")
    try:
        titres = re.findall(r"^##\s+(\S+)", lire(pub / "CHANGELOG.md"), re.M)
        if not titres or titres[0] != version:
            erreur(f"Pack : la première entrée du CHANGELOG.md est « {titres[0] if titres else '?'} », attendu {version}")
    except FileNotFoundError:
        erreur("Pack : publication/CHANGELOG.md absent")
    try:
        readme = lire(pub / "README.md")
        for m in compo.get("mods", []):
            if m.get("publie") and m.get("dossier") in MODS:
                v, _ = version_plugin(m["dossier"])
                if not re.search(rf"\|\s*{re.escape(m['paquet'])}\s*\|\s*{re.escape(v)}\s*\|", readme):
                    erreur(f"Pack : le tableau du README.md n'indique pas « {m['paquet']} | {v} »")
        # ConfigManager modifié (LGPL-3.0) : lien vers sa source exacte, au tag de cette version du pack.
        lien = f"tree/pack-v{version}/mods/ConfigManager"
        if readme.count(lien) < 2:
            erreur(f"Pack : le README.md doit donner, en anglais et en français, le lien …/{lien}")
    except FileNotFoundError:
        erreur("Pack : publication/README.md absent")
    icone = pub / "icon.png"
    if not icone.is_file():
        erreur("Pack : publication/icon.png absent")
    elif taille_png(icone) != (256, 256):
        erreur(f"Pack : icon.png en {taille_png(icone)}, attendu 256x256")


def verifier_configmanager():
    """mods/ConfigManager/publication : paquet Thunderstore du menu F1 (copie LGPL-3.0 de BepInEx.ConfigurationManager).
    Version du manifest = première entrée du CHANGELOG.md, nom = composition.json, licence et lien vers la source."""
    print("== Configuration Manager")
    pub = RACINE / "mods" / "ConfigManager" / "publication"
    if not pub.is_dir():
        return
    try:
        man = json.loads(lire(pub / "manifest.json"))
        compo = json.loads(lire(RACINE / "mods" / "Pack" / "composition.json"))
    except Exception as e:
        erreur(f"ConfigManager : manifest.json ou composition.json illisible ({e})")
        return
    version = man.get("version_number") or ""
    print(f"  Configuration Manager {version}")
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        erreur(f"ConfigManager : version « {version} » pas au format X.Y.Z")
    attendu = (compo.get("configmanager") or {}).get("thunderstore")
    if man.get("name") != attendu:
        erreur(f"ConfigManager : name « {man.get('name')} », attendu « {attendu} » (composition.json, configmanager.thunderstore)")
    desc = man.get("description") or ""
    if not desc or len(desc) > 250:
        erreur(f"ConfigManager : description de {len(desc)} caractères (1 à 250)")
    if not str(man.get("website_url", "")).startswith("https://"):
        erreur("ConfigManager : website_url absent ou pas en https")
    if man.get("dependencies") != [compo.get("bepinex")]:
        erreur(f"ConfigManager : dépendances {man.get('dependencies')}, attendu [« {compo.get('bepinex')} »]")
    titres = re.findall(r"^##\s+(\S+)", lire(pub / "CHANGELOG.md"), re.M) if (pub / "CHANGELOG.md").is_file() else []
    if not titres or titres[0] != version:
        erreur(f"ConfigManager : la première entrée du CHANGELOG.md est « {titres[0] if titres else '?'} », attendu {version}")
    readme = lire(pub / "README.md") if (pub / "README.md").is_file() else ""
    lien = f"tree/configmanager-v{version}/mods/ConfigManager"
    if readme.count(lien) < 2:
        erreur(f"ConfigManager : le README.md doit donner, en anglais et en français, le lien …/{lien} (LGPL-3.0)")
    if not (RACINE / "mods" / "ConfigManager" / "src" / "LICENSE").is_file():
        erreur("ConfigManager : mods/ConfigManager/src/LICENSE absent (LGPL-3.0, joint au paquet)")
    icone = pub / "icon.png"
    if not icone.is_file():
        erreur("ConfigManager : publication/icon.png absent")
    elif taille_png(icone) != (256, 256):
        erreur(f"ConfigManager : icon.png en {taille_png(icone)}, attendu 256x256")


# ---------------------------------------------------------------- 3. superpositions
def verifier_superpositions():
    print("== Superpositions")
    for f in sorted(RACINE.glob("mods/*/Superpositions/remplacements.txt")):
        nom = f.relative_to(RACINE).as_posix()
        fichier, bloc, nb_blocs, total = None, None, 0, 0
        for i, brute in enumerate(lire(f).split("\n"), 1):
            l = brute[:-1] if brute.endswith("\r") else brute
            ou = f"{nom}:{i}"
            if bloc is not None:
                if l == "@FIN":
                    if bloc["avant"] == 0:
                        erreur(f"{ou} : bloc sans ancre (aucune ligne « < »)")
                    if bloc["avant"] > ANCRE_MAX_LIGNES:
                        erreur(f"{ou} : ancre de {bloc['avant']} lignes (au plus {ANCRE_MAX_LIGNES} : courts extraits seulement)")
                    total += bloc["avant"]
                    nb_blocs += 1
                    bloc = None
                elif l in ("@SANSFIN<", "@SANSFIN>", "@TOUS") or l.startswith("@DEJA "):
                    pass
                elif l.startswith("<"):
                    bloc["avant"] += 1
                elif l.startswith(">"):
                    pass
                else:
                    erreur(f"{ou} : ligne inattendue dans un bloc : {l[:60]!r}")
            elif l.startswith("@FICHIER "):
                fichier = l[9:].strip()
                if not fichier:
                    erreur(f"{ou} : @FICHIER sans chemin")
            elif l.startswith("@BLOC"):
                if fichier is None:
                    erreur(f"{ou} : @BLOC avant @FICHIER")
                bloc = {"avant": 0}
            elif l == "" or l.startswith("#"):
                pass
            else:
                erreur(f"{ou} : ligne inattendue hors bloc : {l[:60]!r}")
        if bloc is not None:
            erreur(f"{nom} : dernier bloc non terminé (@FIN manquant)")
        if total > ANCRE_MAX_TOTAL:
            erreur(f"{nom} : {total} lignes d'ancre au total (au plus {ANCRE_MAX_TOTAL})")
        print(f"  {nom} : {nb_blocs} bloc(s), {total} ligne(s) d'ancre")


# ---------------------------------------------------------------- 4. syntaxe
def verifier_syntaxe(suivis):
    print("== Syntaxe JSON et Python")
    for f in suivis:
        p = RACINE / f
        if not p.is_file():
            continue
        if f.endswith(".json"):
            try:
                json.loads(lire(p))
            except Exception as e:
                erreur(f"{f} : JSON invalide ({e})")
        elif f.endswith(".py"):
            try:
                ast.parse(p.read_bytes(), filename=f)
            except SyntaxError as e:
                erreur(f"{f}:{e.lineno} : erreur de syntaxe Python ({e.msg})")


# ---------------------------------------------------------------- 5. VERSIONS.md
def charger_outil(nom):
    spec = importlib.util.spec_from_file_location(nom.replace("-", "_"), RACINE / "outils" / (nom + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def verifier_page_versions():
    print("== VERSIONS.md et badges")
    for chemin in charger_outil("Generer-Versions").ecarts():
        erreur(f"{chemin.relative_to(RACINE).as_posix()} n'est pas à jour : lancer python outils/Generer-Versions.py")


RE_LIEN_WIKI = re.compile(r"\[\[(?:[^\]|]*\|)?([^\]|]+)\]\]")
# Lien Markdown vers une autre page du wiki : [texte](Page), sans « / », « . », « # » ni « : » dans la cible.
RE_LIEN_MD_WIKI = re.compile(r"\]\(([^)/.#:\s]+)\)")
RE_ADRESSE = re.compile(r"[\w.+-]+@[\w-]+\.[\w.]+")


def verifier_wiki():
    """Pages du wiki (wiki/*.md, recopiées dans le wiki GitHub par .github/workflows/wiki.yml)."""
    print("== Wiki")
    dossier = RACINE / "wiki"
    if not dossier.is_dir():
        return
    for nom in charger_outil("Generer-Wiki").ecarts():
        erreur(f"wiki/{nom} n'est pas à jour : lancer python outils/Generer-Wiki.py")
    pages = {p.stem: lire(p) for p in sorted(dossier.glob("*.md"))}
    langue = {}
    for nom, texte in pages.items():
        for cible in RE_LIEN_WIKI.findall(texte):
            if cible.strip() not in pages:
                erreur(f"wiki/{nom}.md : le lien [[…|{cible}]] ne mène à aucune page de wiki/")
        for cible in RE_LIEN_MD_WIKI.findall(texte):
            if cible not in pages:
                erreur(f"wiki/{nom}.md : le lien (…)({cible}) ne mène à aucune page de wiki/")
        for i, ligne in enumerate(texte.splitlines(), 1):
            if ligne.lstrip().startswith("|") and "[[" in ligne:
                erreur(f"wiki/{nom}.md:{i} : lien [[…|…]] dans un tableau (la barre coupe la cellule) : "
                       "écrire [texte](Page)")
        if "notes/decompiled" in texte.replace("\\", "/").lower():
            erreur(f"wiki/{nom}.md : chemin du code décompilé (notes/decompiled)")
        for adresse in RE_ADRESSE.findall(texte):
            if not adresse.endswith("users.noreply.github.com"):
                erreur(f"wiki/{nom}.md : adresse électronique {adresse}")
        if nom.startswith("_"):
            continue
        premiere = texte.lstrip("﻿").split("\n", 1)[0]
        liens = RE_LIEN_WIKI.findall(premiere)
        if len(liens) != 1:
            erreur(f"wiki/{nom}.md : la première ligne doit donner le lien vers la page dans l'autre langue")
        else:
            langue[nom] = liens[0].strip()
    for nom, autre in langue.items():
        if autre in langue and langue[autre] != nom:
            erreur(f"wiki/{nom}.md mène à {autre}, qui mène à {langue[autre]} : paire anglais / français à revoir")


# ---------------------------------------------------------------- 6. versions par rapport à une base
def verifier_versions_base(base):
    from versions_mods import NOM_AFFICHE, git, tag, version_au_commit, version_tuple
    print(f"== Versions depuis {base}")
    if git("rev-parse", "--verify", "--quiet", base + "^{commit}", check=False) is None:
        erreur(f"référence {base} introuvable (checkout avec fetch-depth: 0 ?)")
        return
    tags = set((git("tag", "--list") or "").split())
    changes = set((git("diff", "--name-only", f"{base}...HEAD") or "").split("\n"))
    # Fichiers de compilation (décision du 20/12/2026) : un *.csproj, un build.bat ou mods/Directory.Build.* ne compte
    # pas comme un changement de mod. Réserve : s'il change ce qui est compilé (sources, ressources, constantes), la
    # DLL change aussi et le mod demande quand même une version (à juger à la relecture).
    compilation = {f for f in changes if f.endswith(".csproj") or f.endswith("/build.bat")
                   or f.startswith("mods/Directory.Build.")}
    if compilation:
        print(f"  fichiers de compilation ignorés : {len(compilation)}")
    changes -= compilation
    # Un fichier ajouté à mods/Commun/ (classe interne nouvelle, que le code des autres mods à cette base n'appelle pas)
    # ne change rien pour eux : avertissement seulement. Modifier ou retirer un fichier existant de Commun compte.
    nouveaux = set((git("diff", "--name-only", "--diff-filter=A", f"{base}...HEAD", "--", "mods/Commun/") or "").split("\n"))
    commun = any(f.startswith("mods/Commun/") and f not in nouveaux for f in changes)
    ajoutes = sorted(f for f in nouveaux if f)
    if ajoutes and not commun:
        avertir(f"mods/Commun/ : seulement des fichiers ajoutés depuis {base} ({', '.join(ajoutes)}) : les mods qui ne "
                f"s'en servent pas n'ont pas à changer de version")
    journal = (RACINE / "docs" / "CHANGELOG.md").read_text(encoding="utf-8-sig")
    for mod in MODS:
        avant, apres = version_au_commit(mod, base), version_au_commit(mod, "HEAD")
        propre = any(f.startswith(f"mods/{mod}/") for f in changes)
        modifie = commun or propre
        if not apres:
            continue
        if avant and version_tuple(apres) < version_tuple(avant):
            erreur(f"{mod} : la version baisse ({avant} à {base}, {apres} ici)")
            continue
        if not modifie and avant == apres:
            continue
        if modifie and avant == apres and not propre and mod in COMMUN_FACULTATIF:
            avertir(f"{mod} : seul mods/Commun/ a changé depuis {base} ; {mod} n'est pas republié et garde l'ancien "
                    f"Commun (s'il est chargé le premier, c'est son Rapport.cs qui répond à Ctrl+F12) : à incrémenter "
                    f"si le changement de Commun doit atteindre ses utilisateurs")
            continue
        if modifie and avant == apres:
            erreur(f"{mod} : fichiers modifiés depuis {base} mais version inchangée ({apres}) : l'incrémenter, "
                   f"avec une entrée dans les deux CHANGELOG")
            continue
        print(f"  {mod} : {avant or '(nouveau)'} -> {apres}")
        if tag(mod, apres) in tags:
            erreur(f"{mod} : le tag {tag(mod, apres)} existe déjà : cette version est déjà dans main, l'incrémenter")
        if mod in DEPENDENT_DE_L_IA:
            # Un mod republié dépend de l'IA du dépôt, comme l'exige Construire-Paquets.ps1 (sinon refus au moment
            # de construire les zips, après la fusion dans main).
            version_ia = version_au_commit("AI", "HEAD")
            try:
                deps = json.loads(lire(RACINE / "mods" / mod / "publication" / "manifest.json")).get("dependencies") or []
            except Exception:
                deps = []
            attendu = f"{DEP_IA}{version_ia}"
            ia = [str(d) for d in deps if str(d).startswith(DEP_IA)]
            if version_ia and ia and ia[0] != attendu:
                erreur(f"{mod} : republié en {apres} mais son manifest dépend de « {ia[0]} » : mettre « {attendu} » "
                       f"(Construire-Paquets.ps1 le refuserait)")
        noms = {mod, NOM_AFFICHE[mod], versions_mods.NOM_ANGLAIS[mod]}
        if not any(re.search(rf"^##\s.*\b{re.escape(n)}\s+{re.escape(apres)}\b", journal, re.M) for n in noms):
            erreur(f"{mod} : pas d'entrée « ## {mod} {apres} — … » dans docs/CHANGELOG.md")

    # Complete Pack et Configuration Manager : pas de Plugin.cs, version dans leur manifest.json. Celle du pack augmente
    # dès que mods/Pack/ change, donc dès qu'un mod publié change de version (ses dépendances suivent les Plugin.Version,
    # voir verifier_pack) ; celle du Configuration Manager dès que mods/ConfigManager/ change.
    from versions_mods import PACK, CM
    for paq in (PACK, CM):
        avant, apres = version_au_commit(paq, base), version_au_commit(paq, "HEAD")
        if not apres:
            continue
        propre = any(f.startswith(f"mods/{paq}/") for f in changes)
        if avant and version_tuple(apres) < version_tuple(avant):
            erreur(f"{paq} : la version baisse ({avant} à {base}, {apres} ici)")
        elif propre and avant == apres:
            erreur(f"{paq} : mods/{paq}/ modifié depuis {base} mais version inchangée ({apres}) : l'incrémenter, "
                   f"avec une entrée dans mods/{paq}/publication/CHANGELOG.md")
        elif avant != apres:
            print(f"  {paq} : {avant or '(nouveau)'} -> {apres}")
            if tag(paq, apres) in tags:
                erreur(f"{paq} : le tag {tag(paq, apres)} existe déjà : cette version est déjà dans main, l'incrémenter")
            noms = {paq, NOM_AFFICHE[paq]}
            if not any(re.search(rf"^##\s.*\b{re.escape(n)}\s+{re.escape(apres)}\b", journal, re.M) for n in noms):
                erreur(f"{paq} : pas d'entrée « ## {NOM_AFFICHE[paq]} {apres} — … » dans docs/CHANGELOG.md")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--base", help="référence de comparaison des versions (ex. origin/main)")
    args = p.parse_args()
    sys.path.insert(0, str(RACINE / "outils"))
    suivis = fichiers_suivis()
    verifier_fichiers(suivis)
    verifier_paquets()
    verifier_pack()
    verifier_configmanager()
    verifier_anciennes_dll()
    verifier_superpositions()
    verifier_syntaxe(suivis)
    verifier_page_versions()
    verifier_wiki()
    if args.base:
        verifier_versions_base(args.base)
    print()
    if erreurs:
        print(f"{len(erreurs)} erreur(s).")
        return 1
    print("Tout est en ordre.")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
