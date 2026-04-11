# Prompts de generation d'assets - Hostess Screen Phase 1

Style global : modern cartoon, fun & colorful, mobile puzzle game UI (style Royal Match / Cookie Run Kingdom), pas de texte dans l'image.

---

## 1. hostess_bg.png (Background gradient + bokeh)

**Dimensions** : 1080 x 1920 px
**Format** : PNG 24-bit, pas de transparence
**Import Unity** : Sprite (2D and UI), Mesh Type = Full Rect, Filter = Bilinear, Max Size = 1024

### Prompt Gemini / Nano / Banana :

```
A vibrant modern background for a mobile cooking game character dialogue screen. Smooth vertical gradient from warm amber-orange (#F5A623) at the top to rich sunset coral (#E8634A) at the bottom. Scattered soft bokeh circles and sparkles floating across the image, in white and pale gold, with varying sizes (small to medium), slightly blurred, like warm kitchen light particles. A subtle radial glow in the center where the character will stand. No patterns, no geometry, no wax print. Dreamy, warm, inviting atmosphere. Think Royal Match or Cookie Run Kingdom character screens. No text, no characters, no food. Vertical 9:16 ratio. Clean modern mobile game UI background.
```

---

## 2. bubble_rounded.png (Bulle de dialogue moderne)

**Dimensions** : 512 x 256 px (sera slice en 9-patch)
**Format** : PNG 32-bit avec transparence
**Import Unity** : Sprite, Mesh Type = Full Rect, **9-Slice borders** : L=40 R=40 T=40 B=40

### Prompt Gemini / Nano / Banana :

```
A modern speech bubble for a mobile game dialogue UI. Rounded rectangle with thick smooth corners (border-radius ~40px). Pure white fill with very subtle warm tint (#FFFDF8). Soft drop shadow underneath (diffuse, 6px offset down, 20% opacity, slightly warm-toned). A thin playful outline in light peach-orange (#F5C6A0, 2px). No tail, no arrow, no text inside. Clean, bubbly, fun mobile game style like Candy Crush or Royal Match. Transparent background. 2:1 aspect ratio.
```

### Alternative manuelle :
Figma : rectangle arrondi 512x256, fill #FFFDF8, corner radius 40px, stroke 2px #F5C6A0, drop shadow (0, 6, 12, rgba(180,100,50,0.12)). Exporter PNG.

---

## 3. bubble_tail.png (Queue de bulle pointant vers le haut)

**Dimensions** : 120 x 60 px
**Format** : PNG 32-bit avec transparence
**Import Unity** : Sprite, Mesh Type = Full Rect, Pivot = Bottom Center

### Prompt Gemini / Nano / Banana :

```
A small cute speech bubble tail pointing upward for a mobile game UI. Soft rounded triangle shape, white fill with warm tint (#FFFDF8), matching a dialogue box below. Thin peach-orange outline on the two outer edges (#F5C6A0, 2px), no outline on the bottom edge (it blends into the bubble). Smooth cartoon style, slightly puffy/inflated look. Transparent background. Clean vector-like rendering. 2:1 aspect ratio.
```

### Alternative manuelle :
Triangle isocele 120x60px, fill #FFFDF8, stroke 2px #F5C6A0 (sauf bord bas), coins arrondis 4px.

---

## 4. nameplate_banner.png (Bandeau nom style jeu moderne)

**Dimensions** : 512 x 96 px (sera slice en 9-patch)
**Format** : PNG 32-bit avec transparence
**Import Unity** : Sprite, Mesh Type = Full Rect, **9-Slice borders** : L=48 R=48 T=8 B=8

### Prompt Gemini / Nano / Banana :

```
A fun character name plate banner for a mobile puzzle game. Pill shape (stadium/capsule shape) with fully rounded ends. Vibrant gradient fill from bright coral-orange (#FF7043) on the left to warm amber (#FFB74D) on the right. Subtle glossy highlight on the top half (thin white semi-transparent strip). Thin white outline (2px). Small decorative star or sparkle on the left end of the pill. Playful, modern, bubbly game UI style like Cookie Run or Homescapes. No text inside. Transparent background. 5:1 aspect ratio.
```

### Alternative manuelle :
Pill shape 512x96px, fill linear-gradient(90deg, #FF7043, #FFB74D), stroke 2px white, corner radius 48px, inner highlight strip.

---

## Notes d'import Unity

Apres avoir place les fichiers PNG dans ce dossier :

1. **Selectionner tous les fichiers** dans le Project panel
2. **Inspector** :
   - Texture Type : `Sprite (2D and UI)`
   - Sprite Mode : `Single`
   - Mesh Type : `Full Rect`
   - Wrap Mode : `Clamp`
   - Filter Mode : `Bilinear`
   - Max Size : `1024` (pour le bg), `512` (pour les autres)
   - Compression : `ASTC 6x6` (mobile)
3. **Pour bubble_rounded.png et nameplate_banner.png** :
   - Ouvrir le **Sprite Editor**
   - Definir les **borders** (9-slice) selon les valeurs ci-dessus
4. Lancer **Mamie Cuisine > Setup Hostess Phase 1** dans le menu Unity

---

## Batch prompt (si l'outil supporte le batch)

```
Generate 4 UI assets for a modern mobile cooking game. Fun, colorful cartoon style like Royal Match / Cookie Run Kingdom. Warm orange-coral palette. No text in any image. Transparent PNG where noted:

1. BACKGROUND (1080x1920, opaque): Smooth gradient amber-orange (#F5A623) to coral (#E8634A), soft bokeh sparkles and light particles floating, radial glow center, dreamy warm atmosphere
2. SPEECH BUBBLE (512x256, transparent): Rounded rectangle, white fill (#FFFDF8), thin peach outline (#F5C6A0), soft warm drop shadow, bubbly modern game UI
3. BUBBLE TAIL (120x60, transparent): Cute rounded triangle pointing up, white (#FFFDF8), thin peach outline, puffy cartoon style
4. NAME BANNER (512x96, transparent): Pill/capsule shape, coral-to-amber gradient (#FF7043 to #FFB74D), white outline, glossy highlight, small star sparkle decoration
```
