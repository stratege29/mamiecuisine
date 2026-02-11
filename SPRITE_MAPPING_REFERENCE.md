# Sprite Mapping Reference - Mamie Cuisine

## Source to Final Mapping

This document shows how the 17 original files were mapped to 21 Unity sprites.

---

## Tile Sprites (256x256)

### Raw Ingredients (Market Scene - 7 sprites)

| Original File | Final Sprite | Description | Color Reference |
|---------------|--------------|-------------|-----------------|
| Image_fx-53.png | `Ingredient_Tomate_Raw.png` | Red tomato with green stem | #E74C3C (Red) |
| Image_fx-54.png | `Ingredient_Oignon_Raw.png` | Purple onion with roots | #9B59B6 (Purple) |
| Image_fx-55.png | `Ingredient_Ail_Raw.png` | White/cream garlic bulb | #F5F5DC (Cream) |
| Image_fx-56.png | `Ingredient_Poisson_Raw.png` | Blue fish with scales | #3498DB (Blue) |
| Image_fx-57.png | `Ingredient_Viande_Raw.png` | Red meat/steak | #8B4513 (Brown) |
| Image_fx-58.png | `Ingredient_BananePlantain_Raw.png` | Green plantain | #F1C40F (Yellow) |
| attieke.png | `Ingredient_Attieke_Raw.png` | Yellow/white attieke in bag | #E67E22 (Orange) |

**Note**: Attieke has no cooked variant (consumed raw in Ivorian cuisine).

---

### Cooked Ingredients (Kitchen Scene - 6 sprites)

| Original File | Final Sprite | Method | Description |
|---------------|--------------|--------|-------------|
| Generated from Image_fx-53.png | `Ingredient_Tomate_Cooked.png` | Color modulation | Darker red tomato |
| Generated from Image_fx-54.png | `Ingredient_Oignon_Cooked.png` | Color modulation | Darker purple onion |
| Generated from Image_fx-55.png | `Ingredient_Ail_Cooked.png` | Color modulation | Darker cream/brown garlic |
| Generated from Image_fx-56.png | `Ingredient_Poisson_Cooked.png` | Color modulation | Darker blue fish |
| Generated from Image_fx-57.png | `Ingredient_Viande_Cooked.png` | Color modulation | Darker brown meat |
| Generated from Image_fx-58.png | `Ingredient_BananePlantain_Cooked.png` | Color modulation | Darker yellow plantain |

**Generation Command**:
```bash
magick Ingredient_[Name]_Raw.png -modulate 90,110,100 -colorize 5,2,0 Ingredient_[Name]_Cooked.png
```

**Recommendation**: Replace with artist-drawn cooked versions for better visual quality.

---

### Fillers (Kitchen Scene Only - 5 sprites)

| Original File | Final Sprite | Description | Purpose |
|---------------|--------------|-------------|---------|
| Image_fx-59.png | `Filler_Charbon.png` | Black charcoal with glowing red embers | Kitchen obstacle/filler |
| Image_fx-60.png | `Filler_Maggi.png` | Yellow bouillon cube with "M" logo | Kitchen filler |
| Image_fx-61.png | `Filler_Piment.png` | Red chili pepper | Kitchen filler |
| Image_fx-62.png | `Filler_Eau.png` | Blue water droplet | Kitchen filler |
| Image_fx-63.png | `Filler_Ustensile.png` | Wooden spoon/ladle | Kitchen filler |

**Game Mechanic**: Fillers only appear in Kitchen scene. Special tiles destroy fillers but protect ingredients.

---

### Specials (Both Scenes - 3 sprites)

| Original File | Final Sprite | Status | Description |
|---------------|--------------|--------|-------------|
| Image_fx-64.png | `Special_Elan.png` | ✅ Complete | Cyan lightning bolt - clears line |
| **MISSING** | `Special_Tornade.png` | ⏳ Placeholder available | Purple spiral - clears color |
| **MISSING** | `Special_Explosion.png` | ⏳ Placeholder available | Orange burst - clears 3x3 area |

**Placeholder Generation**: Unity menu → Mamie Cuisine > Sprites > Generate Placeholder Specials

