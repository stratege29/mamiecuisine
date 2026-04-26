#!/usr/bin/env python3
"""Liste les modèles disponibles avec ta clé Gemini, filtre ceux qui supportent les images."""
import os
import sys

try:
    from google import genai
except ImportError:
    sys.exit("pip install google-genai")

api_key = os.environ.get("GEMINI_API_KEY") or os.environ.get("GOOGLE_API_KEY")
if not api_key:
    sys.exit("export GEMINI_API_KEY=...")

client = genai.Client(api_key=api_key)

print("=== Modèles avec 'image' ou 'imagen' dans le nom ===\n")
for m in client.models.list():
    name = m.name
    methods = getattr(m, "supported_actions", None) or getattr(m, "supported_generation_methods", [])
    if "image" in name.lower() or "imagen" in name.lower():
        print(f"  {name}")
        print(f"    méthodes: {methods}")
        print()

print("\n=== Tous les modèles Gemini (non exhaustif) ===\n")
for m in client.models.list():
    if "gemini" in m.name.lower():
        print(f"  {m.name}")
