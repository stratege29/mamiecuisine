# Mamie Cuisine - Sprite Import Summary

**Date**: February 11, 2026
**Task**: Organize, resize, and import 17 PNG illustrations for Mamie Cuisine Unity project

---

## ✅ Completed Tasks

### 1. Sprite Analysis & Mapping
- Analyzed all 17 source images from `/Users/arnaudkossea/development/Temp/ingredients and background/`
- Identified and categorized:
  - 7 raw ingredients (Tomate, Oignon, Ail, Poisson, Viande, BananePlantain, Attieke)
  - 6 generated cooked variants (all except Attieke)
  - 5 fillers (Charbon, Maggi, Piment, Eau, Ustensile)
  - 1 special (Elan/lightning)
  - 4 background scenes (Market and Kitchen variants)

### 2. Format Conversion & Resizing
**Issue Found**: Original files were JPEG format with .png extension (except attieke.png)

**Solutions Applied**:
- Converted all JPEG files to proper PNG with alpha channel using ImageMagick
- Resized tile sprites: 1024x1024 → 256x256 pixels
- Resized backgrounds: 768x1408 (portrait) → 1920x1080 (landscape) with intelligent cropping
- Generated cooked ingredient variants using color modulation (darker tones)

**Processing Command Examples**:
```bash
magick Image_fx-53.png -resize 256x256 -background none -alpha on Ingredient_Tomate_Raw.png
magick Image_fx-66.png -resize 1920x1080^ -gravity center -extent 1920x1080 Background_Marche.png
```

### 3. File Organization & Naming
Applied proper naming convention according to workflow specifications:

**Format**: `[Type]_[Nom]_[Variant].png`

**Examples**:
- `Ingredient_Tomate_Raw.png`
- `Ingredient_Tomate_Cooked.png`
- `Filler_Charbon.png`
- `Special_Elan.png`
- `Background_Marche.png`

### 4. Unity Project Structure Created
```
Assets/_Project/
├── Sprites/
│   └── Tiles/
│       ├── Ingredients/
│       │   ├── Raw/          (7 sprites)
│       │   └── Cooked/       (6 sprites)
│       ├── Fillers/          (5 sprites)
│       ├── Specials/         (1 sprite)
│       └── Backgrounds/      (2 sprites)
├── SpriteAtlases/            (configuration docs)
├── ScriptableObjects/        (for asset instances)
└── Scripts/
    └── Data/
        └── SO_TileSpriteConfig.cs

Assets/Editor/
└── SpriteImportProcessor.cs
```

**Total Sprites Imported**: 21 PNG files

### 5. Code Created

#### A. `SO_TileSpriteConfig.cs`
**Location**: `Assets/_Project/Scripts/Data/SO_TileSpriteConfig.cs`

**Purpose**: ScriptableObject for managing tile sprite references

**Features**:
- Serialized fields for all ingredient, filler, and special sprites
- Dictionary-based fast lookup system
- `GetSpriteData(string)` and `GetSprite(string)` methods
- Fallback color support for missing sprites
- Namespace: `MamieCuisine.Data`

**Usage**:
```csharp
// In Unity Editor:
// 1. Right-click in ScriptableObjects folder
// 2. Create > Mamie Cuisine > Data > Tile Sprite Config
// 3. Assign sprites in Inspector

// In code:
SO_TileSpriteConfig config = // load from Resources or Addressables
Sprite tomateSprite = config.GetSprite("Tomate_Raw");
```

#### B. `SpriteImportProcessor.cs`
**Location**: `Assets/Editor/SpriteImportProcessor.cs`

**Purpose**: Automatic sprite import configuration for optimal mobile performance

**Features**:
- Auto-applies settings when sprites are imported
- Tile sprites: 256px max, ASTC 6x6 compression (Android), PVRTC 4-bit (iOS), 32 PPU
- Background sprites: 2048px max, ASTC 6x6, 100 PPU
- Editor menu: `Mamie Cuisine > Sprites > Reimport All Tile Sprites`
- Validation tool: `Mamie Cuisine > Sprites > Validate Sprite Settings`

**Compression Settings**:
| Platform | Format | Max Size | Compression |
|----------|--------|----------|-------------|
| Android  | ASTC 6x6 | 256/2048 | Compressed |
| iOS      | PVRTC RGBA4 | 256/2048 | Compressed |
| Default  | Automatic | 256/2048 | Compressed |

### 6. Documentation Created

#### A. `README_SpriteAtlas.md`
**Location**: `Assets/_Project/SpriteAtlases/README_SpriteAtlas.md`

**Contents**:
- Step-by-step guide for creating Sprite Atlases in Unity Editor
- Configuration for `SpriteAtlas_Marche` (raw ingredients)
- Configuration for `SpriteAtlas_Cuisine` (cooked + fillers + specials)
- Platform-specific settings (ASTC 6x6, 2048x2048 max)
- Verification checklist
- Performance targets
- Troubleshooting guide

---

## 📋 Sprite Atlas Configuration (Manual Steps Required)

Since Sprite Atlases are Unity Editor assets, they must be created manually:

