# Castle Story Rework - vérifie les « superpositions » des plugins IA, Logistique et Magique : les modifications des
# fichiers texte du jeu (Lua, Livre, langues) que les plugins appliquent EN MÉMOIRE au chargement.
#
# 0.41.0 : chaque plugin a son fichier source, modifié à la main :
#   mods/AI/Superpositions/remplacements.txt          (liste des tâches, nouveau chantier, vitesse...)
#   mods/Logistique/Superpositions/remplacements.txt  (échelles, brouette)
#   mods/Magique/Superpositions/remplacements.txt     (cristal bleu, fournaise magique, portail)
# et ses fichiers ajoutés dans mods/<Mod>/Superpositions/fichiers/.
#
# Ce script rejoue EXACTEMENT l'algorithme de mods/AI/Superpositions.cs (ordre IA, Logistique, Magique ; chaque plugin
# tout ou rien par fichier ; @DEJA, @TOUS, @SANSFIN) sur la copie d'origine, pour chaque combinaison de plugins :
#   IA seul, IA + Logistique, IA + Magique, les trois.
# Il vérifie aussi que le résultat des trois est stable (rejouer ne change rien), qu'une copie déjà patchée sur le disque
# (work/) est reconnue, et compare le résultat des trois à work/ (référence testée en jeu).
#
# Usage :
#   python outils\Generer-Superpositions.py ["<copie d'origine>\Castle Story" ["<copie patchée>\Castle Story"]]
#   python outils\Generer-Superpositions.py --diff [...]   affiche en plus les différences restantes avec work/
#                                                          (aide pour écrire un nouveau bloc à la main)
# Par défaut : original\Castle Story et work\Castle Story. Lecture seule : n'écrit rien. Code de sortie 1 si erreur.
#
# Les fichiers sont décodés comme le jeu les lit (UTF-8, octets invalides -> U+FFFD).
import difflib, itertools, os, re, sys

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
args = [a for a in sys.argv[1:] if not a.startswith('--')]
AFFICHER_DIFF = '--diff' in sys.argv
ORIG = args[0] if len(args) > 0 else os.path.join(RACINE, 'original', 'Castle Story')
WORK = args[1] if len(args) > 1 else os.path.join(RACINE, 'work', 'Castle Story')

if 'steamapps' in os.path.abspath(WORK).lower() or 'steamapps' in os.path.abspath(ORIG).lower():
    sys.exit("Refus : pointe le script vers des copies du jeu, pas vers le dossier Steam.")

# (nom, ordre, dossier) : même ordre que Superpositions.Enregistrer dans les plugins.
MODS = [('IA', 0, 'AI'), ('Logistique', 1, 'Logistique'), ('Magique', 2, 'Magique')]
erreurs = []


def lire(chemin):
    t = open(chemin, 'rb').read().decode('utf-8', errors='replace')
    return t[1:] if t.startswith('﻿') else t


def lire_blocs(mod, ordre, dossier):
    """Même analyse que Superpositions.Lire : fichier normalisé -> liste de blocs."""
    chemin = os.path.join(RACINE, 'mods', dossier, 'Superpositions', 'remplacements.txt')
    res, affiches = {}, {}
    if not os.path.exists(chemin):
        return res, affiches
    fichier, bloc = None, None
    for brute in open(chemin, encoding='utf-8').read().split('\n'):
        l = brute[:-1] if brute.endswith('\r') else brute
        if bloc is not None:
            if l == '@FIN':
                bloc['rang'] = len(res[fichier]); res[fichier].append(bloc); bloc = None
            elif l == '@SANSFIN<': bloc['sfa'] = True
            elif l == '@SANSFIN>': bloc['sfp'] = True
            elif l == '@TOUS': bloc['tous'] = True
            elif l.startswith('@DEJA '): bloc['deja'] = l[6:]
            elif l.startswith('<'): bloc['av'].append(l[1:])
            elif l.startswith('>'): bloc['ap'].append(l[1:])
            else: sys.exit(f"{chemin} : ligne inattendue dans un bloc de {fichier} : {l}")
        elif l.startswith('@FICHIER '):
            rel = l[9:].strip(); fichier = rel.lower(); affiches[fichier] = rel
            res.setdefault(fichier, [])
        elif l.startswith('@BLOC'):
            if fichier is None: sys.exit(f"{chemin} : @BLOC avant @FICHIER")
            bloc = {'av': [], 'ap': [], 'sfa': False, 'sfp': False, 'tous': False, 'deja': None, 'mod': mod}
    if bloc is not None: sys.exit(f"{chemin} : bloc non terminé dans {fichier}")
    return res, affiches


def assembler(lignes, sans_fin, fin):
    return ''.join(l + (fin if i < len(lignes) - 1 or not sans_fin else '') for i, l in enumerate(lignes))


