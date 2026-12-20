# Génère les pictogrammes de la fenêtre de la garde-robe (Wardrobe, mods/Garderobe) dans mods/Garderobe/Ressources/ :
# icône du bouton (cintre et écharpe), états Débloqué (coche) / Verrouillé (cadenas), points (pièce frappée d'une
# brique) et silhouettes de repli des miniatures (chapeau, tête, sac, écharpe). Fiche : docs/design/
# personnalisation-bricktrons.md, « Fenêtre de la garde-robe (V2) », « Icônes (dessin original, Pillow) ».
# Dessin 100 % original (aucun fichier du jeu) : chaque icône est tracée sur une grille de 64 unités, suréchantillonnée
# 8 fois puis réduite (LANCZOS) pour l'anticrénelage ; la grille garde une marge pour que rien ne soit coupé.
# Contour de 2 px à 64 px, jamais moins de 1,2 px en petit.
# Sortie déterministe : relancé, le script réécrit les mêmes octets.
# Usage : python outils\Generer-Icones-Garderobe.py              (écrit les PNG)
#         python outils\Generer-Icones-Garderobe.py --verifier   (code de sortie 1 si un PNG manque ou diffère)
import io, math, os, sys
from PIL import Image, ImageDraw

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SORTIE = os.path.join(RACINE, "mods", "Garderobe", "Ressources")
SUR = 8                                   # suréchantillonnage

# Palette de la fiche.
JAUNE = (255, 217, 77)
CUIR = (115, 72, 31)
BRUN_SOMBRE = (60, 38, 18)
CREME = (245, 232, 200)
VERT = (90, 190, 90)
ARDOISE = (120, 124, 132)
CONTOUR = (25, 20, 15)
# Nuances dérivées (ombres et reflets), pour le volume.
JAUNE_OMBRE = (214, 162, 40)
JAUNE_CLAIR = (255, 240, 170)
CUIR_CLAIR = (150, 98, 48)
CREME_OMBRE = (206, 188, 150)
ARDOISE_CLAIR = (160, 164, 172)
ARDOISE_OMBRE = (92, 96, 104)
VERT_CLAIR = (140, 220, 130)


