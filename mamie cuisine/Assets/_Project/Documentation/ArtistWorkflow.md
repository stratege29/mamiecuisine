# Workflow Artiste → Unity - Mamie Cuisine

**Version:** 1.0
**Last Updated:** 2026-02-11
**Target Engine:** Unity 6 (6000.2.3f1)

---

## 1. Spécifications Techniques

### Format
- **Type:** PNG 32-bit avec canal alpha (transparence)
- **Taille:** 256x256 pixels par sprite (tuiles et éléments de gameplay)
- **Résolution:** 72 DPI minimum
- **Espace couleur:** sRGB
- **Compression:** Aucune (Unity appliquera ASTC 6x6 automatiquement)

### Nommage des Fichiers

**Pattern:**
```
[Type]_[Nom]_[Variant].png
```

**Exemples valides:**
```
Ingredient_Tomate_Raw.png
Ingredient_Tomate_Cooked.png
Filler_Charbon.png
Special_Elan.png
Background_Marche.png
```

**Exemples INVALIDES:**
```
tomate.png                     ❌ (manque type)
Tomate_raw.png                 ❌ (lowercase variant)
ingredient_tomate_raw.png      ❌ (lowercase type)
tomato_raw.png                 ❌ (anglais au lieu de français)
```

### Structure Dossiers de Livraison

```
Livraison_Sprites_MamieCuisine/
├── Ingredients/
│   ├── Raw/       (pour le marché)
│   │   ├── Ingredient_Tomate_Raw.png
│   │   ├── Ingredient_Oignon_Raw.png
│   │   ├── Ingredient_Ail_Raw.png
│   │   ├── Ingredient_Poisson_Raw.png
│   │   ├── Ingredient_Viande_Raw.png
│   │   ├── Ingredient_BananePlantain_Raw.png
│   │   └── Ingredient_Attieke.png
│   └── Cooked/    (pour la cuisine)
│       ├── Ingredient_Tomate_Cooked.png
│       ├── Ingredient_Oignon_Cooked.png
│       ├── Ingredient_Ail_Cooked.png
│       ├── Ingredient_Poisson_Cooked.png
│       ├── Ingredient_Viande_Cooked.png
│       └── Ingredient_BananePlantain_Cooked.png
├── Fillers/       (éléments de cuisine uniquement)
│   ├── Filler_Charbon.png
│   ├── Filler_Maggi.png
│   ├── Filler_Piment.png
│   ├── Filler_Eau.png
│   └── Filler_Ustensile.png
├── Specials/      (power-ups)
│   ├── Special_Elan.png
│   ├── Special_Tornade.png
│   └── Special_Explosion.png
└── Backgrounds/   (1920x1080)
    ├── Background_Marche.png
    └── Background_Cuisine.png
```

---

## 2. Palette Couleurs

**Référence:** `Assets/_Project/Scripts/Data/SO_ColorPalette.cs`

### Couleurs Principales "Wax Moderne"

| Couleur | Hex | RGB | Usage |
|---------|-----|-----|-------|
| **Wax Orange** | `#E67E22` | 230, 126, 34 | Attieke, accents |
| **Wax Red** | `#E74C3C` | 231, 76, 60 | Tomate |
| **Wax Yellow** | `#F1C40F` | 241, 196, 15 | Banane Plantain |
| **Wax Green** | `#27AE60` | 39, 174, 96 | Accents UI |
| **Wax Blue** | `#3498DB` | 52, 152, 219 | Poisson |
| **Wax Purple** | `#9B59B6` | 155, 89, 182 | Oignon |
| **Wax Brown** | `#8B4513` | 139, 69, 19 | Viande |
| **Wax Cream** | `#F5F5DC` | 245, 245, 220 | Ail |

### Couleurs Spéciales

