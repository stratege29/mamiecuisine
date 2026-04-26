#!/usr/bin/env python3
"""
Générateur d'images pour le jeu Mamie Cuisine (plats ivoiriens).

Utilise l'API Google Gemini (modèle gemini-2.5-flash-image-preview, aka "Nano Banana").
Lit prompts.json, applique le préfixe (style game asset) et le suffixe (fond vert chroma key),
et enregistre une image PNG par plat dans ./generated/.

Prérequis :
    pip install google-genai pillow

Utilisation :
    export GEMINI_API_KEY="votre_clé"
    python3 generate_images.py            # génère les 50 images
    python3 generate_images.py --only 1 2 # seulement plats 1 et 2
    python3 generate_images.py --resume   # saute les fichiers déjà générés
"""

import argparse
import json
import os
import sys
import time
from pathlib import Path
from io import BytesIO

try:
    from google import genai
except ImportError:
    sys.exit("Installe d'abord : pip install google-genai pillow")

from PIL import Image

ROOT = Path(__file__).parent
PROMPTS_FILE = ROOT / "prompts.json"
OUT_DIR = ROOT / "generated"
# Modèles image dispos (vérifiés via list_models.py) :
#   gemini-2.5-flash-image          — stable, rapide, par défaut
#   gemini-3.1-flash-image-preview  — plus récent, qualité améliorée
#   gemini-3-pro-image-preview      — meilleure qualité, plus lent/cher
DEFAULT_MODEL = "gemini-2.5-flash-image"


def build_prompt(prefix: str, core: str, suffix: str) -> str:
    return f"{prefix} {core} {suffix}"


def generate_one(client, model: str, prompt: str, out_path: Path, retries: int = 3) -> bool:
    for attempt in range(1, retries + 1):
        try:
            response = client.models.generate_content(
                model=model,
                contents=prompt,
            )
            for part in response.candidates[0].content.parts:
                if getattr(part, "inline_data", None) and part.inline_data.data:
                    image = Image.open(BytesIO(part.inline_data.data))
                    image.save(out_path, format="PNG")
                    return True
            print(f"  ! Pas d'image dans la réponse (tentative {attempt})")
        except Exception as e:
            print(f"  ! Erreur (tentative {attempt}) : {e}")
        time.sleep(2 * attempt)
    return False


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", type=int, nargs="*", help="IDs de plats à générer (défaut: tous)")
    parser.add_argument("--resume", action="store_true", help="Saute les images déjà présentes")
    parser.add_argument("--model", default=DEFAULT_MODEL,
                        help=f"Modèle Gemini (défaut: {DEFAULT_MODEL}). "
                             "Essais: gemini-3.1-flash-image-preview, gemini-3-pro-image-preview")
    args = parser.parse_args()

    api_key = os.environ.get("GEMINI_API_KEY") or os.environ.get("GOOGLE_API_KEY")
    if not api_key:
        sys.exit("Définis GEMINI_API_KEY dans ton environnement.")

    data = json.loads(PROMPTS_FILE.read_text(encoding="utf-8"))
    prefix = data["metadata"]["style_prefix"]
    suffix = data["metadata"]["background_suffix"]
    dishes = data["dishes"]

    if args.only:
        dishes = [d for d in dishes if d["id"] in args.only]

    OUT_DIR.mkdir(exist_ok=True)
    client = genai.Client(api_key=api_key)

    ok, fail = 0, 0
    for d in dishes:
        out = OUT_DIR / f"{d['id']:02d}_{d['slug']}.png"
        if args.resume and out.exists():
            print(f"[{d['id']:02d}] {d['name']} — déjà généré, skip")
            continue
        print(f"[{d['id']:02d}] {d['name']} -> {out.name}")
        prompt = build_prompt(prefix, d["prompt_core"], suffix)
        if generate_one(client, args.model, prompt, out):
            ok += 1
        else:
            fail += 1
        time.sleep(1)  # petit délai pour respecter le rate limit

    print(f"\nTerminé : {ok} OK, {fail} échecs")


if __name__ == "__main__":
    main()
