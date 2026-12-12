# Castle Story Rework - génère les « superpositions » du plugin IA : les modifications des fichiers texte du jeu
# (Lua, Livre, langues) que le plugin applique EN MÉMOIRE au chargement, au lieu de modifier les fichiers sur disque.
#
# Source de vérité : la différence entre la copie d'origine et la copie de travail (déjà patchée par
# patches/Appliquer-Patchs.ps1 et patches/*.py, et testée en jeu). Le script en tire une liste de remplacements
# « bloc d'origine -> bloc modifié », chaque bloc d'origine étant agrandi jusqu'à être UNIQUE dans le fichier.
#
# Usage :
#   python outils\Generer-Superpositions.py "<copie d'origine>\Castle Story" "<copie patchée>\Castle Story"
# Par défaut : original\Castle Story et work\Castle Story. Écrit mods\AI\Superpositions\ (à commiter, puis recompiler).
#
# Les fichiers sont décodés comme le jeu les lit (UTF-8, octets invalides -> U+FFFD), pour que les blocs
# correspondent exactement au texte que reçoit le plugin.
import difflib, os, re, shutil, sys

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORIG = sys.argv[1] if len(sys.argv) > 1 else os.path.join(RACINE, 'original', 'Castle Story')
WORK = sys.argv[2] if len(sys.argv) > 2 else os.path.join(RACINE, 'work', 'Castle Story')
SORTIE = os.path.join(RACINE, 'mods', 'AI', 'Superpositions')

if 'steamapps' in os.path.abspath(WORK).lower() or 'steamapps' in os.path.abspath(ORIG).lower():
    sys.exit("Refus : pointe le script vers des copies du jeu, pas vers le dossier Steam.")

# Fichiers modifiés (chemins relatifs au dossier du jeu, avec des /).
MODIFIES = [
    'Info/Lua/gameplayTest.lua',
    'Info/Lua/LUI/Menus/Game/Menu_TaskList.lua',
    'Info/Lua/LUI/Menus/GameMenu.lua',
    'Info/Lua/LUI/Data/Data_Operable.lua',
    'Info/Lua/LUI/Meta/Meta_Operable.lua',
    'Info/Lua/LUI/Meta/Meta_Recipe.lua',
    'Info/Lua/LUI/Meta/Meta_Resource.lua',
    'Info/Lua/LUI/Meta/Meta_Structure.lua',
    'Info/Livre/PieMenu_Buttons.txt',
    'Info/Livre/PieMenu_Menus.txt',
    'Info/Languages/English/language.csv',
    'Info/Languages/French/language.csv',
]
# Fichiers ajoutés par le projet (contenu à nous, copié tel quel dans le plugin).
AJOUTES = [
    'Info/Lua/LUI/Article/Tooltip/Task_Quarry_KeepBlueCrystal.lua',
    'Info/Lua/LUI/Article/Tooltip/Task_Tunnel_KeepBlueCrystal.lua',
    'Info/Blueprints/AbriBrouettes/meta.json',
    'Info/Blueprints/AbriBrouettes/graph.json',
    'Info/Blueprints/AbriBrouettes/thumbnail.png',
]


def lire(chemin):
    t = open(chemin, 'rb').read().decode('utf-8', errors='replace')
    return t[1:] if t.startswith('﻿') else t


def lignes(t):
    # découpe sur \n seulement (splitlines couperait aussi sur \x0c, \x1c, U+2028...)
    return re.findall(r'[^\n]*\n|[^\n]+$', t)


def unique(lignes, debut, fin):
    bloc = ''.join(lignes[debut:fin])
    texte = ''.join(lignes)
    return bloc and texte.count(bloc) == 1


def blocs(orig, work, nom):
    a = lignes(orig)
    b = lignes(work)
    ops = [o for o in difflib.SequenceMatcher(None, a, b, autojunk=False).get_opcodes() if o[0] != 'equal']
    nl = '\r\n' if '\r\n' in orig else '\n'
    for l in a + b:
        if l.endswith('\n') and l.endswith('\r\n') != (nl == '\r\n'):
            sys.exit(f"{nom} : fins de ligne mélangées (CRLF et LF), cas non géré par le plugin.")
    cur = list(a)
    res = []
    # du bas vers le haut : les indices des blocs plus hauts restent valables ; le plugin applique dans le même ordre
    for tag, i1, i2, j1, j2 in reversed(ops):
        d, f = i1, i2
        nouveau = b[j1:j2]
        # contexte minimal : au moins une ligne si le bloc d'origine est vide (insertion pure)
        while not unique(cur, d, f) or d == f:
            if d > 0 and (f - d) % 2 == 0 or f >= len(cur):
                d -= 1
            else:
                f += 1
            if d < 0 or f > len(cur):
                sys.exit(f"{nom} : impossible de rendre le bloc {i1}-{i2} unique.")
        avant = cur[d:f]
        apres = cur[d:i1] + nouveau + cur[i2:f]
        if any('�' in l for l in nouveau):
            print(f"  attention : {nom} : texte ajouté non UTF-8 (affiché « ? » en jeu, comme avec le patch sur disque)")
        cur[d:f] = apres
        res.append((avant, apres))
    if ''.join(cur) != work:
        sys.exit(f"{nom} : le rejeu des blocs ne redonne pas le fichier modifié.")
    return res


def main():
    os.makedirs(SORTIE, exist_ok=True)
    out = ['# Généré par outils/Generer-Superpositions.py - ne pas modifier à la main.',
           '# Format : @FICHIER <chemin>, puis des blocs @BLOC / lignes « < » (origine) et « > » (modifié) / @FIN.\n'
           '# @SANSFIN< ou @SANSFIN> : la dernière ligne du côté indiqué n\'a pas de fin de ligne (fin du fichier).',
           '# Les lignes sont sans fin de ligne : le plugin remet celle du fichier (CRLF ou LF).']
    total = 0
    for rel in MODIFIES:
        o = lire(os.path.join(ORIG, rel))
        w = lire(os.path.join(WORK, rel))
        if o == w:
            print(f"  inchangé : {rel}")
            continue
        bl = blocs(o, w, rel)
        out.append('@FICHIER ' + rel)
        for n, (avant, apres) in enumerate(bl, 1):
            out.append(f'@BLOC {n}')
            # dernière ligne du fichier sans fin de ligne : le plugin n'en ajoute pas
            if avant and not avant[-1].endswith('\n'):
                out.append('@SANSFIN<')
            if apres and not apres[-1].endswith('\n'):
                out.append('@SANSFIN>')
            out += ['<' + l.rstrip('\r\n') for l in avant]
            out += ['>' + l.rstrip('\r\n') for l in apres]
            out.append('@FIN')
        total += len(bl)
        print(f"  {rel} : {len(bl)} bloc(s)")
    with open(os.path.join(SORTIE, 'remplacements.txt'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(out) + '\n')

    dossier = os.path.join(SORTIE, 'fichiers')
    if os.path.isdir(dossier):
        shutil.rmtree(dossier)
    for rel in AJOUTES:
        dst = os.path.join(dossier, *rel.split('/'))
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copyfile(os.path.join(WORK, *rel.split('/')), dst)
        print(f"  ajouté : {rel}")
    print(f"Terminé : {total} bloc(s) dans {len(MODIFIES)} fichier(s), {len(AJOUTES)} fichier(s) ajouté(s) -> {SORTIE}")


main()
