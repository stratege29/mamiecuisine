#!/usr/bin/env python3
"""
Générateur d'images pour le jeu Mamie Cuisine (plats ivoiriens) — version OpenAI.

Utilise l'API OpenAI Images (gpt-image-1 par défaut, ou dall-e-3).
Lit prompts.json, applique le préfixe (style game asset) et le suffixe (fond vert chroma key),
et enregistre une image PNG par plat dans ./generated_openai/.

Prérequis :
    pip install openai pillow

Clé API : récupère-la sur https://platform.openai.com/api-keys

Utilisation :
    export OPENAI_API_KEY="sk-..."
    python3 generate_images_openai.py                    # 50 images (gpt-image-1)
    python3 generate_images_openai.py --only 1 2         # plats 1 et 2
    python3 generate_images_openai.py --resume           # reprend en sautant les existants
    python3 generate_images_openai.py --model dall-e-3   # force DALL-E 3
    python3 generate_images_openai.py --size 1024x1024   # taille (défaut 1024x1024)
    python3 generate_images_openai.py --quality high     # gpt-image-1 : low/medium/high/auto

Modèles et coûts indicatifs (avril 2026) :
    gpt-image-1   qualité "high"    : ~$0.17/image carrée  → 50 plats ≈ $8.50
    gpt-image-1   qualité "medium"  : ~$0.04/image         → 50 plats ≈ $2.00
    gpt-image-1   qualité "low"     : ~$0.011/image        → 50 plats ≈ $0.55
    dall-e-3      qualité "standard": ~$0.04/image         → 50 plats ≈ $2.00
    dall-e-3      qualité "hd"      : ~$0.08/image         → 50 plats ≈ $4.00
"""

import argparse
import base64
import json
import os
import sys
import time
from io import BytesIO
from pathlib import Path

try:
    from openai import OpenAI
except ImportError:
    sys.exit("Installe d'abord : pip install openai pillow")

from PIL import Image

ROOT = Path(__file__).parent
DEFAULT_PROMPTS_FILE = ROOT / "prompts_v3.json"
OUT_DIR = ROOT / "generated_openai"
DEFAULT_MODEL = "gpt-image-1"
DEFAULT_SIZE = "1024x1024"
DEFAULT_QUALITY = "medium"  # gpt-image-1 : low|medium|high|auto ; dall-e-3 : standard|hd


def build_prompt(prefix: str, core: str, suffix: str) -> str:
    return f"{prefix} {core} {suffix}"


def _save_b64(b64_data: str, out_path: Path) -> None:
    image_bytes = base64.b64decode(b64_data)
    image = Image.open(BytesIO(image_bytes))
    image.save(out_path, format="PNG")


def generate_one(client: OpenAI, model: str, size: str, quality: str,
                 prompt: str, out_path: Path, retries: int = 3) -> bool:
    params = {"model": model, "prompt": prompt, "size": size, "n": 1}

    if model == "gpt-image-1":
        params["quality"] = quality  # low|medium|high|auto
    elif model.startswith("dall-e"):
        # DALL-E 3 accepte standard|hd
        params["quality"] = "hd" if quality == "high" else "standard"
        params["response_format"] = "b64_json"

    for attempt in range(1, retries + 1):
        try:
            response = client.images.generate(**params)
            b64 = response.data[0].b64_json
            if not b64 and hasattr(response.data[0], "url"):
                # fallback rarement : télécharger depuis l'URL
                import urllib.request
                urllib.request.urlretrieve(response.data[0].url, out_path)
                return True
            _save_b64(b64, out_path)
            return True
        except Exception as e:
            print(f"  ! Erreur (tentative {attempt}) : {e}")
            time.sleep(2 * attempt)
    return False


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", type=int, nargs="*", help="IDs de plats à générer (défaut: tous)")
    parser.add_argument("--resume", action="store_true", help="Saute les images déjà présentes")
    parser.add_argument("--model", default=DEFAULT_MODEL, help=f"Modèle (défaut: {DEFAULT_MODEL}). Alternative: dall-e-3")
    parser.add_argument("--size", default=DEFAULT_SIZE, help="1024x1024 | 1024x1536 | 1536x1024 (gpt-image-1) ; 1024x1024 | 1024x1792 | 1792x1024 (dall-e-3)")
    parser.add_argument("--quality", default=DEFAULT_QUALITY, help="gpt-image-1: low|medium|high|auto ; dall-e-3: standard|hd")
    parser.add_argument("--prompts", default=str(DEFAULT_PROMPTS_FILE), help=f"Fichier JSON de prompts (défaut: {DEFAULT_PROMPTS_FILE.name})")
    args = parser.parse_args()

    api_key = os.environ.get("OPENAI_API_KEY")
    if not api_key:
        sys.exit("Définis OPENAI_API_KEY dans ton environnement.")

    prompts_file = Path(args.prompts)
    if not prompts_file.is_absolute():
        prompts_file = ROOT / prompts_file
    data = json.loads(prompts_file.read_text(encoding="utf-8"))
    prefix = data["metadata"]["style_prefix"]
    suffix = data["metadata"]["background_suffix"]
    dishes = data["dishes"]

    if args.only:
        dishes = [d for d in dishes if d["id"] in args.only]

    OUT_DIR.mkdir(exist_ok=True)
    client = OpenAI(api_key=api_key)

    print(f"Modèle : {args.model} | Taille : {args.size} | Qualité : {args.quality}")
    print(f"Sortie : {OUT_DIR}\n")

    ok, fail = 0, 0
    for d in dishes:
        out = OUT_DIR / f"{d['id']:02d}_{d['slug']}.png"
        if args.resume and out.exists():
            print(f"[{d['id']:02d}] {d['name']} — déjà généré, skip")
            continue
        print(f"[{d['id']:02d}] {d['name']} -> {out.name}")
        prompt = build_prompt(prefix, d["prompt_core"], suffix)
        if generate_one(client, args.model, args.size, args.quality, prompt, out):
            ok += 1
        else:
            fail += 1
        time.sleep(1)

    print(f"\nTerminé : {ok} OK, {fail} échecs")


if __name__ == "__main__":
    main()