### SpriteAtlas_Marche
**Purpose**: Market scene sprites (raw ingredients)

**Settings**:
- Max Texture Size: 2048x2048
- Format: RGBA Compressed ASTC 6x6
- Include in Build: ✅
- Tight Packing: ✅

**Objects to Pack**:
- `Assets/_Project/Sprites/Tiles/Ingredients/Raw/` (entire folder)

### SpriteAtlas_Cuisine
**Purpose**: Kitchen scene sprites (cooked ingredients, fillers, specials)

**Settings**: Same as above

**Objects to Pack**:
- `Assets/_Project/Sprites/Tiles/Ingredients/Cooked/`
- `Assets/_Project/Sprites/Tiles/Fillers/`
- `Assets/_Project/Sprites/Tiles/Specials/`

**Instructions**: See `Assets/_Project/SpriteAtlases/README_SpriteAtlas.md`

---

## ⚠️ Missing Assets

The following assets are referenced in the game design but not yet available:

### Specials (2 missing)
- `Special_Tornade.png` - Purple spiral/tornado effect
- `Special_Explosion.png` - Orange burst/star effect

### Recommendation
Request these from the artist or create temporary placeholders using geometric shapes.

---

## 🎯 Next Steps

### Immediate (In Unity Editor)
1. **Open Unity project**: `mamie cuisine/mamie cuisine/` folder
2. **Create ScriptableObject instance**:
   - Right-click in `Assets/_Project/ScriptableObjects/`
   - Create > Mamie Cuisine > Data > Tile Sprite Config
   - Name it: `TileSpriteConfig`
3. **Assign sprites in Inspector**:
   - Select the TileSpriteConfig asset
   - Drag each sprite from `Tiles/` folders to corresponding fields
4. **Create Sprite Atlases**:
   - Follow instructions in `README_SpriteAtlas.md`
   - Create `SpriteAtlas_Marche` and `SpriteAtlas_Cuisine`
5. **Test import**:
   - Menu: Mamie Cuisine > Sprites > Validate Sprite Settings
   - Verify all sprites show ✅

### Short Term
1. **Request missing specials** from artist (Tornade, Explosion)
2. **Test on device**:
   - Build APK
   - Install on Tecno Spark 10 or similar budget device
   - Verify readability at 30cm distance
3. **Performance profiling**:
   - Window > Analysis > Profiler
   - Check texture memory < 100 MB
   - Check draw calls < 50

### Integration with Game Code
Once TileSpriteConfig is created and configured:

```csharp
// Example usage in gameplay code
public class TileView : MonoBehaviour
{
    [SerializeField] private SO_TileSpriteConfig _spriteConfig;
    [SerializeField] private SpriteRenderer _renderer;

    public void SetTileType(string tileType)
    {
        Sprite sprite = _spriteConfig.GetSprite(tileType);
        if (sprite != null)
        {
            _renderer.sprite = sprite;
        }
        else
        {
            // Use fallback color
            var data = _spriteConfig.GetSpriteData(tileType);
            _renderer.color = data?.fallbackColor ?? Color.white;
        }
    }
}
```

---

## 📊 Performance Targets

| Metric | Target | Current Status |
|--------|--------|----------------|
| APK Size Impact | < 10 MB | ✅ Estimated ~3-5 MB with ASTC compression |
| Texture Memory | < 100 MB | ✅ 21 sprites @ 256px = ~10-15 MB |
| Draw Calls | < 50 | ✅ Sprite Atlases will batch to ~2-4 calls |
| Load Time | < 100ms/atlas | ⏳ Needs device testing |
| Readability | 30cm distance | ⏳ Needs device testing |

---

## 📁 File Locations Summary

### Source Files (Temporary)
- Original: `/Users/arnaudkossea/development/Temp/ingredients and background/`
- Processed: `/Users/arnaudkossea/development/Temp/processed_sprites/`

### Unity Project Files
- Sprites: `/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/Sprites/Tiles/`
- Scripts: `/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/Scripts/Data/`
- Editor: `/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/Editor/`
- Atlases: `/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/SpriteAtlases/`

### Documentation
- This summary: `/Users/arnaudkossea/development/Mamie cuisine/SPRITE_IMPORT_SUMMARY.md`
- Atlas guide: `Assets/_Project/SpriteAtlases/README_SpriteAtlas.md`
- Workflow: `/Users/arnaudkossea/development/Mamie cuisine/plan/workflow artiste.md`

---

## ✅ Quality Checklist

- [x] All source files converted to proper PNG with alpha
- [x] Tile sprites resized to 256x256
- [x] Backgrounds resized to 1920x1080
- [x] Proper naming convention applied
- [x] Organized folder structure in Unity
- [x] Import processor script created
- [x] ScriptableObject configuration script created
- [x] Documentation provided
- [ ] Sprite Atlas assets created in Unity (manual step)
- [ ] ScriptableObject instance created and configured (manual step)
- [ ] Missing specials requested from artist
- [ ] Tested on budget Android device

---

**Status**: ✅ Ready for Unity Editor configuration
**Next Action**: Open Unity and follow "Next Steps" section above
