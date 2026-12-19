"""Convertit une capture brute (dossier captures\\, ignoré par git) au format de docs/captures/.

  Image  -> JPEG, 1600 px de large au plus, qualité 85 :
      python outils\\Convertir-Capture.py captures\\Capture1.png weather-orage
  Recadrage (pixels de l'image d'origine, pour retirer l'interface) :
      python outils\\Convertir-Capture.py captures\\Capture1.png weather-orage --recadrage 330,0,3330,1280
  Vidéo  -> GIF animé, 480 px de large, 12 images/s, palette optimisée (ffmpeg requis) :
      python outils\\Convertir-Capture.py captures\\clip.mp4 weather-orage --debut 3.5 --duree 6

Le nom de sortie est <nom>.jpg ou <nom>.gif dans docs/captures/. Le poids est contrôlé ici et par
outils/Verifier-Depot.py (600 Kio pour une image, 2 Mio pour un GIF). Si le GIF est trop lourd, l'outil réessaie avec
une largeur et une cadence plus faibles.
"""
import argparse
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

RACINE = Path(__file__).resolve().parent.parent
SORTIE = RACINE / "docs" / "captures"
MAX_IMAGE = 600 * 1024
MAX_GIF = 2 * 1024 * 1024 - 1024
VIDEOS = {".mp4", ".mkv", ".mov", ".avi", ".webm"}
ESSAIS_GIF = [(480, 12), (420, 10), (360, 10), (320, 8)]


def image(src: Path, dest: Path, recadrage=None):
    from PIL import Image
    im = Image.open(src).convert("RGB")
    if recadrage:
        im = im.crop(recadrage)
    if im.width > 1600:
        im = im.resize((1600, round(im.height * 1600 / im.width)), Image.LANCZOS)
    for q in (85, 78, 70, 62):
        im.save(dest, "JPEG", quality=q, optimize=True, progressive=True)
        if dest.stat().st_size <= MAX_IMAGE:
            return q
    raise SystemExit(f"{dest.name} : encore {dest.stat().st_size // 1024} Kio en qualité 62, recadrer l'image")


def gif(src: Path, dest: Path, debut: float, duree: float):
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        # winget installe ffmpeg sans toujours l'ajouter au PATH de la session
        import os
        paquets = Path(os.environ.get("LOCALAPPDATA", "")) / "Microsoft" / "WinGet" / "Packages"
        trouves = sorted(paquets.glob("Gyan.FFmpeg*/*/bin/ffmpeg.exe")) if paquets.is_dir() else []
        ffmpeg = str(trouves[-1]) if trouves else None
    if not ffmpeg:
        raise SystemExit("ffmpeg introuvable (winget install Gyan.FFmpeg)")
    with tempfile.TemporaryDirectory() as tmp:
        palette = Path(tmp) / "palette.png"
        for largeur, fps in ESSAIS_GIF:
            filtre = f"fps={fps},scale={largeur}:-1:flags=lanczos"
            temps = ["-ss", str(debut), "-t", str(duree), "-i", str(src)]
            subprocess.run([ffmpeg, "-y", "-v", "error", *temps,
                            "-vf", f"{filtre},palettegen=stats_mode=diff", str(palette)], check=True)
            subprocess.run([ffmpeg, "-y", "-v", "error", *temps, "-i", str(palette), "-lavfi",
                            f"{filtre}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle",
                            "-loop", "0", str(dest)], check=True)
            if dest.stat().st_size <= MAX_GIF:
                return largeur, fps
    raise SystemExit(f"{dest.name} : encore {dest.stat().st_size // 1024} Kio, raccourcir le clip (--duree)")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("source", type=Path)
    ap.add_argument("nom", help="<mod>-<sujet>, minuscules sans accent (ex. weather-orage)")
    ap.add_argument("--debut", type=float, default=0.0, help="vidéo : début du clip en secondes")
    ap.add_argument("--duree", type=float, default=6.0, help="vidéo : durée du clip en secondes (défaut 6)")
    ap.add_argument("--recadrage", help="image : gauche,haut,droite,bas en pixels de l'image d'origine")
    a = ap.parse_args()
    rec = tuple(int(v) for v in a.recadrage.split(",")) if a.recadrage else None
    if rec and (len(rec) != 4 or rec[0] >= rec[2] or rec[1] >= rec[3]):
        raise SystemExit("--recadrage attendu : gauche,haut,droite,bas (gauche < droite, haut < bas)")
    if not a.source.is_file():
        raise SystemExit(f"{a.source} introuvable")
    if not a.nom.isascii() or a.nom != a.nom.lower() or " " in a.nom:
        raise SystemExit("nom attendu en minuscules, sans accent ni espace")
    SORTIE.mkdir(parents=True, exist_ok=True)
    if a.source.suffix.lower() in VIDEOS:
        dest = SORTIE / f"{a.nom}.gif"
        largeur, fps = gif(a.source, dest, a.debut, a.duree)
        print(f"{dest.relative_to(RACINE)} : {dest.stat().st_size // 1024} Kio ({largeur} px, {fps} images/s)")
    else:
        dest = SORTIE / f"{a.nom}.jpg"
        q = image(a.source, dest, rec)
        print(f"{dest.relative_to(RACINE)} : {dest.stat().st_size // 1024} Kio (qualité {q})")


if __name__ == "__main__":
    sys.exit(main())
