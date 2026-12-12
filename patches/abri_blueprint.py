# Abri à brouettes « en blocs » (v0.38) : plan de construction du jeu (Info/Blueprints/AbriBrouettes : meta.json,
# graph.json, thumbnail.png), toujours le même modèle, construit par les ouvriers avec les matériaux de base.
# 3 stalles de 2×2 cases (la taille d'une palette) séparées par des rangées de poteaux de bois (3 de haut), un toit de
# planches posé sur les poteaux, et une brouette (structure Blueprints.CsrBrouette du plugin IA) dans chaque stalle.
# Règles reprises des plans du Workshop : un poteau porte le poteau du dessus (0,1,0) ; une planche est portée par le
# poteau voisin (±1 en x ou z, même hauteur) ; une palette (2×2) a son centre en (x+0,5 ; -0,5 ; z+0,5).
# Usage : python abri_blueprint.py "<dossier Castle Story>"
import sys, os, json, struct, zlib

root = sys.argv[1]
out = os.path.join(root, 'Info', 'Blueprints', 'AbriBrouettes')
os.makedirs(out, exist_ok=True)

NS = 'Brix.Game.Components.Validators.Graphs.'
ASM = ', Assembly-CSharp-firstpass'
ROT_Z = {'w': 1.0}                         # pièce orientée selon z
ROT_X = {'w': 0.7071068, 'y': 0.7071068}   # pièce orientée selon x

def pos(x, y, z):
    p = {}
    if x: p['x'] = float(x)
    if y: p['y'] = float(y)
    if z: p['z'] = float(z)
    return p

def node(kind, typ, x, y, z, rot, need=None):
    n = {'$type': NS + kind + ASM}
    if need is not None:
        n['_validNodesNeeded'] = need
        n['_childNodes'] = []
    n['Type'] = 'Blueprints.' + typ
    n['Pos'] = pos(x, y, z)
    n['Rot'] = dict(rot)
    return n

BAYS = 3          # stalles
H = 3             # hauteur des poteaux (cases)
TOP = H - 1
post_x = [3 * k - 1 for k in range(BAYS + 1)]     # -1, 2, 5, 8
rows_z = [0, 1]

roots = []
tops = {}
for x in post_x:
    for z in rows_z:
        below = None
        for y in range(H):
            p = node('BlueprintValidationNode', 'Wood_VerticalBeam', x, y, z, ROT_Z, need=1)
            if below is None: roots.append(p)
            else: below['_childNodes'].append(p)
            below = p
        tops[(x, z)] = below

# toit : chaque case d'une stalle est portée par le poteau voisin (à gauche pour la 1re colonne, à droite pour la 2e)
planks = 0
for k in range(BAYS):
    for z in rows_z:
        for cx, px in ((3 * k, 3 * k - 1), (3 * k + 1, 3 * k + 2)):
            tops[(px, z)]['_childNodes'].append(node('PlankValidationNode', 'Wood_SinglePlank', cx, TOP, z, ROT_X))   # tournée vers son poteau
            planks += 1
# une brouette par stalle (centre de la zone 2×2)
for k in range(BAYS):
    b = node('BlueprintValidationNode', 'CsrBrouette', 3 * k + 0.5, -0.5, 0.5, ROT_Z, need=3)
    roots.append(b)

def all_nodes(ns, acc):
    for n in ns:
        acc.append(n)
        all_nodes(n.get('_childNodes', []), acc)
    return acc

flat = all_nodes(roots, [])
graph = {'RootNodes': roots, '_nodes': flat}
with open(os.path.join(out, 'graph.json'), 'w', encoding='utf-8', newline='\r\n') as f:
    json.dump(graph, f, indent=2)

meta = {
    "__BLUEPRINTCOUNT": "Calculate X*Y*Z",
    "__DISPLAYNAME": "NoDisplayName",
    "__CODENAME": "nocodename",
    "__SIZE": "Calculate X*Y*Z",
    "__WORKSHOPID": 0,
    "__PLAYABLECONTEXT": 255,
    "__CUSTOMNAME": "Abri a brouettes",
    "__MODIFIEDTIME": -8585900070300781303,
    "__CREATIONTIME": 0,
    "__ASSETVERSION": 1,
    "__DESCRIPTION": "3 brouettes sous un toit de planches (Castle Story Rework)",
    "__RATING": 0.5,
    "__WORKSHOPTAGS": 0,
}
with open(os.path.join(out, 'meta.json'), 'w', encoding='utf-8', newline='\r\n') as f:
    json.dump(meta, f, indent=2)

# vignette (vue de dessus schématique, 256×256, sans bibliothèque)
W = 256
img = [[(54, 74, 52)] * W for _ in range(W)]
def rect(x0, y0, x1, y1, c):
    for yy in range(max(0, y0), min(W, y1)):
        row = img[yy]
        for xx in range(max(0, x0), min(W, x1)): row[xx] = c
S = 22; ox = 128 - (post_x[-1] - post_x[0] + 1) * S // 2 - post_x[0] * S; oz = 128 - 2 * S // 2
rect(ox + post_x[0] * S - 4, oz - S - 4, ox + (post_x[-1] + 1) * S + 4, oz + 3 * S + 4, (120, 86, 48))     # toit
for k in range(BAYS):
    x0 = ox + 3 * k * S
    rect(x0 + 4, oz + 4, x0 + 2 * S - 4, oz + 2 * S - 4, (160, 118, 66))                                  # brouette
    rect(x0 + 2 * S // 2 - 6, oz + 2 * S - 10, x0 + 2 * S // 2 + 6, oz + 2 * S - 2, (70, 50, 30))        # roue
for x in post_x:
    for z in rows_z: rect(ox + x * S + 6, oz + z * S + 6, ox + (x + 1) * S - 6, oz + (z + 1) * S - 6, (90, 60, 32))
raw = b''.join(b'\x00' + bytes(v for px in row for v in px) for row in img)
def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', W, W, 8, 2, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
open(os.path.join(out, 'thumbnail.png'), 'wb').write(png)

print('plan écrit :', out, '-', len(flat), 'pièces dont', len(post_x) * len(rows_z) * H, 'poteaux,', planks, 'planches,', BAYS, 'brouettes')