| Couleur | Hex | RGB | Usage |
|---------|-----|-----|-------|
| **Charbon** | `#654321` | 101, 67, 33 | Filler charbon |
| **Maggi Gold** | `#FFD700` | 255, 215, 0 | Filler Maggi |
| **Piment Red** | `#FF4500` | 255, 69, 0 | Filler Piment |
| **Eau Blue** | `#87CEEB` | 135, 206, 235 | Filler Eau |
| **Ustensile Gray** | `#C0C0C0` | 192, 192, 192 | Filler Ustensile |
| **Elan Cyan** | `#00CED1` | 0, 206, 209 | Special Elan |
| **Tornade Purple** | `#8A2BE2` | 138, 43, 226 | Special Tornade |
| **Explosion Orange** | `#FF6347` | 255, 99, 71 | Special Explosion |

---

## 3. Style Guide "Wax Moderne"

### Direction Artistique

**Inspiration:**
- Tissus Wax hollandais (motifs géométriques africains)
- Couleurs vives et contrastées typiques de l'artisanat ivoirien
- Formes simplifiées mais immédiatement reconnaissables
- Esthétique moderne et ludique (match-3 mobile)

**Caractéristiques:**
- **Contours noirs épais:** 3-4px pour lisibilité sur petit écran
- **Motifs géométriques:** Intégrer triangles, losanges, lignes (inspiration wax)
- **Couleurs saturées:** Utiliser palette sans dégradés subtils (lisibilité)
- **Formes arrondies:** Coins légèrement arrondis pour aspect friendly
- **Contraste élevé:** Assurer visibilité sur fond clair ET foncé

### Références Visuelles

**Jeux Match-3 (lisibilité):**
- Candy Crush: clarté des formes
- Bejeweled: éclat et contraste
- Gardenscapes: détails reconnaissables

**Art Africain (style):**
- Tissus Wax Vlisco (motifs géométriques)
- Art géométrique mandingue
- Poterie akan (motifs symboliques)

**Ne PAS faire:**
- Réalisme photographique (trop détaillé pour 256x256)
- Dégradés complexes (perdent en compression ASTC)
- Détails fins < 2px (invisibles sur budget phones)
- Couleurs pastel (manque de contraste)

---

## 4. Liste des Sprites Requis

### Ingrédients (14 sprites)

| Ingrédient | Couleur Ref | Variantes | Priorité | Notes |
|------------|-------------|-----------|----------|-------|
| **Tomate** | Rouge `#E74C3C` | Raw + Cooked | 🔴 Critique | Forme ronde, Raw = cru, Cooked = tranché |
| **Oignon** | Violet `#9B59B6` | Raw + Cooked | 🔴 Critique | Raw = entier pelé, Cooked = émincé |
| **Ail** | Crème `#F5F5DC` | Raw + Cooked | 🔴 Critique | Raw = gousse, Cooked = haché |
| **Poisson** | Bleu `#3498DB` | Raw + Cooked | 🟡 Important | Raw = entier, Cooked = filet grillé |
| **Viande** | Marron `#8B4513` | Raw + Cooked | 🟡 Important | Raw = morceau cru, Cooked = braisé |
| **Banane Plantain** | Jaune `#F1C40F` | Raw + Cooked | 🟡 Important | Raw = jaune, Cooked = alloco frit |
| **Attiéké** | Orange `#E67E22` | (aucune) | 🟡 Important | Semoule de manioc, pas de cuisson |

**Total ingrédients:** 13 sprites (6×2 + 1)

### Fillers Cuisine (5 sprites)

| Filler | Couleur Ref | Description | Notes |
|--------|-------------|-------------|-------|
| **Charbon** | Noir/Gris `#654321` | Braises rougeoyantes | Ajouter lueur rouge/orange |
| **Maggi** | Jaune doré `#FFD700` | Cube bouillon stylisé | Forme cubique avec logo abstrait |
| **Piment** | Rouge vif `#FF4500` | Piment oiseau ivoirien | Petit, pointu, intense |
| **Eau** | Bleu clair `#87CEEB` | Goutte d'eau stylisée | Brillance/reflet |
| **Ustensile** | Gris `#C0C0C0` | Cuillère en bois/louche | Forme simple, reconnaissable |

**Total fillers:** 5 sprites

### Spéciaux (3 sprites)

