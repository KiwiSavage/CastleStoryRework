"""Bannière du Complete Pack : mosaïque 2x2 de captures du dépôt et bandeau titre (polices Georgia de Windows).

Usage : python outils\\Generer-Banniere-Pack.py docs\\captures docs\\captures\\pack-banniere.jpg
"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

cap = sys.argv[1]
sortie = sys.argv[2]
L, H, G = 1600, 900, 6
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
bh = 190
y0 = (H - bh) // 2
bande = fond.crop((0, y0, L, y0 + bh)).filter(ImageFilter.GaussianBlur(14))
voile = Image.new("RGB", bande.size, (12, 10, 18))
fond.paste(Image.blend(bande, voile, 0.62), (0, y0))
d = ImageDraw.Draw(fond)
d.line((0, y0, L, y0), fill=(214, 170, 70), width=3)
d.line((0, y0 + bh, L, y0 + bh), fill=(214, 170, 70), width=3)

titre = ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf", 66)
sous = ImageFont.truetype("C:/Windows/Fonts/georgia.ttf", 34)
def centre(texte, police, y, couleur):
    w = d.textlength(texte, font=police)
    d.text(((L - w) / 2 + 3, y + 3), texte, font=police, fill=(0, 0, 0))
    d.text(((L - w) / 2, y), texte, font=police, fill=couleur)
centre("Castle Story Rework – Complete Pack", titre, y0 + 26, (240, 200, 100))
centre("Smarter Bricktrons  ·  Logistics  ·  Arcane  ·  Weather  ·  Performance", sous, y0 + 120, (235, 232, 225))
fond.save(sortie, "JPEG", quality=86, optimize=True, progressive=True)
print(sortie, fond.size)