class Toile:
    """Toile suréchantillonnée : coordonnées sur une grille de 64 unités, contour donné en pixels finaux."""

    def __init__(self, taille):
        self.taille = taille
        self.px = taille * SUR
        self.c = max(1.2, 2.0 * taille / 64.0) * SUR    # épaisseur du contour, en pixels suréchantillonnés
        self.o = self.c + 0.5 * SUR                     # marge : le contour d'une forme au bord de la grille reste entier
        self.u = (self.px - 2 * self.o) / 64.0          # pixels suréchantillonnés par unité de grille
        self.img = Image.new("RGBA", (self.px, self.px), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.detail = taille >= 32                       # petits détails seulement s'ils restent lisibles

    def p(self, pts):
        return [(self.o + x * self.u, self.o + y * self.u) for x, y in pts]

    def b(self, boite):
        x0, y0, x1, y1 = boite
        return (self.o + x0 * self.u, self.o + y0 * self.u, self.o + x1 * self.u, self.o + y1 * self.u)

    def _rond(self, x, y, r, coul):
        self.d.ellipse((x - r, y - r, x + r, y + r), fill=coul)

    def _trait(self, pts, l, coul):
        # trait épais à bouts et jointures arrondis (pts déjà en pixels)
        if len(pts) > 1:
            self.d.line(pts, fill=coul, width=max(1, int(round(l))), joint="curve")
        for x, y in pts:
            self._rond(x, y, l / 2.0, coul)

    def poly(self, pts, coul, contour=True):
        q = self.p(pts)
        if contour:
            self.d.polygon(q, fill=CONTOUR)
            self._trait(q + [q[0]], 2 * self.c, CONTOUR)
        self.d.polygon(q, fill=coul)

    def ellipse(self, boite, coul, contour=True):
        x0, y0, x1, y1 = self.b(boite)
        if contour:
            self.d.ellipse((x0 - self.c, y0 - self.c, x1 + self.c, y1 + self.c), fill=CONTOUR)
        self.d.ellipse((x0, y0, x1, y1), fill=coul)

    def rect(self, boite, rayon, coul, contour=True):
        x0, y0, x1, y1 = self.b(boite)
        r = rayon * self.u
        if contour:
            self.d.rounded_rectangle((x0 - self.c, y0 - self.c, x1 + self.c, y1 + self.c), radius=r + self.c, fill=CONTOUR)
        self.d.rounded_rectangle((x0, y0, x1, y1), radius=r, fill=coul)

    def trait(self, pts, largeur, coul, contour=True):
        q = self.p(pts)
        l = largeur * self.u
        if contour:
            self._trait(q, l + 2 * self.c, CONTOUR)
        self._trait(q, l, coul)

    def finir(self):
        return self.img.resize((self.taille, self.taille), Image.LANCZOS)


def arc(cx, cy, r, a0, a1, n=24):
    """Points d'un arc de cercle, angles en degrés (0 = droite, 90 = bas, sens de l'écran)."""
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


# ---------------------------------------------------------------- icônes de l'interface

def garderobe(taille):
    # Cintre jaune château (crochet et triangle), une petite écharpe brune pendue à la barre.
    t = Toile(taille)
    fil = 5.0 if taille >= 32 else 6.5
    crochet = arc(32, 11, 6, 90, -172)                   # du cou, par la droite et le haut, ouvert en bas à gauche
    t.trait([(32, 23)] + crochet, fil, JAUNE)
    t.trait([(32, 22), (5, 41), (59, 41), (32, 22)], fil, JAUNE)
    # écharpe : passée sur la barre, deux pans qui pendent
    t.poly([(19, 37), (41, 37), (42, 45), (18, 45)], CUIR)                       # boucle sur la barre
    t.poly([(19, 43), (30, 43), (28, 61), (17, 59)], CUIR)                       # pan gauche, long
    t.poly([(31, 43), (42, 43), (46, 55), (35, 57)], CUIR_CLAIR)                 # pan droit, plus court
    if t.detail:
        t.trait([(18.6, 53), (28.9, 54.4)], 2.2, CREME, contour=False)          # rayures de laine
        t.trait([(33.3, 51), (44.0, 49.6)], 2.2, CREME, contour=False)
        t.trait([(20, 39.5), (40, 39.5)], 1.6, CUIR_CLAIR, contour=False)       # pli de la boucle
    return t.finir()


def coche(taille):
    # Coche verte épaisse dans un rond crème.
    t = Toile(taille)
    t.ellipse((5, 5, 59, 59), CREME)
    t.ellipse((10, 10, 54, 54), CREME_OMBRE, contour=False)
    t.ellipse((11, 9, 53, 51), CREME, contour=False)
    t.trait([(18, 33), (28, 43), (46, 21)], 10, VERT)
    if t.detail:
        t.trait([(19.5, 31.5), (28, 40)], 2.5, VERT_CLAIR, contour=False)
    return t.finir()


def cadenas(taille):
    # Cadenas gris ardoise, anse ronde, trou de serrure sombre.
    t = Toile(taille)
    anse = [(20, 32)] + arc(32, 23, 12, 180, 360) + [(44, 32)]
    t.trait(anse, 7, ARDOISE)
    t.rect((11, 28, 53, 59), 6, ARDOISE)
    t.rect((14, 31, 50, 36), 2.5, ARDOISE_CLAIR, contour=False)                 # reflet du haut
    t.rect((14, 52, 50, 56), 2.5, ARDOISE_OMBRE, contour=False)                 # ombre du bas
    t.ellipse((27.5, 37.5, 36.5, 46.5), CONTOUR, contour=False)
    t.poly([(29.5, 44), (34.5, 44), (36, 52), (28, 52)], CONTOUR, contour=False)
    return t.finir()


def points(taille):
    # Pièce jaune frappée d'une brique à deux tenons.
    t = Toile(taille)
    t.ellipse((3, 3, 61, 61), JAUNE_OMBRE)
    t.ellipse((3, 3, 61, 58), JAUNE, contour=False)                             # tranche visible en bas
    if t.detail:
        t.ellipse((9, 8, 55, 52), JAUNE_OMBRE, contour=False)                   # listel
        t.ellipse((11, 10, 53, 50), JAUNE, contour=False)
        t.trait(arc(32, 30, 23, 200, 250, 8), 2.5, JAUNE_CLAIR, contour=False)  # reflet
    # la brique : corps et deux tenons, en brun cuir ; à 16 px, brun sombre sans contour pour rester nette
    if taille < 24:
        t.rect((13, 28, 51, 46), 2, BRUN_SOMBRE, contour=False)              # tenons collés au corps :
        t.rect((17, 19, 29, 30), 1.5, BRUN_SOMBRE, contour=False)            # une seule forme, pas deux « yeux »
        t.rect((35, 19, 47, 30), 1.5, BRUN_SOMBRE, contour=False)
    else:
        t.rect((15, 28, 49, 43), 2, CUIR)
        t.rect((19, 20, 28, 26), 1.5, CUIR)
        t.rect((36, 20, 45, 26), 1.5, CUIR)
        t.trait([(18, 31), (46, 31)], 1.8, CUIR_CLAIR, contour=False)
    return t.finir()


# ---------------------------------------------------------------- silhouettes de repli (128 px)

def repli_chapeau(taille):
    # Chapeau à large bord et calotte cabossée, ruban plus sombre.
    t = Toile(taille)
    t.ellipse((3, 40, 61, 55), CREME)                                            # bord
    t.poly([(18, 45), (20, 18), (26, 12), (32, 15), (38, 12), (44, 18), (46, 45)], CREME)
    t.poly([(19.2, 34), (44.8, 34), (45.6, 42), (18.4, 42)], CREME_OMBRE, contour=False)   # ruban
    t.ellipse((14, 41, 50, 49), CREME_OMBRE, contour=False)                      # ombre de la calotte sur le bord
    t.poly([(18.5, 39), (45.5, 39), (46, 45), (18, 45)], CREME, contour=False)
    t.trait([(18.4, 42), (45.6, 42)], 1.2, CONTOUR, contour=False)
    t.trait([(19.2, 34), (44.8, 34)], 1.2, CONTOUR, contour=False)
    return t.finir()


def repli_tete(taille):
    # Tête ronde de Bricktron sur des épaules, deux yeux.
    t = Toile(taille)
    t.poly([(14, 62), (16, 52), (24, 47), (40, 47), (48, 52), (50, 62)], CREME)  # épaules
    t.rect((26, 40, 38, 50), 3, CREME)                                           # cou
    t.ellipse((12, 4, 52, 44), CREME)                                            # tête
    t.ellipse((15, 7, 49, 40), CREME, contour=False)
    t.ellipse((22, 20, 28, 28), CONTOUR, contour=False)                          # yeux
    t.ellipse((36, 20, 42, 28), CONTOUR, contour=False)
    return t.finir()


def repli_sac(taille):
    # Sac de toile ventru, col noué d'un cordon, haut évasé.
    t = Toile(taille)
    t.poly([(22, 6), (32, 11), (42, 6), (40, 20), (24, 20)], CREME)             # haut évasé
    t.ellipse((9, 18, 55, 62), CREME)                                            # panse
    t.poly([(23, 15), (41, 15), (45, 26), (19, 26)], CREME)                      # col
    t.ellipse((12, 22, 52, 60), CREME, contour=False)
    t.trait([(21, 20), (43, 20)], 4, CREME_OMBRE)                                # cordon
    t.trait([(43, 20), (48, 28)], 2.5, CREME_OMBRE)
    t.trait(arc(32, 41, 16, 60, 130, 10), 2, CREME_OMBRE, contour=False)         # pli de la toile
    return t.finir()


def repli_echarpe(taille):
    # Écharpe nouée vue de trois quarts : anneau autour du cou (vide au milieu), deux pans rayés et frangés.
    t = Toile(taille)
    vide = (0, 0, 0, 0)
    t.poly([(21, 22), (31, 24), (25, 55), (14, 52)], CREME_OMBRE)               # pan arrière
    t.ellipse((7, 6, 57, 32), CREME)                                             # anneau
    t.ellipse((11, 10, 53, 22), CREME_OMBRE, contour=False)                      # intérieur de l'anneau, dans l'ombre
    c = t.c / t.u
    x0, y0, x1, y1 = t.b((17 - c, 11 - c, 47 + c, 21 + c))
    t.d.ellipse((x0, y0, x1, y1), fill=CONTOUR)
    x0, y0, x1, y1 = t.b((17, 11, 47, 21))
    t.d.ellipse((x0, y0, x1, y1), fill=vide)                                     # le cou : vide
    t.poly([(30, 24), (42, 24), (45, 59), (33, 59)], CREME)                     # pan avant
    t.poly([(28, 21), (44, 21), (43, 29), (29, 29)], CREME)                     # noeud
    for y in (38, 48):                                                           # rayures
        t.trait([(31.6, y), (43.3, y)], 2.6, CREME_OMBRE, contour=False)
    for x in (35, 38.5, 42):                                                     # franges
        t.trait([(x, 59), (x + 0.5, 63)], 1.4, CONTOUR, contour=False)
    return t.finir()


ICONES = (
    ("garderobe", garderobe, (64, 32, 24)),
    ("coche", coche, (32, 24)),
    ("cadenas", cadenas, (32, 24)),
    ("points", points, (32, 24, 16)),
    ("repli_chapeau", repli_chapeau, (128,)),
    ("repli_tete", repli_tete, (128,)),
    ("repli_sac", repli_sac, (128,)),
    ("repli_echarpe", repli_echarpe, (128,)),
)


def octets(img):
    tampon = io.BytesIO()
    img.save(tampon, format="PNG")                       # pas d'horodatage : sortie stable
    return tampon.getvalue()


def main():
    verifier = "--verifier" in sys.argv[1:]
    inconnus = [a for a in sys.argv[1:] if a != "--verifier"]
    if inconnus:
        sys.exit("argument inconnu : " + ", ".join(inconnus) + " (attendu : --verifier)")
    differents = []
    if not verifier:
        os.makedirs(SORTIE, exist_ok=True)
    for nom, dessin, tailles in ICONES:
        for taille in tailles:
            chemin = os.path.join(SORTIE, "%s_%d.png" % (nom, taille))
            donnees = octets(dessin(taille))
            if verifier:
                try:
                    with open(chemin, "rb") as f:
                        actuel = f.read()
                except OSError:
                    actuel = None
                if actuel != donnees:
                    differents.append(os.path.relpath(chemin, RACINE))
            else:
                with open(chemin, "wb") as f:
                    f.write(donnees)
                print("écrit :", os.path.relpath(chemin, RACINE))
    if verifier:
        if differents:
            print("PNG absents ou pas à jour (lancer python outils/Generer-Icones-Garderobe.py) :")
            for c in differents:
                print("  " + c)
            sys.exit(1)
        print("pictogrammes de la garde-robe à jour")


if __name__ == "__main__":
    main()
