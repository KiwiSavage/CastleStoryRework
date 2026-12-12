# Génère les icônes 256x256 des paquets (Thunderstore exige un PNG 256x256) dans mods/<Mod>/publication/icon.png.
# Fond commun (pierre, bandeau du nom du mod). Depuis IA 0.41.0 : l'échelle (docs/img/echelle-icone.png) passe à
# Logistique, IA dessine un engrenage, Magique un cristal bleu.
# Usage : python outils\Generer-Icones.py
import math, os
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
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((18, 192, T - 19, 240), radius=14, fill=(30, 33, 42), outline=(214, 170, 90), width=3)
    taille = 34
    f = police(taille)
    while d.textlength(texte, font=f) > T - 56 and taille > 18:   # noms longs (LOGISTIQUE) : police réduite
        taille -= 2
        f = police(taille)
    l = d.textlength(texte, font=f)
    d.text(((T - l) / 2, 196 + (34 - taille) // 2), texte, font=f, fill=(245, 228, 190))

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
    bandeau(img, "AI")
    return img

def logistique():
    img = fond((112, 92, 64, 255))
    ech = Image.open(os.path.join(RACINE, "docs", "img", "echelle-icone.png")).convert("RGBA").resize((176, 176), Image.LANCZOS)
    img.alpha_composite(ech, (40, 12))
    bandeau(img, "LOGISTIQUE")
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
    bandeau(img, "MAGIQUE")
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
    bandeau(img, "PERF")
    return img

def diag():
    img = fond((110, 78, 70, 255))
    d = ImageDraw.Draw(img)
    pts = [(30, 140), (70, 140), (88, 90), (110, 170), (132, 60), (152, 140), (226, 140)]
    d.line(pts, fill=(250, 220, 120), width=9, joint="curve")
    d.ellipse((120, 40, 200, 120), outline=(240, 240, 240), width=9)
    d.line((190, 112, 222, 150), fill=(240, 240, 240), width=14)
    bandeau(img, "DIAG")
    return img

for mod, f in (("AI", ia), ("Perf", perf), ("Diag", diag), ("Logistique", logistique), ("Magique", magique)):
    chemin = os.path.join(RACINE, "mods", mod, "publication", "icon.png")
    f().save(chemin)
    print("écrit :", chemin)