def appliquer_mod(t, blocs, fin):
    """Superpositions.AppliquerBlocs : (texte, nb appliqués, erreur)."""
    n = 0
    for b in blocs:
        if b['deja'] is not None and b['deja'] in t: continue
        avant = assembler(b['av'], b['sfa'], fin)
        apres = assembler(b['ap'], b['sfp'], fin)
        n_avant = t.count(avant) if avant else 0
        apres_present = len(apres) > 0 and apres in t
        if b['deja'] is None and avant in apres and apres_present: continue
        if n_avant == 1 or (b['tous'] and n_avant > 1):
            t = t.replace(avant, apres); n += 1; continue
        if b['deja'] is None and n_avant == 0 and apres_present: continue
        premiere = b['av'][0].strip() if b['av'] else ''
        return None, n, f"bloc {b['rang'] + 1} : ancre " + ("introuvable" if n_avant == 0 else f"trouvée {n_avant} fois") \
            + f" (« {premiere[:60]} »)"
    return t, n, None


def patcher(texte, cle, blocs_par_mod, mods):
    """Superpositions.Patcher : applique les plugins dans l'ordre ; renvoie (texte, [(mod, erreur)])."""
    fin = '\r\n' if '\r\n' in texte else '\n'
    t, pannes = texte, []
    for mod in mods:
        blocs = blocs_par_mod[mod].get(cle, [])
        if not blocs: continue
        r, _, err = appliquer_mod(t, blocs, fin)
        if r is None: pannes.append((mod, err))
        else: t = r
    return t, pannes


def lignes(t):
    return re.findall(r'[^\n]*\n|[^\n]+$', t)


def main():
    blocs_par_mod, affiches = {}, {}
    for mod, ordre, dossier in MODS:
        blocs_par_mod[mod], a = lire_blocs(mod, ordre, dossier)
        affiches.update(a)
        nb = sum(len(v) for v in blocs_par_mod[mod].values())
        print(f"{mod} : {nb} bloc(s) dans {len(blocs_par_mod[mod])} fichier(s)")
    cles = sorted({c for m in blocs_par_mod.values() for c in m})

    origine = {c: lire(os.path.join(ORIG, *affiches[c].split('/'))) for c in cles}
    combinaisons = [['IA']] + [['IA'] + list(c) for n in (1, 2) for c in itertools.combinations(['Logistique', 'Magique'], n)]
    complet = {}
    for combo in combinaisons:
        nom = ' + '.join(combo)
        ok = True
        for c in cles:
            if not any(blocs_par_mod[m].get(c) for m in combo): continue
            t, pannes = patcher(origine[c], c, blocs_par_mod, combo)
            for mod, err in pannes:
                erreurs.append(f"[{nom}] {affiches[c]} : {mod} ne s'applique pas, {err}"); ok = False
            # stabilité : rejouer sur le résultat ne doit rien changer
            t2, pannes2 = patcher(t, c, blocs_par_mod, combo)
            if t2 != t or pannes2:
                erreurs.append(f"[{nom}] {affiches[c]} : rejouer les blocs modifie encore le fichier "
                               f"({', '.join(m for m, _ in pannes2) or 'texte différent'})"); ok = False
            if len(combo) == 3: complet[c] = t
        print(f"  {nom} : {'OK' if ok else 'ERREUR'}")

    if os.path.isdir(WORK):
        print(f"Comparaison avec la copie patchée : {WORK}")
        for c in cles:
            p = os.path.join(WORK, *affiches[c].split('/'))
            if not os.path.exists(p): continue
            w = lire(p)
            # copie déjà patchée sur le disque : reconnue, rien de plus n'est appliqué
            t, pannes = patcher(w, c, blocs_par_mod, ['IA', 'Logistique', 'Magique'])
            for mod, err in pannes:
                erreurs.append(f"[copie patchée] {affiches[c]} : {mod} ne reconnaît pas le fichier, {err}")
            if not pannes and t != w:
                print(f"  attention : {affiches[c]} : la copie patchée serait encore modifiée en mémoire")
            if complet.get(c) == w:
                print(f"  identique : {affiches[c]}")
            elif c.endswith('.csv') and sorted(lignes(complet.get(c, ''))) == sorted(lignes(w)):
                print(f"  mêmes lignes (ordre différent, sans effet pour une table de langue) : {affiches[c]}")
            else:
                print(f"  DIFFÉRENT de la copie patchée : {affiches[c]}")
                if AFFICHER_DIFF:
                    for l in difflib.unified_diff(lignes(complet.get(c, '')), lignes(w), 'plugins', 'work', n=2):
                        sys.stdout.write('    ' + l.rstrip('\r\n') + '\n')
        # fichiers ajoutés
        for mod, _, dossier in MODS:
            base = os.path.join(RACINE, 'mods', dossier, 'Superpositions', 'fichiers')
            for racine, _, noms in os.walk(base):
                for n in noms:
                    src = os.path.join(racine, n)
                    rel = os.path.relpath(src, base)
                    w = os.path.join(WORK, rel)
                    etat = 'absent de la copie patchée' if not os.path.exists(w) else \
                        ('identique' if open(w, 'rb').read() == open(src, 'rb').read() else 'DIFFÉRENT de la copie patchée')
                    print(f"  ajouté par {mod} : {rel.replace(os.sep, '/')} ({etat})")

    if erreurs:
        print(f"\n{len(erreurs)} erreur(s) :")
        for e in erreurs: print("  " + e)
        sys.exit(1)
    print("\nTerminé : toutes les combinaisons s'appliquent.")


main()