| Special | Effet Visuel | Animation Suggérée | Notes |
|---------|--------------|-------------------|-------|
| **Élan** | Éclair/Ligne cyan `#00CED1` | Ligne brillante horizontale/verticale | Représente ligne d'énergie |
| **Tornade** | Spirale violette `#8A2BE2` | Tourbillon en rotation | Mouvement circulaire |
| **Explosion** | Étoile/Burst orange `#FF6347` | Expansion radiale | Impact visuel fort |

**Total spéciaux:** 3 sprites

**Note:** Les animations seront gérées par Unity (DOTween). Fournir sprite statique représentant l'effet.

### Backgrounds (2 sprites - 1920x1080)

| Scène | Éléments Visuels | Ambiance | Notes |
|-------|------------------|----------|-------|
| **Marché** | Bois naturel, bâches wax colorées, étal fruits/légumes | Lumière chaude, dynamique | Vue diagonale d'étal |
| **Cuisine** | Carrelage coloré, motifs wax au mur, ustensiles | Lumière douce, intimiste | Vue intérieur cuisine ivoirienne |

**Total backgrounds:** 2 sprites (1920x1080 chacun)

---

## 5. Process d'Import dans Unity

### Étape 1: Préparation de la Livraison

1. **Vérifier les fichiers:**
   - Tous les sprites en PNG 32-bit avec alpha
   - Nommage conforme au pattern `[Type]_[Nom]_[Variant].png`
   - Taille correcte (256x256 pour tiles, 1920x1080 pour backgrounds)

2. **Organiser dans structure de dossiers:**
   ```
   Livraison_Sprites_MamieCuisine/
   ├── Ingredients/Raw/
   ├── Ingredients/Cooked/
   ├── Fillers/
   ├── Specials/
   └── Backgrounds/
   ```

3. **Créer preview sheet (optionnel mais recommandé):**
   - Image composite montrant tous les sprites côte à côte
   - Permet validation rapide avant import

4. **Inclure fichiers sources:**
   - Illustrator (.ai) ou Figma (.fig)
   - Permet modifications futures

### Étape 2: Import dans Unity

**Destination dans Unity:**
```
Assets/_Project/Sprites/
├── Tiles/
│   ├── Ingredients/Raw/     ← Drag ici
│   ├── Ingredients/Cooked/  ← Drag ici
│   ├── Fillers/             ← Drag ici
│   └── Specials/            ← Drag ici
└── Backgrounds/              ← Drag ici
```

**Procédure:**
1. Ouvrir Unity Editor
2. Dans Project window, naviguer à `Assets/_Project/Sprites/Tiles/Ingredients/Raw/`
3. Drag & drop les fichiers PNG depuis le dossier de livraison
4. Répéter pour chaque sous-dossier
5. Unity va automatiquement créer fichiers `.meta` (ne pas les supprimer)

### Étape 3: Vérification Automatique

Le script `SpriteImportProcessor.cs` appliquera **automatiquement** ces settings:

**Pour sprites dans `Tiles/`:**
- Texture Type: Sprite (2D and UI)
- Sprite Mode: Single
- Pixels Per Unit: 100
- Filter Mode: Point (pixel-perfect)
- Compression: ASTC 6x6 (Android), ASTC 6x6 (iOS)
- Max Size: 256

**Pour sprites dans `Backgrounds/`:**
- Texture Type: Sprite (2D and UI)
- Max Size: 2048
- Filter Mode: Bilinear
- Compression: ASTC 6x6

**Vérification:**
1. Sélectionner un sprite importé dans Project window
2. Inspector > Texture Type doit être "Sprite (2D and UI)"
3. Platform Settings > Android > Format doit être "ASTC 6x6"
4. Si incorrect, re-importer: Right-click > Reimport

### Étape 4: Configuration SO_TileSpriteConfig

**Ouvrir le ScriptableObject:**
1. Project window: `Assets/_Project/ScriptableObjects/TileSpriteConfig.asset`
2. Double-click pour ouvrir dans Inspector

**Assigner les sprites:**
1. Expand "Ingredient Configs" (7 entries)
2. Pour chaque entrée (ex: "Tomate"):
   - Tile Name: `Tomate` (déjà rempli)
   - Sprite: Drag `Ingredient_Tomate_Raw.png` depuis Project window
   - Fallback Color: (déjà rempli, garder)