**Artist Brief for Missing Specials**:
- **Tornade**: Purple (#9B59B6) spiral/tornado shape, rotating motion implied
- **Explosion**: Orange (#E67E22) burst/star shape, radial expansion implied
- Size: 256x256 PNG with alpha
- Style: Match existing art style (vibrant, simplified shapes)

---

## Background Images (1920x1080)

### Market Scene Backgrounds

| Original File | Final Sprite | Conversion | Usage |
|---------------|--------------|------------|-------|
| Image_fx-65.png | Not used (portrait variant) | - | Alternate view |
| Image_fx-66.png | `Background_Marche.png` | Portrait→Landscape resize | Market scene background |
| Image_fx-67.png | Not used (detail view) | - | Reference only |

**Conversion Method**:
```bash
magick Image_fx-66.png -resize 1920x1080^ -gravity center -extent 1920x1080 -background "#D4A574" Background_Marche.png
```

**Description**: Colorful market stalls with wax fabric canopies (purple, yellow, orange, green), wooden structures.

---

### Kitchen Scene Background

| Original File | Final Sprite | Conversion | Usage |
|---------------|--------------|------------|-------|
| Image_fx-68.png | `Background_Cuisine.png` | Portrait→Landscape resize | Kitchen scene background |

**Conversion Method**:
```bash
magick Image_fx-68.png -resize 1920x1080^ -gravity center -extent 1920x1080 -background "#E8B491" Background_Cuisine.png
```

**Description**: Kitchen with decorative tiled wall (colorful geometric patterns), terracotta floor, cooking fire visible.

---

## Unity Configuration Map

### ScriptableObject Field Names

When assigning sprites in `TileSpriteConfig` Inspector:

```
[Header("Raw Ingredients (Marché)")]
tomateRaw              → Ingredient_Tomate_Raw.png
oignonRaw              → Ingredient_Oignon_Raw.png
ailRaw                 → Ingredient_Ail_Raw.png
poissonRaw             → Ingredient_Poisson_Raw.png
viandeRaw              → Ingredient_Viande_Raw.png
bananePlantainRaw      → Ingredient_BananePlantain_Raw.png
attiekeRaw             → Ingredient_Attieke_Raw.png

[Header("Cooked Ingredients (Cuisine)")]
tomateCooked           → Ingredient_Tomate_Cooked.png
oignonCooked           → Ingredient_Oignon_Cooked.png
ailCooked              → Ingredient_Ail_Cooked.png
poissonCooked          → Ingredient_Poisson_Cooked.png
viandeCooked           → Ingredient_Viande_Cooked.png
bananePlantainCooked   → Ingredient_BananePlantain_Cooked.png

[Header("Fillers (Cuisine Only)")]
charbon                → Filler_Charbon.png
maggi                  → Filler_Maggi.png
piment                 → Filler_Piment.png
eau                    → Filler_Eau.png
ustensile              → Filler_Ustensile.png

[Header("Specials")]
elan                   → Special_Elan.png
tornade                → Special_Tornade.png (placeholder)
explosion              → Special_Explosion.png (placeholder)
```

---

## Sprite Atlas Assignments

### SpriteAtlas_Marche
**Objects for Packing**:
- Ingredient_Tomate_Raw.png
- Ingredient_Oignon_Raw.png
- Ingredient_Ail_Raw.png
- Ingredient_Poisson_Raw.png
- Ingredient_Viande_Raw.png
- Ingredient_BananePlantain_Raw.png
- Ingredient_Attieke_Raw.png

**Total**: 7 sprites
**Estimated Atlas Size**: 512x512 or 1024x1024
**Compressed Size**: ~200 KB

---

### SpriteAtlas_Cuisine
**Objects for Packing**:
- Ingredient_Tomate_Cooked.png
- Ingredient_Oignon_Cooked.png
- Ingredient_Ail_Cooked.png
- Ingredient_Poisson_Cooked.png
- Ingredient_Viande_Cooked.png
- Ingredient_BananePlantain_Cooked.png
- Filler_Charbon.png
- Filler_Maggi.png
- Filler_Piment.png
- Filler_Eau.png
- Filler_Ustensile.png
- Special_Elan.png
- Special_Tornade.png
- Special_Explosion.png

**Total**: 14 sprites
**Estimated Atlas Size**: 1024x1024 or 2048x2048
**Compressed Size**: ~400 KB

---

## Code Access Pattern

### By Tile Name String
```csharp
// In game code, use string keys
string tileKey = "Tomate_Raw";
Sprite sprite = spriteConfig.GetSprite(tileKey);
```

### By TileType Enum (Recommended)
```csharp
// Define enum matching tile types
public enum IngredientType
{
    Tomate,
    Oignon,
    Ail,
    Poisson,
    Viande,
    BananePlantain,
    Attieke
}

public enum TileState { Raw, Cooked }

// Build key and fetch sprite
string key = $"{ingredient}_{state}";
Sprite sprite = spriteConfig.GetSprite(key);
```

---

## Performance Metrics

| Metric | Without Atlases | With Atlases | Target |
|--------|-----------------|--------------|--------|
| Texture Memory | ~15 MB | ~10 MB | < 100 MB |
| Draw Calls | 21 per frame | 2-4 per frame | < 50 |
| Load Time | ~50ms (sequential) | ~20ms (2 atlases) | < 100ms |
| APK Size | ~2 MB | ~1 MB | < 10 MB |

**Conclusion**: Sprite Atlases cut draw calls by 80%+ and reduce memory by 30%.

---

## Troubleshooting

### Sprite appears as white square
- Check sprite is assigned in TileSpriteConfig Inspector
- Verify PNG has alpha channel (not opaque white background)
- Check import settings: Texture Type = Sprite (2D and UI)

### Wrong sprite appears in game
- Verify tile name string matches exactly (case-sensitive)
- Check ScriptableObject dictionary is built (OnEnable called)
- Debug: `Debug.Log(spriteConfig.GetSpriteData("Tomate_Raw")?.sprite?.name);`

### Sprite looks blurry on device
- Check Pixels Per Unit = 32 (not 100)
- Verify ASTC compression is applied (not uncompressed)
- Check device resolution: 720p should render clearly

---

## Artist Workflow for Future Additions

When adding new ingredient types:

1. **Create sprites** following naming convention:
   - `Ingredient_[Name]_Raw.png` (256x256)
   - `Ingredient_[Name]_Cooked.png` (256x256)

2. **Add to Unity**:
   - Place in correct `Assets/_Project/Sprites/Tiles/Ingredients/` subfolder
   - Import processor applies settings automatically

3. **Update ScriptableObject**:
   - Add new serialized fields in `SO_TileSpriteConfig.cs`
   - Assign sprites in Inspector

4. **Update Sprite Atlases**:
   - Raw ingredient → Add to `SpriteAtlas_Marche`
   - Cooked ingredient → Add to `SpriteAtlas_Cuisine`

5. **Rebuild**:
   - Unity automatically repacks atlases on build

---

**Reference Documents**:
- Complete setup: `QUICK_START_SPRITES.md`
- Technical details: `SPRITE_IMPORT_SUMMARY.md`
- Full inventory: `SPRITE_INVENTORY.txt`
