# Génère les pictogrammes de la fenêtre de la garde-robe (Wardrobe, mods/Garderobe) dans mods/Garderobe/Ressources/ :
# icône du bouton (cintre et écharpe), états Débloqué (coche) / Verrouillé (cadenas), points (pièce frappée d'une
# brique), silhouettes de repli des miniatures (chapeau, tête, sac, écharpe) et icônes des neuf boutons du sous-menu
# « Garde-robe » de la roue du Bricktron (roue_*_64, posées par GarderobeRoue sur les boutons CsrGarderobe*). Fiche : docs/design/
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
ROUGE = (205, 64, 52)
BLEU = (80, 140, 225)
ROSE = (225, 95, 160)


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


# ---------------------------------------------------------------- boutons de la roue (64 px)

def _chapeau(t, dx, dy, k, coul=CUIR, ombre=BRUN_SOMBRE):
    # petit chapeau à bord (calotte et ruban), décalé de (dx, dy), échelle k
    def q(pts):
        return [(dx + x * k, dy + y * k) for x, y in pts]
    t.poly(q([(2, 34), (46, 34), (46, 40), (2, 40)]), coul)                         # bord
    t.poly(q([(11, 35), (13, 12), (18, 7), (24, 10), (30, 7), (35, 12), (37, 35)]), coul)
    t.poly(q([(12, 27), (36, 27), (36.6, 33), (11.4, 33)]), ombre, contour=False)   # ruban


def _fleche(t, vers_droite, y=50):
    # flèche jaune horizontale sous le chapeau
    if vers_droite:
        t.poly([(8, y - 4), (40, y - 4), (40, y - 11), (58, y), (40, y + 11), (40, y + 4), (8, y + 4)], JAUNE)
    else:
        t.poly([(56, y - 4), (24, y - 4), (24, y - 11), (6, y), (24, y + 11), (24, y + 4), (56, y + 4)], JAUNE)


def roue_chapeau_prec(taille):
    # Chapeau brun, flèche jaune vers la gauche.
    t = Toile(taille)
    _chapeau(t, 8, 0, 1.0)
    _fleche(t, False)
    return t.finir()


def roue_chapeau_suiv(taille):
    # Chapeau brun, flèche jaune vers la droite.
    t = Toile(taille)
    _chapeau(t, 8, 0, 1.0)
    _fleche(t, True)
    return t.finir()


def roue_teinte(taille):
    # Pinceau en diagonale (manche cuir, virole ardoise, poils trempés) et trois gouttes de couleur.
    t = Toile(taille)
    t.trait([(52, 6), (30, 28)], 7, CUIR)                                            # manche
    t.poly([(27, 23), (35, 31), (30, 36), (22, 28)], ARDOISE)                       # virole
    t.poly([(22, 28), (30, 36), (20, 46), (10, 50), (14, 40)], ROSE)                # poils
    t.ellipse((40, 42, 50, 52), BLEU)                                                # gouttes
    t.ellipse((50, 30, 58, 38), JAUNE)
    t.ellipse((30, 50, 38, 58), VERT)
    return t.finir()


def roue_sac(taille):
    # Sac de toile brun noué d'un cordon crème.
    t = Toile(taille)
    t.poly([(22, 5), (32, 10), (42, 5), (40, 19), (24, 19)], CUIR_CLAIR)
    t.ellipse((9, 17, 55, 61), CUIR)
    t.poly([(23, 14), (41, 14), (45, 25), (19, 25)], CUIR)
    t.trait([(21, 19), (43, 19)], 4, CREME)
    t.trait([(43, 19), (49, 28)], 2.5, CREME)
    if t.detail:
        t.trait(arc(32, 40, 16, 60, 130, 10), 2, CUIR_CLAIR, contour=False)
    return t.finir()


def roue_prenom(taille):
    # Étiquette crème inclinée, œillet et ficelle, deux lignes d'écriture.
    t = Toile(taille)
    t.trait([(10, 8), (18, 20)], 2.2, CUIR)                                          # ficelle
    t.poly([(18, 16), (58, 36), (50, 54), (8, 34), (8, 22)], CREME)                 # étiquette
    t.ellipse((13, 23, 19, 29), CONTOUR, contour=False)                              # œillet
    t.trait([(24, 30), (46, 41)], 2.4, BRUN_SOMBRE, contour=False)                  # écriture
    t.trait([(22, 37), (40, 46)], 2.4, BRUN_SOMBRE, contour=False)
    return t.finir()


def roue_tous(taille):
    # Trois chapeaux identiques en rang : la même tenue copiée sur plusieurs Bricktrons.
    t = Toile(taille)
    _chapeau(t, 0, 4, 0.55, CUIR_CLAIR)
    _chapeau(t, 36, 4, 0.55, CUIR_CLAIR)
    _chapeau(t, 15, 26, 0.72)
    return t.finir()


def roue_retirer(taille):
    # Chapeau brun barré d'une croix rouge.
    t = Toile(taille)
    _chapeau(t, 8, 4, 1.0)
    t.trait([(12, 12), (52, 52)], 7, ROUGE)
    t.trait([(52, 12), (12, 52)], 7, ROUGE)
    return t.finir()


def roue_retirer_tous(taille):
    # Trois chapeaux en rang (la troupe entière) au-dessus d'une croix rouge : tout retirer pour tous.
    t = Toile(taille)
    _chapeau(t, 0, 2, 0.44, CUIR_CLAIR)
    _chapeau(t, 21, 2, 0.44)
    _chapeau(t, 42, 2, 0.44, CUIR_CLAIR)
    t.trait([(19, 30), (45, 58)], 6.5, ROUGE)
    t.trait([(45, 30), (19, 58)], 6.5, ROUGE)
    return t.finir()


def roue_debloquer(taille):
    # Cadenas jaune ouvert (anse relevée à droite).
    t = Toile(taille)
    anse = [(20, 30)] + arc(32, 19, 12, 180, 360) + [(44, 22)]
    t.trait(anse, 7, ARDOISE)
    t.rect((11, 30, 53, 60), 6, JAUNE)
    t.rect((14, 33, 50, 38), 2.5, JAUNE_CLAIR, contour=False)
    t.rect((14, 54, 50, 57), 2.5, JAUNE_OMBRE, contour=False)
    t.ellipse((27.5, 39.5, 36.5, 48.5), CONTOUR, contour=False)
    t.poly([(29.5, 46), (34.5, 46), (36, 54), (28, 54)], CONTOUR, contour=False)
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
    ("roue_chapeau_prec", roue_chapeau_prec, (64,)),
    ("roue_chapeau_suiv", roue_chapeau_suiv, (64,)),
    ("roue_teinte", roue_teinte, (64,)),
    ("roue_sac", roue_sac, (64,)),
    ("roue_prenom", roue_prenom, (64,)),
    ("roue_tous", roue_tous, (64,)),
    ("roue_retirer", roue_retirer, (64,)),
    ("roue_retirer_tous", roue_retirer_tous, (64,)),
    ("roue_debloquer", roue_debloquer, (64,)),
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
