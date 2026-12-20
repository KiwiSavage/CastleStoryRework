"""Bannière du Complete Pack : mosaïque 2x2 de captures du dépôt et bandeau titre (polices Georgia de Windows).

Usage : python outils\\Generer-Banniere-Pack.py docs\\captures docs\\captures\\pack-banniere.jpg
Aperçu du dépôt GitHub (Settings > Social preview, à déposer à la main) :
        python outils\\Generer-Banniere-Pack.py docs\\captures docs\\captures\\apercu-github.jpg --taille 1280x640 --titre "Castle Story Rework"
"""
import argparse
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ap = argparse.ArgumentParser()
ap.add_argument("captures")
ap.add_argument("sortie")
ap.add_argument("--taille", default="1600x900", help="LARGEURxHAUTEUR (1600x900 par défaut)")
ap.add_argument("--titre", default="Castle Story Rework – Complete Pack")
args = ap.parse_args()
cap, sortie = args.captures, args.sortie
L, H = (int(v) for v in args.taille.lower().split("x"))
G = 6
k = H / 900  # échelle du bandeau et des polices, réglés pour 900 px de haut
images = ["weather-pluie-cristal.jpg", "arcane-portail.jpg", "logistics-brouettes.jpg", "arcane-autel.jpg"]

def couvrir(img, w, h):
    r = max(w / img.width, h / img.height)
    img = img.resize((round(img.width * r), round(img.height * r)), Image.LANCZOS)
    x, y = (img.width - w) // 2, (img.height - h) // 2
    return img.crop((x, y, x + w, y + h))

fond = Image.new("RGB", (L, H), (18, 16, 22))
cw, ch = (L - G) // 2, (H - G) // 2
for i, nom in enumerate(images):
    im = couvrir(Image.open(f"{cap}/{nom}").convert("RGB"), cw, ch)
    fond.paste(im, ((i % 2) * (cw + G), (i // 2) * (ch + G)))

# Bandeau central sombre et flou, puis titre.
bh = round(190 * k)
y0 = (H - bh) // 2
bande = fond.crop((0, y0, L, y0 + bh)).filter(ImageFilter.GaussianBlur(14))
voile = Image.new("RGB", bande.size, (12, 10, 18))
fond.paste(Image.blend(bande, voile, 0.62), (0, y0))
d = ImageDraw.Draw(fond)
d.line((0, y0, L, y0), fill=(214, 170, 70), width=3)
d.line((0, y0 + bh, L, y0 + bh), fill=(214, 170, 70), width=3)

titre = ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf", round(66 * k))
sous = ImageFont.truetype("C:/Windows/Fonts/georgia.ttf", round(34 * k))
def centre(texte, police, y, couleur):
    w = d.textlength(texte, font=police)
    d.text(((L - w) / 2 + 3, y + 3), texte, font=police, fill=(0, 0, 0))
    d.text(((L - w) / 2, y), texte, font=police, fill=couleur)
centre(args.titre, titre, y0 + round(26 * k), (240, 200, 100))
centre("Smarter Bricktrons  ·  Logistics  ·  Arcane  ·  Weather  ·  Performance", sous, y0 + round(120 * k), (235, 232, 225))
fond.save(sortie, "JPEG", quality=86, optimize=True, progressive=True)
print(sortie, fond.size)
