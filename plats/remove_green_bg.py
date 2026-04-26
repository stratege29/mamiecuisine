#!/usr/bin/env python3
"""
Détourage chroma key — retire le fond vert (#00B140) des images générées.

Lit toutes les PNG dans generated_openai/ (ou dossier custom) et sauve des PNG
transparentes dans cutout/.

Algo en deux passes :
  1. Chroma key en HSV : masque les pixels dont la teinte est proche du vert
     et dont la saturation/valeur dépassent un seuil (évite de manger les jaunes).
  2. Spill suppression : atténue le reflet vert restant sur les bords du plat
     en ré-équilibrant les canaux G vs max(R, B).

Prérequis :
    pip install pillow numpy

Utilisation :
    python3 remove_green_bg.py                      # dossier par défaut
    python3 remove_green_bg.py --input generated_openai --output cutout
    python3 remove_green_bg.py --tolerance 25       # élargit/réduit le masque
    python3 remove_green_bg.py --feather 3          # adoucit les bords (px)
    python3 remove_green_bg.py --only 1 2 5         # seulement certains IDs
"""
import argparse
import sys
from pathlib import Path

try:
    import numpy as np
    from PIL import Image
except ImportError:
    sys.exit("pip install pillow numpy")

ROOT = Path(__file__).parent
DEFAULT_IN = ROOT / "generated_openai"
DEFAULT_OUT = ROOT / "cutout"

# Vert chroma key ciblé : #00B140 ≈ HSV (140°, 100%, 69%) soit H≈140 sur 360
# En HSV 0-179 (OpenCV/PIL), H vert pur ≈ 60, et #00B140 ≈ H≈70
CHROMA_HEX = "#00B140"


def hex_to_rgb(h: str) -> tuple:
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def rgb_to_hsv_np(rgb: np.ndarray) -> np.ndarray:
    """Convertit un array RGB (H, W, 3) uint8 en HSV (H, W, 3) uint8."""
    img = Image.fromarray(rgb, "RGB").convert("HSV")
    return np.array(img)


def detect_chroma_hue(hsv: np.ndarray) -> int:
    """Échantillonne les coins de l'image pour détecter la teinte moyenne du fond."""
    h = hsv[..., 0]
    samples = np.concatenate([
        h[:20, :20].ravel(),
        h[:20, -20:].ravel(),
        h[-20:, :20].ravel(),
        h[-20:, -20:].ravel(),
    ])
    # Médiane plus robuste que moyenne
    return int(np.median(samples))


def build_mask(rgb: np.ndarray, tolerance: int) -> np.ndarray:
    """
    Retourne un masque float (0 = opaque / garder, 1 = transparent / fond vert),
    doux sur les bords grâce à un seuillage progressif.
    """
    hsv = rgb_to_hsv_np(rgb)
    h, s, v = hsv[..., 0].astype(np.int32), hsv[..., 1], hsv[..., 2]

    # Détecte la teinte du fond depuis les coins (le modèle ne produit pas toujours
    # du #00B140 pur — souvent H≈67 au lieu de 100 théorique)
    target_h = detect_chroma_hue(hsv)

    dist = np.abs(h - target_h)
    dist = np.minimum(dist, 256 - dist)  # distance circulaire

    # On veut transparent SI : teinte proche du vert ET saturation + valeur suffisantes
    # (sinon on mangerait les ombres noires ou les blancs)
    hue_ok = dist < tolerance
    sat_ok = s > 60
    val_ok = v > 40

    hard_mask = (hue_ok & sat_ok & val_ok).astype(np.float32)

    # Adoucit par gradient sur la teinte (plus on est proche du vert, plus c'est transparent)
    soft = np.clip(1.0 - (dist.astype(np.float32) / tolerance), 0.0, 1.0)
    soft = soft * (s > 40).astype(np.float32) * (v > 30).astype(np.float32)

    mask = np.maximum(hard_mask, soft)
    return np.clip(mask, 0.0, 1.0)


def feather_mask(mask: np.ndarray, radius: int) -> np.ndarray:
    if radius <= 0:
        return mask
    m = Image.fromarray((mask * 255).astype(np.uint8), mode="L")
    from PIL import ImageFilter
    m = m.filter(ImageFilter.GaussianBlur(radius=radius))
    return np.array(m).astype(np.float32) / 255.0


def spill_suppress(rgb: np.ndarray, mask_green: np.ndarray) -> np.ndarray:
    """
    Atténue le reflet vert sur les bords du sujet : si G > max(R, B),
    clamp G vers max(R, B) * facteur selon l'intensité du masque.
    """
    r = rgb[..., 0].astype(np.int32)
    g = rgb[..., 1].astype(np.int32)
    b = rgb[..., 2].astype(np.int32)
    max_rb = np.maximum(r, b)

    # spill = combien G dépasse max(R, B) ; on l'atténue progressivement
    spill = np.maximum(g - max_rb, 0)
    # On applique surtout sur les zones semi-transparentes (edges)
    edge = (mask_green > 0.05) & (mask_green < 0.9)
    reduction = np.where(edge, spill * 0.8, spill * 0.2).astype(np.int32)
    new_g = np.clip(g - reduction, 0, 255).astype(np.uint8)

    out = rgb.copy()
    out[..., 1] = new_g
    return out


def process_one(in_path: Path, out_path: Path, tolerance: int, feather: int) -> None:
    img = Image.open(in_path).convert("RGB")
    rgb = np.array(img)

    green_mask = build_mask(rgb, tolerance=tolerance)
    green_mask = feather_mask(green_mask, radius=feather)

    cleaned = spill_suppress(rgb, green_mask)

    alpha = ((1.0 - green_mask) * 255).astype(np.uint8)
    rgba = np.dstack([cleaned, alpha])
    Image.fromarray(rgba, mode="RGBA").save(out_path, format="PNG", optimize=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--input", default=str(DEFAULT_IN), help=f"Dossier d'images (défaut {DEFAULT_IN.name})")
    ap.add_argument("--output", default=str(DEFAULT_OUT), help=f"Dossier de sortie (défaut {DEFAULT_OUT.name})")
    ap.add_argument("--tolerance", type=int, default=30, help="Largeur de la teinte verte masquée (défaut 30)")
    ap.add_argument("--feather", type=int, default=2, help="Adoucissement des bords en pixels (défaut 2)")
    ap.add_argument("--only", type=int, nargs="*", help="IDs de plats à traiter (début du nom de fichier)")
    args = ap.parse_args()

    in_dir = Path(args.input)
    if not in_dir.is_absolute():
        in_dir = ROOT / in_dir
    out_dir = Path(args.output)
    if not out_dir.is_absolute():
        out_dir = ROOT / out_dir
    out_dir.mkdir(exist_ok=True)

    files = sorted(in_dir.glob("*.png"))
    if args.only:
        wanted = {f"{n:02d}" for n in args.only}
        files = [f for f in files if f.name.split("_")[0] in wanted]

    if not files:
        sys.exit(f"Aucune image trouvée dans {in_dir}")

    for f in files:
        out = out_dir / f.name
        try:
            process_one(f, out, tolerance=args.tolerance, feather=args.feather)
            print(f"✓ {f.name}")
        except Exception as e:
            print(f"✗ {f.name} : {e}")

    print(f"\nTerminé. Sortie : {out_dir}")


if __name__ == "__main__":
    main()