3. Répéter pour "Filler Configs" (5 entries)
4. Répéter pour "Special Configs" (3 entries)

**Note:** Le système utilise automatiquement le sprite si assigné, sinon utilise Fallback Color.

### Étape 5: Création des Sprite Atlases

**Atlas 1: Marché (Ingredients Raw):**
1. Right-click in Project: `Create > 2D > Sprite Atlas`
2. Nommer: `SpriteAtlas_Marche`
3. Inspector > Objects for Packing:
   - Drag le dossier `Assets/_Project/Sprites/Tiles/Ingredients/Raw/`
4. Settings:
   - Include in Build: ✅ TRUE
   - Allow Rotation: FALSE
   - Tight Packing: TRUE
   - Max Texture Size: 2048
   - Format: RGBA Compressed ASTC 6x6

**Atlas 2: Cuisine (Ingredients Cooked + Fillers + Specials):**
1. Right-click in Project: `Create > 2D > Sprite Atlas`
2. Nommer: `SpriteAtlas_Cuisine`
3. Inspector > Objects for Packing:
   - Drag `Ingredients/Cooked/`, `Fillers/`, `Specials/`
4. Settings: (identiques à Atlas 1)

**Pourquoi 2 atlases?**
- Marché et Cuisine sont des scènes séparées
- Permet chargement optimisé (load uniquement l'atlas nécessaire)
- Réduit memory footprint pendant gameplay

---

## 6. Validation Visuelle

### Test 1: Scene Prototype

1. Ouvrir: `Scenes/PrototypeGrid.unity` (ou scène de test équivalente)
2. Play Mode
3. Vérifier:
   - ✅ Sprites s'affichent correctement (pas de squares colorés)
   - ✅ Tailles cohérentes (tous 256x256)
   - ✅ Pas de flou (Filter Mode: Point actif)
   - ✅ Transparence fonctionne (pas de carré blanc autour)
   - ✅ Contraste suffisant sur background

### Test 2: Build Android (Test Device)

**Prérequis:** Device Android budget (Tecno Spark 10, Infinix Hot 12)

**Procédure:**
1. File > Build Settings > Android
2. Switch Platform (si nécessaire)
3. Build APK
4. Installer sur device via USB ou file share
5. Lancer app en plein écran

**Tests de Lisibilité:**

| Test | Distance | Critère de Succès |
|------|----------|-------------------|
| 1. Normal | 30cm (lecture normale) | Toutes les tuiles distinguables visuellement |
| 2. Périphérique | 50cm (à bout de bras) | Couleurs identifiables sans effort |
| 3. Éclairage faible | Lumière ambiante faible | Contraste suffisant, pas de confusion |
| 4. Éclairage fort | Plein soleil direct | Pas de reflets gênants, couleurs visibles |
| 5. Tap zones | Taper chaque type de tuile | Réaction tactile précise (>= 48dp) |

**Si échec:**
- Échec distance: Augmenter contraste ou taille tuiles
- Échec éclairage: Ajuster saturation couleurs dans SO_ColorPalette
- Échec tap: Augmenter SWIPE_DEAD_ZONE dans SwipeInputManager

### Test 3: Performance (Profiler)

1. Window > Analysis > Profiler
2. Play Mode pendant 2 minutes (gameplay continu)
3. Memory > Take Sample
4. Vérifier:
   - **Texture Memory:** < 100 MB (target budget phones)
   - **Draw Calls:** < 50 per frame (avec atlases activés)
   - **FPS:** 30+ stable (target Tecno Spark 10)

**Si dépassement mémoire:**
- Vérifier que Sprite Atlases sont actifs (Include in Build)
- Réduire Max Texture Size des backgrounds à 1024
- Utiliser compression ASTC 8x8 au lieu de 6x6 (moins qualité)

---

## 7. Itération et Corrections

### Si ajustements nécessaires après import:

**Workflow:**
1. Ajuster dans logiciel source (Illustrator/Figma)
2. Re-export PNG (même nom de fichier)
3. Overwrite fichier existant dans `Assets/_Project/Sprites/`
4. Unity détectera changement et re-importera automatiquement
5. Vérifier changements en Play Mode

**Ne PAS:**
- Renommer fichiers après import (cassera références)
- Modifier settings d'import manuellement (script les réécrira)
- Supprimer .meta files (Unity recréera avec nouveau GUID)

### Cas d'Erreur Communs

| Erreur | Cause | Solution |
|--------|-------|----------|
| Sprite flou | Filter Mode: Bilinear au lieu de Point | Vérifier SpriteImportProcessor.cs, re-import |
| Carré blanc autour | Alpha transparency désactivé | Inspector > Alpha is Transparency = TRUE |
| Sprite pas affiché | Référence cassée dans SO_TileSpriteConfig | Re-drag sprite dans Inspector |
| Taille incorrecte | PNG source pas 256x256 | Re-export à bonne taille |
| Couleurs ternes | Espace couleur incorrect (Adobe RGB) | Re-export en sRGB |
| APK trop lourd | Compression non activée | Vérifier Platform Settings > Format = ASTC |

---

## 8. Checklist Livraison

Avant de marquer la livraison comme complète, vérifier:

**Fichiers:**
- [ ] Tous les sprites en PNG 32-bit avec alpha
- [ ] Nommage conforme (`[Type]_[Nom]_[Variant].png`)
- [ ] Taille correcte (256x256 tiles, 1920x1080 backgrounds)
- [ ] Structure dossiers respectée
- [ ] Fichiers sources fournis (.ai / .fig)
- [ ] Preview sheet inclus (grille de tous sprites)

**Import Unity:**
- [ ] Tous les PNG importés dans `Assets/_Project/Sprites/`
- [ ] SpriteImportProcessor a appliqué settings auto
- [ ] SO_TileSpriteConfig: tous les sprites assignés
- [ ] 2 Sprite Atlases créés (Marche, Cuisine)
- [ ] Atlases configurés (Include in Build = TRUE)

**Tests:**
- [ ] Test Scene Prototype: sprites affichés correctement
- [ ] Test Build Android: lisibilité à 30cm
- [ ] Test Performance: < 100 MB texture memory, 30+ FPS
- [ ] Test éclairage (faible + fort): contraste suffisant

**Documentation:**
- [ ] Notes sur variantes/alternatives (si applicable)
- [ ] Palette couleur finale utilisée (si modifiée)
- [ ] Références visuelles sources (inspiration)

---

## 9. Contacts et Support

**Pour questions techniques Unity:**
- Agent: `unity-ui-expert`
- Localisation: `Assets/_Project/Scripts/Data/` (SO_TileSpriteConfig.cs)
- Tool de validation: `MamieCuisine > QA > Sprite Validation Report`

**Pour questions de performance:**
- Agent: `unity-qa-engineer`
- Tool de profiling: Window > Analysis > Profiler
- Target device: Tecno Spark 10 (720x1600, 2GB RAM)

**Pour retours artistiques:**
- Direction artistique: "Wax Moderne" (tissus africains + match-3 moderne)
- Référence: Candy Crush (clarté) + Vlisco Wax (motifs)
- Budget: APK < 80 MB, Textures < 100 MB

---

## 10. Ressources et Références

**Documentation Unity:**
- [Sprite Atlas](https://docs.unity3d.com/Manual/SpriteAtlas.html)
- [Texture Compression (ASTC)](https://docs.unity3d.com/Manual/class-TextureImporter.html)
- [AssetPostprocessor](https://docs.unity3d.com/ScriptReference/AssetPostprocessor.html)

**Outils Recommandés:**
- **Illustrator/Figma:** Création vectorielle (meilleure qualité)
- **Photoshop:** Retouches finales
- **TinyPNG:** Compression PNG avant import (optionnel)
- **GIMP:** Alternative gratuite

**Inspiration Visuelle:**
- [Vlisco Wax Patterns](https://www.vlisco.com/)
- [African Geometric Art](https://www.pinterest.com/search/pins/?q=african%20geometric%20patterns)
- Jeux Match-3: Candy Crush, Bejeweled, Gardenscapes

---

**Document Version:** 1.0
**Dernière Mise à Jour:** 2026-02-11
**Statut:** ✅ READY FOR ARTIST DELIVERY
