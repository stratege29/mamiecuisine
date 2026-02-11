# Sprite Atlas Workflow - Mamie Cuisine

## Overview

This document explains how to create and populate sprite atlases for Mamie Cuisine. The project uses two sprite atlases to optimize texture memory and draw calls:

1. **MarcheAtlas** - Raw ingredients used in the Market (7x8 grid)
2. **CuisineAtlas** - Cooked ingredients, fillers, and specials used in the Kitchen (6x7 grid)

## Quick Start

### Step 1: Create Atlases
In Unity Editor, go to:
```
Mamie Cuisine > Setup > Create Sprite Atlases
```

This creates two empty sprite atlas assets at:
- `Assets/_Project/SpriteAtlases/MarcheAtlas.spriteatlas`
- `Assets/_Project/SpriteAtlases/CuisineAtlas.spriteatlas`

### Step 2: Populate Atlases
After creating the atlases, run:
```
Mamie Cuisine > Setup > Populate Sprite Atlases
```

This loads all sprites from the project and adds them to the appropriate atlases.

### Step 3: Validate
To verify the atlases are correctly populated:
```
Mamie Cuisine > Setup > Validate Sprite Atlases
```

This shows sprite counts and warns if any atlases are missing sprites.

## Atlas Contents

### MarcheAtlas (Expected: 7+ sprites)
- **Raw Ingredients** (7):
  - Ingredient_Ail_Raw.png
  - Ingredient_Attieke_Raw.png
  - Ingredient_BananePlantain_Raw.png
  - Ingredient_Oignon_Raw.png
  - Ingredient_Poisson_Raw.png
  - Ingredient_Tomate_Raw.png
  - Ingredient_Viande_Raw.png
- **Background** (1):
  - Background_Marche.png

### CuisineAtlas (Expected: 14+ sprites)
- **Cooked Ingredients** (6):
  - Ingredient_Ail_Cooked.png
  - Ingredient_BananePlantain_Cooked.png
  - Ingredient_Oignon_Cooked.png
  - Ingredient_Poisson_Cooked.png
  - Ingredient_Tomate_Cooked.png
  - Ingredient_Viande_Cooked.png
- **Fillers** (5):
  - Filler_Charbon.png
  - Filler_Eau.png
  - Filler_Maggi.png
  - Filler_Piment.png
  - Filler_Ustensile.png
- **Specials** (3):
  - Special_Elan.png (line clear)
  - Special_Tornade.png (color clear)
  - Special_Explosion.png (3x3 area)
- **Background** (1):
  - Background_Cuisine.png

## Additional Menu Items

### List Atlas Contents
```
Mamie Cuisine > Setup > List Atlas Contents
```
Shows detailed list of all objects in each atlas with their types and names.

### Pack Sprite Atlases
```
Mamie Cuisine > Setup > Pack Sprite Atlases
```
Manually triggers atlas packing. This is done automatically when you populate atlases.

### Clear All Atlases
```
Mamie Cuisine > Setup > Clear All Atlases
```
Removes all sprites from both atlases. Use this if you need to start fresh.

## Technical Details

### Atlas Configuration
Both atlases are configured with:
- **Max Size**: 2048x2048 pixels
- **Padding**: 4 pixels between sprites
- **Tight Packing**: Enabled for better space utilization
- **Android Compression**: ASTC 6x6 (optimized for budget devices)
- **iOS Compression**: PVRTC RGBA 4-bit
- **Mipmaps**: Disabled (not needed for 2D sprites)

### Why Two Scripts?

1. **CreateSpriteAtlases.cs** - Creates and configures empty atlas assets
2. **PopulateSpriteAtlases.cs** - Loads individual sprites and adds them to atlases

In Unity 6, adding entire folders to atlases can be unreliable, so we use explicit sprite loading for better consistency.

## Troubleshooting

### "Atlases have 0 sprites"
- Run `Populate Sprite Atlases` menu item
- Check Console for warnings about missing sprite folders
- Verify sprites exist at: `Assets/_Project/Sprites/Tiles/`

### "Sprites not found in build"
- Make sure atlases are packed: `Mamie Cuisine > Setup > Pack Sprite Atlases`
- Check Project Settings > Editor > Sprite Packer Mode is set to "Always Enabled"

### "Atlas size too large"
- Current sprites should fit comfortably in 2048x2048
- If you add many more sprites, consider splitting into more atlases

## Performance Notes

- Atlas packing reduces draw calls significantly (56 tiles in Marche, 42 in Kitchen)
- ASTC 6x6 compression provides good quality at 2.22 bpp (bits per pixel)
- Target devices (Tecno Spark 10) support ASTC natively
- Memory usage per atlas: ~1-2 MB compressed

## Related Files

- `/Assets/Editor/CreateSpriteAtlases.cs` - Atlas creation script
- `/Assets/Editor/PopulateSpriteAtlases.cs` - Atlas population script
- `/Assets/_Project/SpriteAtlases/` - Atlas asset output folder
- `/Assets/_Project/Sprites/Tiles/` - Source sprite folder

## Version History

- **v1.0** (2024-02-11) - Initial sprite atlas setup
  - Created MarcheAtlas and CuisineAtlas
  - Implemented explicit sprite loading for Unity 6 compatibility
  - Added validation and diagnostic tools
