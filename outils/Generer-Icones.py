# Génère les icônes 256x256 des paquets (Thunderstore exige un PNG 256x256) dans mods/<Mod>/publication/icon.png.
# Fond commun (pierre, bandeau du nom anglais du mod). Depuis IA 0.41.0 : l'échelle (docs/img/echelle-icone.png) passe à
# Logistique, IA dessine un engrenage, Magique un cristal bleu, Météo un nuage d'orage. Le Complete Pack
# (mods/Pack/publication/icon.png) reprend en tuiles les icônes des mods publiés de mods/Pack/composition.json.
# Chaque icône est aussi écrite en 64x64 dans docs/img/icones/<Mod>-64.png (tableau du README du Complete Pack).
# Usage : python outils\Generer-Icones.py [Mod ...]   (sans argument : toutes les icônes)
import math, os, sys
from PIL import Image, ImageDraw, ImageFont

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = 256

def police(taille):
    for nom in ("arialbd.ttf", "seguisb.ttf", "DejaVuSans-Bold.ttf"):
        try: return ImageFont.truetype(nom, taille)
        except OSError: pass
    return ImageFont.load_default()

def fond(couleur):
    pierres = Image.new("RGBA", (T, T), couleur)
    d = ImageDraw.Draw(pierres)
    # pierres en relief léger
    for y in range(28, 200, 44):
        dec = 0 if (y // 44) % 2 == 0 else 30
        for x in range(-30 + dec, T, 60):
            d.rounded_rectangle((x + 4, y, x + 56, y + 38), radius=6, outline=tuple(min(255, c + 14) for c in couleur[:3]), width=2)
    masque = Image.new("L", (T, T), 0)
    ImageDraw.Draw(masque).rounded_rectangle((4, 4, T - 5, T - 5), radius=36, fill=255)
    img = Image.new("RGBA", (T, T), (0, 0, 0, 0))
    img.paste(pierres, (0, 0), masque)
    ImageDraw.Draw(img).rounded_rectangle((4, 4, T - 5, T - 5), radius=36, outline=(25, 28, 36), width=6)
    return img

def bandeau(img, texte):
    # Nom anglais du mod (décisions des 13/12 et 18/12/2026) ; « \n » coupe un nom long sur deux lignes.
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((18, 192, T - 19, 240), radius=14, fill=(30, 33, 42), outline=(214, 170, 90), width=3)
    lignes = texte.split("\n")
    taille = 34 if len(lignes) == 1 else 19
    f = police(taille)
    while max(d.textlength(l, font=f) for l in lignes) > T - 56 and taille > 14:   # noms longs : police réduite
        taille -= 1
        f = police(taille)
    pas = taille + 2
    haut = 216 - (pas * len(lignes)) // 2
    for i, l in enumerate(lignes):
        d.text(((T - d.textlength(l, font=f)) / 2, haut + i * pas), l, font=f, fill=(245, 228, 190))

def ia():
    img = fond((62, 92, 120, 255))
    d = ImageDraw.Draw(img)
    cx, cy = 128, 100
    # engrenage : 10 dents autour d'un disque, trou au centre
    for i in range(10):
        a = math.radians(i * 36)
        pts = []
        for da, r in ((-9, 58), (-6, 80), (6, 80), (9, 58)):
            b = a + math.radians(da)
            pts.append((cx + r * math.cos(b), cy + r * math.sin(b)))
        d.polygon(pts, fill=(214, 170, 90), outline=(40, 34, 24))
    d.ellipse((cx - 62, cy - 62, cx + 62, cy + 62), fill=(214, 170, 90), outline=(40, 34, 24), width=4)
    d.ellipse((cx - 24, cy - 24, cx + 24, cy + 24), fill=(62, 92, 120), outline=(40, 34, 24), width=4)
    bandeau(img, "SMARTER\nBRICKTRONS")
    return img

def logistique():
    img = fond((112, 92, 64, 255))
    ech = Image.open(os.path.join(RACINE, "docs", "img", "echelle-icone.png")).convert("RGBA").resize((176, 176), Image.LANCZOS)
    img.alpha_composite(ech, (40, 12))
    bandeau(img, "LOGISTICS")
    return img

def magique():
    img = fond((72, 62, 112, 255))
    d = ImageDraw.Draw(img)
    # cristal bleu : prisme taillé, faces claires et sombres
    haut, bas, cx = 18, 182, 128
    g, dr = cx - 46, cx + 46
    d.polygon([(cx, haut), (g, 70), (g, 140), (cx, bas), (dr, 140), (dr, 70)], fill=(70, 150, 235), outline=(20, 30, 60))
    d.polygon([(cx, haut), (g, 70), (cx - 10, 84)], fill=(160, 215, 255))
    d.polygon([(cx, haut), (cx - 10, 84), (cx + 12, 84), (dr, 70)], fill=(110, 185, 250))
    d.polygon([(cx - 10, 84), (cx + 12, 84), (cx + 8, 168), (cx, bas)], fill=(90, 170, 245))
    d.polygon([(cx + 12, 84), (dr, 70), (dr, 140), (cx, bas)], fill=(45, 110, 200))
    d.line([(cx, haut), (g, 70), (g, 140), (cx, bas), (dr, 140), (dr, 70), (cx, haut)], fill=(20, 30, 60), width=4)
    bandeau(img, "ARCANE")
    return img

def perf():
    img = fond((70, 104, 84, 255))
    d = ImageDraw.Draw(img)
    cx, cy, r = 128, 120, 74
    d.pieslice((cx - r, cy - r, cx + r, cy + r), 180, 360, fill=(235, 225, 200), outline=(40, 40, 40), width=5)
    for i, coul in enumerate([(200, 70, 60), (220, 170, 60), (90, 170, 90)]):
        d.pieslice((cx - r + 12, cy - r + 12, cx + r - 12, cy + r - 12), 180 + i * 60, 240 + i * 60, fill=coul)
    d.pieslice((cx - r + 34, cy - r + 34, cx + r - 34, cy + r - 34), 180, 360, fill=(235, 225, 200))
    a = math.radians(-30)
    d.line((cx, cy, cx + 62 * math.cos(a), cy + 62 * math.sin(a)), fill=(30, 30, 30), width=8)
    d.ellipse((cx - 10, cy - 10, cx + 10, cy + 10), fill=(30, 30, 30))
    d.rectangle((cx - r, cy, cx + r, cy + 6), fill=(40, 40, 40))
    bandeau(img, "PERFORMANCE")
    return img

def diag():
    img = fond((110, 78, 70, 255))
    d = ImageDraw.Draw(img)
    pts = [(30, 140), (70, 140), (88, 90), (110, 170), (132, 60), (152, 140), (226, 140)]
    d.line(pts, fill=(250, 220, 120), width=9, joint="curve")
    d.ellipse((120, 40, 200, 120), outline=(240, 240, 240), width=9)
    d.line((190, 112, 222, 150), fill=(240, 240, 240), width=14)
    bandeau(img, "DIAGNOSTICS")
    return img

def meteo():
    img = fond((70, 96, 128, 255))
    d = ImageDraw.Draw(img)
    # gouttes de pluie, éclair, puis nuage par-dessus
    for x, y in ((70, 132), (104, 150), (176, 136), (196, 160), (86, 168)):
        d.line((x, y, x - 8, y + 20), fill=(150, 200, 245), width=5)
    d.polygon([(132, 112), (110, 150), (126, 150), (112, 184), (152, 138), (134, 138), (148, 112)],
              fill=(250, 220, 90), outline=(60, 50, 20))
    gris, bord = (215, 220, 230), (40, 44, 56)
    for x0, y0, x1, y1 in ((44, 70, 112, 126), (84, 36, 170, 118), (140, 60, 214, 126)):
        d.ellipse((x0 - 3, y0 - 3, x1 + 3, y1 + 3), fill=bord)
    d.rounded_rectangle((47, 92, 211, 129), radius=18, fill=bord)
    for x0, y0, x1, y1 in ((44, 70, 112, 126), (84, 36, 170, 118), (140, 60, 214, 126)):
        d.ellipse((x0, y0, x1, y1), fill=gris)
    d.rounded_rectangle((50, 95, 208, 126), radius=16, fill=gris)
    bandeau(img, "WEATHER")
    return img

def agriculture():
    img = fond((92, 120, 52, 255))
    d = ImageDraw.Draw(img)
    # sillons de terre, puis trois plantes de fibre
    for y in (136, 162):
        d.rounded_rectangle((26, y, 230, y + 18), radius=9, fill=(120, 84, 50), outline=(70, 48, 26), width=3)
    vert, bord = (150, 215, 90), (40, 70, 20)
    for x in (70, 128, 186):
        d.line((x, 146, x, 40), fill=bord, width=10)
        d.line((x, 146, x, 40), fill=vert, width=5)
        for dx, y in ((-26, 62), (24, 52), (-22, 92), (22, 84), (-16, 118), (16, 112)):
            d.ellipse((x + min(0, dx) - 2, y - 9, x + max(0, dx) + 2, y + 9), fill=vert, outline=bord, width=3)
    bandeau(img, "FARMING")
    return img

def ennemis():
    img = fond((60, 30, 40, 255))
    d = ImageDraw.Draw(img)
    # tour de pierre sous un toit, et une créature ailée qui plonge
    d.rectangle((40, 130, 108, 214), fill=(150, 150, 160), outline=(50, 50, 60), width=4)
    for y in (158, 186):
        d.line((40, y, 108, y), fill=(50, 50, 60), width=3)
    d.polygon([(30, 132), (74, 92), (118, 132)], fill=(170, 70, 50), outline=(60, 24, 18))
    rouge, bord = (220, 60, 70), (40, 10, 16)
    corps = (150, 70, 186, 116)
    aile_g = [(168, 90), (118, 46), (130, 86), (104, 84)]
    aile_d = [(168, 90), (222, 40), (204, 84), (228, 88)]
    for aile in (aile_g, aile_d):
        d.polygon(aile, fill=rouge, outline=bord)
    d.ellipse(corps, fill=rouge, outline=bord, width=4)
    d.ellipse((160, 84, 170, 94), fill=(255, 230, 120))
    d.line((168, 116, 156, 138), fill=bord, width=5)
    d.line((176, 116, 184, 138), fill=bord, width=5)
    bandeau(img, "ENEMIES")
    return img

def rival():
    img = fond((40, 34, 50, 255))
    d = ImageDraw.Draw(img)
    # deux drapeaux face à face : bleu (joueur) contre rouge (Rival), épées croisées au milieu
    for x0, coul in ((44, (60, 130, 230)), (212, (220, 50, 80))):
        d.line((x0, 216, x0, 52), fill=(60, 44, 30), width=8)
        sens = 1 if x0 < 128 else -1
        d.polygon([(x0, 56), (x0 + sens * 62, 76), (x0, 100)], fill=coul, outline=(30, 20, 20))
    acier, bord = (210, 215, 225), (40, 40, 50)
    for (xa, ya, xb, yb) in ((84, 196, 172, 92), (172, 196, 84, 92)):
        d.line((xa, ya, xb, yb), fill=bord, width=12)
        d.line((xa, ya, xb, yb), fill=acier, width=6)
    for xg in (94, 162):
        d.line((xg - 14, 174, xg + 14, 174), fill=(150, 110, 50), width=7)
    bandeau(img, "RIVAL")
    return img

def garderobe():
    img = fond((70, 40, 70, 255))
    d = ImageDraw.Draw(img)
    # chapeau haut-de-forme sur une tête de Bricktron, sac à dos derrière
    d.rounded_rectangle((150, 120, 214, 200), radius=14, fill=(150, 100, 60), outline=(60, 36, 20), width=4)
    d.line((162, 140, 202, 140), fill=(60, 36, 20), width=4)
    d.rounded_rectangle((64, 118, 172, 210), radius=18, fill=(225, 180, 120), outline=(70, 46, 26), width=5)
    for x in (96, 140):
        d.ellipse((x - 8, 150, x + 8, 166), fill=(30, 30, 40))
    d.rectangle((40, 104, 196, 120), fill=(40, 30, 50), outline=(15, 10, 20), width=3)
    d.rectangle((70, 38, 166, 108), fill=(40, 30, 50), outline=(15, 10, 20), width=3)
    d.rectangle((70, 84, 166, 100), fill=(200, 60, 90))
    bandeau(img, "WARDROBE")
    return img

def configmanager():
    # Menu des réglages (touche F1) : panneau à curseurs et touche F1.
    img = fond((52, 62, 78, 255))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((30, 30, 226, 180), radius=16, fill=(226, 214, 186), outline=(40, 34, 26), width=5)
    for i, pos in enumerate((0.7, 0.35, 0.55)):
        y = 62 + i * 40
        d.line((60, y, 196, y), fill=(90, 80, 64), width=8)
        x = 60 + int(136 * pos)
        d.rounded_rectangle((x - 11, y - 15, x + 11, y + 15), radius=6, fill=(47, 111, 179), outline=(20, 30, 50), width=3)
    d.rounded_rectangle((170, 136, 236, 196), radius=10, fill=(30, 33, 42), outline=(214, 170, 90), width=4)
    f = police(30)
    l, h, r, b = d.textbbox((0, 0), "F1", font=f)
    d.text((203 - (r - l) / 2 - l, 166 - (b - h) / 2 - h), "F1", font=f, fill=(240, 226, 190))
    bandeau(img, "SETTINGS")
    return img

def pack():
    # Miniature du Complete Pack : les icônes des mods qu'il contient (publie = true dans mods/Pack/composition.json),
    # sans leur bandeau, en tuiles arrondies (3 par ligne au plus), sur le fond brun et le bandeau PACK.
    import json
    with open(os.path.join(RACINE, "mods", "Pack", "composition.json"), encoding="utf-8") as f:
        mods = [m["dossier"] for m in json.load(f)["mods"] if m.get("publie")]
    dessins = dict(ICONES)
    mods = [m for m in mods if m in dessins and m != "Pack"]
    img = fond((96, 74, 48, 255))
    n = len(mods)
    cols = n if n <= 3 else (2 if n == 4 else 3)
    lignes = -(-n // cols)
    zone_l, zone_h, ecart = 228, 172, 6                  # zone x 14..242, y 14..186 (au-dessus du bandeau)
    cadre = (24, 12, 232, 186)                           # partie dessinée d'une icône, sans son bandeau
    rapport = (cadre[3] - cadre[1]) / (cadre[2] - cadre[0])
    tl = (zone_l - (cols - 1) * ecart) / cols
    th = tl * rapport
    if lignes * th + (lignes - 1) * ecart > zone_h:
        th = (zone_h - (lignes - 1) * ecart) / lignes
        tl = th / rapport
    tl, th = int(tl), int(th)
    haut = 14 + (zone_h - (lignes * th + (lignes - 1) * ecart)) // 2
    for k, mod in enumerate(mods):
        ligne, col = divmod(k, cols)
        dans_ligne = min(cols, n - ligne * cols)          # dernière ligne incomplète : centrée
        gauche = 14 + (zone_l - (dans_ligne * tl + (dans_ligne - 1) * ecart)) // 2
        x, y = gauche + col * (tl + ecart), haut + ligne * (th + ecart)
        tuile = dessins[mod]().crop(cadre).resize((tl, th), Image.LANCZOS)
        masque = Image.new("L", (tl, th), 0)
        ImageDraw.Draw(masque).rounded_rectangle((0, 0, tl - 1, th - 1), radius=12, fill=255)
        ImageDraw.Draw(img).rounded_rectangle((x - 3, y - 3, x + tl + 2, y + th + 2), radius=14, fill=(25, 28, 36))
        img.paste(tuile, (x, y), masque)
        ImageDraw.Draw(img).rounded_rectangle((x, y, x + tl - 1, y + th - 1), radius=12, outline=(214, 170, 90), width=2)
    bandeau(img, "PACK")
    return img

ICONES = (("Pack", pack), ("AI", ia),("Perf", perf), ("Diag", diag), ("Logistique", logistique), ("Magique", magique), ("Meteo", meteo),
          ("Agriculture", agriculture), ("Ennemis", ennemis), ("Rival", rival), ("Garderobe", garderobe), ("ConfigManager", configmanager))
demandes = [a.lower() for a in sys.argv[1:]]
inconnus = [a for a in demandes if a not in [m.lower() for m, _ in ICONES]]
if inconnus:
    sys.exit("mod inconnu : " + ", ".join(inconnus) + " (attendu : " + ", ".join(m for m, _ in ICONES) + ")")
for mod, f in ICONES:
    if demandes and mod.lower() not in demandes:
        continue
    chemin = os.path.join(RACINE, "mods", mod, "publication", "icon.png")
    icone = f()
    icone.save(chemin)
    print("écrit :", chemin)
    # Version 64x64 pour le tableau du README du Complete Pack (une image Markdown ne se redimensionne pas).
    petite = os.path.join(RACINE, "docs", "img", "icones", mod + "-64.png")
    os.makedirs(os.path.dirname(petite), exist_ok=True)
    icone.resize((64, 64), Image.LANCZOS).save(petite, optimize=True)
