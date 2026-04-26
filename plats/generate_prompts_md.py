import json
from pathlib import Path

p = Path("/sessions/serene-bold-galileo/mnt/plats/prompts.json")
data = json.loads(p.read_text(encoding="utf-8"))

prefix = data["metadata"]["style_prefix"]
suffix = data["metadata"]["background_suffix"]

lines = []
lines.append("# Prompts Gemini — 50 plats ivoiriens (assets de jeu)\n")
lines.append(f"**Style :** {prefix}\n")
lines.append(f"**Fond :** {suffix}\n")
lines.append("**Ratio recommandé :** 1:1 (carré)\n")
lines.append("\nCopie-colle chaque prompt dans Gemini (ou Google AI Studio) un par un. Choisis 'Image' comme type de sortie.\n")
lines.append("\n---\n")

for d in data["dishes"]:
    full = f"{prefix} {d['prompt_core']} {suffix}"
    lines.append(f"\n## {d['id']}. {d['name']}\n")
    lines.append(f"**Fichier suggéré :** `{d['slug']}.png`\n")
    lines.append(f"\n```\n{full}\n```\n")

out = Path("/sessions/serene-bold-galileo/mnt/plats/prompts.md")
out.write_text("".join(lines), encoding="utf-8")
print(f"Written {out} — {len(data['dishes'])} dishes")
