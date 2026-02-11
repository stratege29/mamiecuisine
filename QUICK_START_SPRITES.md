# Quick Start: Sprite Integration for Mamie Cuisine

## What Was Done

All 17 source images have been processed, organized, and imported into your Unity project:

- **21 sprite files** created (7 raw ingredients + 6 cooked + 5 fillers + 1 special + 2 backgrounds)
- **Proper naming** applied: `Ingredient_Tomate_Raw.png`, `Filler_Charbon.png`, etc.
- **Correct format**: PNG 32-bit with alpha channel
- **Optimized sizes**: 256x256 for tiles, 1920x1080 for backgrounds
- **Auto-import script** created for optimal mobile compression

## File Locations

### Unity Project Sprites
```
/Users/arnaudkossea/development/Mamie cuisine/mamie cuisine/mamie cuisine/Assets/_Project/Sprites/Tiles/
```

### Code & Configuration
```
Assets/_Project/Scripts/Data/SO_TileSpriteConfig.cs       (ScriptableObject definition)
Assets/Editor/SpriteImportProcessor.cs                     (Auto-import configuration)
Assets/Editor/CreatePlaceholderSpecials.cs                 (Generates missing specials)
Assets/_Project/SpriteAtlases/README_SpriteAtlas.md       (Atlas setup guide)
```

### Documentation
```
/Users/arnaudkossea/development/Mamie cuisine/SPRITE_IMPORT_SUMMARY.md    (Complete details)
/Users/arnaudkossea/development/Mamie cuisine/SPRITE_INVENTORY.txt        (Sprite list)
```

---

## Open Unity and Complete Setup (5 minutes)

### Step 1: Create ScriptableObject Instance
1. Open Unity project: `mamie cuisine/mamie cuisine/`
2. In Project window, navigate to: `Assets/_Project/ScriptableObjects/`
3. Right-click → **Create > Mamie Cuisine > Data > Tile Sprite Config**
4. Name it: `TileSpriteConfig`

### Step 2: Assign Sprites to ScriptableObject
1. Select `TileSpriteConfig` in Project window
2. In Inspector, you'll see fields for all sprites
3. Drag sprites from `Assets/_Project/Sprites/Tiles/` folders to corresponding fields:
   - **Raw Ingredients**: Drag from `Ingredients/Raw/`
   - **Cooked Ingredients**: Drag from `Ingredients/Cooked/`
   - **Fillers**: Drag from `Fillers/`
   - **Specials**: Drag from `Specials/` (only Elan exists for now)

### Step 3: Generate Placeholder Specials (Temporary)
Since Tornade and Explosion sprites are missing:
1. Unity top menu: **Mamie Cuisine > Sprites > Generate Placeholder Specials**
2. Click OK when dialog appears
3. Two new sprites appear in `Specials/` folder
4. Assign these to TileSpriteConfig Inspector (Tornade and Explosion fields)

**Note**: These are geometric placeholders. Request final artwork from your artist.

### Step 4: Create Sprite Atlases
1. Navigate to: `Assets/_Project/SpriteAtlases/`
2. Right-click → **Create > 2D > Sprite Atlas**
3. Name it: `SpriteAtlas_Marche`
4. In Inspector:
   - **Include in Build**: ✅ Check
   - **Allow Rotation**: ❌ Uncheck
   - **Tight Packing**: ✅ Check
   - **Padding**: 2
   - Under **Platform Settings (Android)**:
     - **Max Texture Size**: 2048
     - **Format**: RGBA Compressed ASTC 6x6 block
5. Under **Objects for Packing**, click `+` and drag: `Assets/_Project/Sprites/Tiles/Ingredients/Raw/` folder

Repeat for `SpriteAtlas_Cuisine`:
- Same settings
- Pack these folders:
  - `Ingredients/Cooked/`
  - `Fillers/`
  - `Specials/`

### Step 5: Validate Import Settings
1. Unity top menu: **Mamie Cuisine > Sprites > Validate Sprite Settings**
2. Check that all sprites show ✅ in the report
3. If any show ❌, use: **Mamie Cuisine > Sprites > Reimport All Tile Sprites**

---

## Using Sprites in Code

Once `TileSpriteConfig` is configured, use it in your game code:

```csharp
using MamieCuisine.Data;

public class TileVisualizer : MonoBehaviour
{
    [SerializeField] private SO_TileSpriteConfig spriteConfig;
    [SerializeField] private SpriteRenderer spriteRenderer;

    public void ShowIngredient(string ingredientName, bool isCooked)
    {
        string key = isCooked
            ? $"{ingredientName}_Cooked"
            : $"{ingredientName}_Raw";

        Sprite sprite = spriteConfig.GetSprite(key);
        spriteRenderer.sprite = sprite;
    }

    // Example usage:
    // ShowIngredient("Tomate", false);  // Shows raw tomato
    // ShowIngredient("Tomate", true);   // Shows cooked tomato
}
```

---

## Missing Assets

You need to request these from your artist:

1. **Special_Tornade.png** - Purple spiral/tornado power-up
2. **Special_Explosion.png** - Orange burst/star power-up
3. **Improved cooked ingredients** - Current cooked versions are auto-generated from raw versions

**Artist Brief**: Share `/Users/arnaudkossea/development/Mamie cuisine/plan/workflow artiste.md`

---

## Testing Checklist

Once setup is complete:

- [ ] All sprites assigned in TileSpriteConfig Inspector
- [ ] Both Sprite Atlases created and packed
- [ ] Validation shows all ✅ green checkmarks
- [ ] Build APK (File > Build Settings > Android > Build)
- [ ] Install on Tecno Spark 10 or similar budget phone
- [ ] Verify sprites are visible and readable at 30cm distance
- [ ] Check APK size is < 80 MB
- [ ] Profile in Unity: Window > Analysis > Profiler
  - Texture memory < 100 MB
  - Draw calls < 50

---

## Troubleshooting

### "Sprites appear blurry on device"
- Check import settings: Pixels Per Unit should be 32 for tiles
- Increase ASTC compression from 6x6 to 4x4 (increases file size)

### "APK size too large"
- Verify Sprite Atlases are enabled and packing correctly
- Check compression is ASTC 6x6 (not uncompressed)

### "Sprites not showing in game"
- Ensure TileSpriteConfig is assigned in your MonoBehaviour scripts
- Check sprite references aren't null in Inspector

### "Missing sprite errors"
- Run: Mamie Cuisine > Sprites > Validate Sprite Settings
- Check all 21 PNG files are in `Assets/_Project/Sprites/Tiles/`

---

## Performance Tips

1. **Use Sprite Atlases**: Reduces draw calls from 21 to ~2-4
2. **ASTC 6x6 Compression**: Best quality/size ratio for budget Android
3. **Disable Raycast Target**: On non-interactive UI sprites (done by import processor)
4. **Preload Atlases**: Load at app start to avoid mid-game hitches

---

## Summary

✅ **Status**: Ready for Unity Editor configuration
⏱️ **Time Required**: 5-10 minutes
📋 **Next Step**: Open Unity and follow "Open Unity and Complete Setup" above

For complete details, see: `/Users/arnaudkossea/development/Mamie cuisine/SPRITE_IMPORT_SUMMARY.md`
