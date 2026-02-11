2. Assets Visuels (NÉCESSITE ARTISTE 2D)
Ce qui est Actuellement Utilisé
Sprite blanc 32x32 programmatique avec SpriteRenderer.color
Couleurs définies dans TileTypeHelper.GetColorForType()
Assets à Créer (Brief Artiste)
Spécifications Techniques

Format: PNG 32-bit avec transparence
Taille tuile: 256x256px (downscale automatique)
Compression: ASTC 6x6 (auto via SpriteImportProcessor.cs)
Style: Wax Moderne (motifs géométriques, couleurs vives)
Palette: Voir SO_ColorPalette.cs
Liste des Sprites Requis
Ingrédients (7 types) - Marché + Cuisine

Ingrédient	Couleur Ref	Variantes	Priorité
Tomate	Rouge (#E74C3C)	Cru + Cuit	🔴 Critique
Oignon	Violet (#9B59B6)	Cru + Cuit	🔴 Critique
Ail	Crème (#F5F5DC)	Cru + Cuit	🔴 Critique
Poisson	Bleu (#3498DB)	Cru + Cuit	🟡 Important
Viande	Marron (#8B4513)	Cru + Cuit	🟡 Important
Banane Plantain	Jaune (#F1C40F)	Cru + Cuit	🟡 Important
Attiéké	Orange (#E67E22)	-	🟡 Important
Fillers Cuisine (5 types)

Filler	Couleur Ref	Description
Charbon	Noir/Gris foncé	Braises rougeoyantes
Maggi	Jaune doré	Cube bouillon stylisé
Piment	Rouge vif	Piment oiseau ivoirien
Eau	Bleu clair	Goutte d'eau stylisée
Ustensile	Gris	Cuillère en bois/louche
Spéciaux (3 types)

Special	Effet Visuel	Animation
Élan	Éclair/Ligne cyan	Ligne brillante
Tornade	Spirale violette	Rotation
Explosion	Étoile/Burst orange	Expansion
Backgrounds (2 types)

Scène	Éléments	Taille
Marché	Bois naturel, bâches wax, étal	1920x1080
Cuisine	Carrelage coloré, motifs wax, mur	1920x1080
Comment Procéder
Option 1 : Avec Artiste 2D

1. Envoyer brief ci-dessus + SO_ColorPalette.cs
2. Artiste crée sprites dans Illustrator/Figma
3. Export PNG 256x256 avec transparence
4. Placer dans Assets/_Project/Sprites/Tiles/
5. SpriteImportProcessor.cs appliquera compression auto
Option 2 : Sans Artiste (Temporaire)

# Créer sprites basiques dans Figma/Canva
1. Utiliser formes géométriques simples
2. Appliquer couleurs de SO_ColorPalette
3. Export PNG 256x256
4. Import dans Unity > dossier Sprites/
5. Configurer Sprite Atlas (voir ci-dessous)
Option 3 : Assets Temporaires (Asset Store)

# Chercher "Food Icons" ou "Match-3 Tiles"
1. Asset Store: Free food/kitchen assets
2. Recolorer avec palette Mamie Cuisine
3. Placeholder jusqu'à vrais sprites
Configuration Sprite Atlas
Une fois les sprites importés :


1. Create > 2D > Sprite Atlas
2. Créer 2 atlas:
   - SpriteAtlas_Marche (ingredients crus)
   - SpriteAtlas_Cuisine (ingredients cuits + fillers + specials)
3. Drag & drop sprites dans "Objects for Packing"
4. Settings:
   - Include in Build: true
   - Max Texture Size: 2048x2048
   - Format: RGBA Compressed ASTC 6x6
Tester l'atlas :


1. Build Android
2. Vérifier taille APK < 80 Mo
3. Profiler: Window > Analysis > Profiler > Memory
📖 3. Documentation Workflow Artiste
Créer le Document
Créez Assets/_Project/Documentation/ArtistWorkflow.md :


# Workflow Artiste → Unity - Mamie Cuisine

## 1. Spécifications Techniques

### Format
- **Type:** PNG 32-bit avec canal alpha
- **Taille:** 256x256 pixels par sprite
- **Résolution:** 72 DPI minimum
- **Espace couleur:** sRGB

### Nommage
[Type][Nom][Variant].png

Exemples:

Ingredient_Tomate_Raw.png
Ingredient_Tomate_Cooked.png
Filler_Charbon.png
Special_Elan.png


### Structure Dossiers
Livraison_Sprites/
├── Ingredients/
│   ├── Raw/      (marché)
│   └── Cooked/   (cuisine)
├── Fillers/      (cuisine uniquement)
├── Specials/     (élan, tornade, explosion)
└── Backgrounds/  (marché, cuisine)



## 2. Palette Couleurs

Voir `Assets/_Project/Scripts/Data/SO_ColorPalette.cs`

**Principales:**
- Wax Orange: #E67E22
- Wax Red: #E74C3C
- Wax Yellow: #F1C40F
- Wax Purple: #9B59B6

## 3. Style Guide

### Direction "Wax Moderne"
- Motifs géométriques inspirés des tissus africains
- Couleurs vives et contrastées
- Formes simplifiées mais reconnaissables
- Contours noirs épais (3-4px)

### Références
- Tissus Wax hollandais
- Art géométrique africain
- Jeux: Candy Crush (clarté), Bejeweled (éclat)

## 4. Process d'Import Unity

### Étape 1: Placer les fichiers
Drag & drop dans:
Assets/_Project/Sprites/Tiles/[dossier approprié]



### Étape 2: Vérification Auto
Le script `SpriteImportProcessor.cs` appliquera automatiquement:
- Texture Type: Sprite (2D and UI)
- Sprite Mode: Single
- Compression: ASTC 6x6 (Android) / PVRTC 4-bit (iOS)
- Max Size: 256

### Étape 3: Configuration Sprite
Sélectionner sprite importé
Inspector > Sprite Editor
Pixels Per Unit: 32 (pour tuiles de 0.8 unité monde)
Apply


### Étape 4: Linking avec SO_TileSpriteConfig
```csharp
1. Ouvrir Assets/_Project/ScriptableObjects/TileSpriteConfig
2. Inspector: assigner sprites aux slots correspondants
3. Exemple:
   - Tomate.TileName: "Tomate"
   - Tomate.Sprite: drag Ingredient_Tomate_Raw
   - Tomate.FallbackColor: (auto depuis code)
5. Validation Visuelle
Test 1: Scene Prototype

1. Ouvrir Scenes/PrototypeGrid.unity
2. Play Mode
3. Régénérer grille (F2 > Regenerate)
4. Vérifier lisibilité, contraste, cohérence
Test 2: Build Android

1. File > Build Settings > Android
2. Build APK
3. Installer sur device budget (Tecno, Infinix)
4. Vérifier taille tuiles readable à 30cm de distance
Test 3: Performance

1. Window > Analysis > Profiler
2. Play Mode pendant 2 min
3. Memory: texture memory < 100 MB
4. CPU: draw calls < 50
6. Itération
Si sprites pas satisfaisants:

Ajuster dans logiciel source (Illustrator/Figma)
Re-export PNG
Overwrite fichiers existants dans Unity
Unity auto-reimport
Retest
7. Checklist Livraison
 Tous les sprites 256x256 PNG avec alpha
 Nommage conforme
 Structure dossiers respectée
 Fichiers sources (.ai / .fig) fournis
 Preview sheet (image grille de tous sprites)
 Notes variantes/alternatives si applicable


**Enregistrez ce fichier** et partagez-le avec l'artiste 2D.

---

## 📱 4. Readability Test 320pt (Device Physique)

### Prérequis
- Device Android budget : Tecno Spark 10, Infinix Hot 12, ou similaire
- Écran ~6.5" HD+ (720x1600)
- Budget < 100€

### Où Trouver un Device de Test

#### Option 1 : Achat Local
```bash
# Côte d'Ivoire
- Abidjan: Adjamé, Plateau (boutiques Tecno/Infinix)
- Prix: 50,000 - 80,000 FCFA (~75-120€)
Option 2 : Emprunt

# Demander à entourage
- Device Android entry-level 2021-2023
- Pas besoin du dernier modèle
Option 3 : Emulateur (moins fiable)

# Android Studio AVD
1. Download Android Studio
2. Tools > AVD Manager
3. Create Virtual Device:
   - Device: Generic Phone (720x1600)
   - API Level: 30 (Android 11)
   - RAM: 2GB
4. Limitations: ne teste pas vraiment la lisibilité physique
Test Readability - Protocole
Une fois le device obtenu :


1. Build APK: File > Build Settings > Build
2. Installer sur device via USB ou partage fichier
3. Lancer app en plein écran
Grille de Test :

Test	Action	Critère de Réussite
1. Distance normale	Tenir device à 30cm	Tuiles distinguables visuellement
2. Vision périphérique	À bout de bras (50cm)	Couleurs identifiables
3. Éclairage faible	Lumière ambiante faible	Contraste suffisant
4. Éclairage fort	Plein soleil/lumière directe	Pas de reflets gênants
5. Tap zones	Taper chaque tuile	Zone tactile >= 44x44pt (iOS), >= 48x48dp (Android)
Tailles Tuiles Actuelles

// Référence: GameConstants.cs
TILE_SIZE_MARKET_MIN = 46pt   // Marché 7x8
TILE_SIZE_KITCHEN_MIN = 53pt  // Cuisine 6x7
Calcul sur écran 720x1600 :

Largeur utilisable: ~680px (avec marges)
7 colonnes = ~97px/tuile ≈ 50pt @ 320dpi
CONFORME aux specs minimales ✅
Si Test Échoue
Problème : Tuiles trop petites


// Solution 1: Augmenter taille cellules
GridView._cellSize = 0.9f;  // au lieu de 0.8f

// Solution 2: Réduire grille (non recommandé)
MARKET_COLS = 6;  // au lieu de 7 (perte gameplay)
Problème : Couleurs pas assez contrastées


// Ajuster SO_ColorPalette.cs
// Augmenter saturation/luminosité
Problème : Tap zones trop petites


// SwipeInputManager: augmenter deadzone
SWIPE_DEAD_ZONE = 10f;  // au lieu de 5f
🎯 Plan d'Action Recommandé
Phase Immédiate (Avant Sprint 3)

✅ 1. Installer TextMeshPro (critique)
✅ 2. Installer Addressables
⏳ 3. Créer brief artiste + envoyer
⏳ 4. Créer ArtistWorkflow.md doc
Phase Court Terme (Sprint 3-4)

⏳ 5. Installer Firebase SDK
⏳ 6. Recevoir premiers sprites artiste
⏳ 7. Configurer Sprite Atlas
⏳ 8. Obtenir device test Android budget
Phase Moyen Terme (Sprint 5-6)

⏳ 9. Installer DOTween Pro
⏳ 10. Remplacer Lerp par DOTween
⏳ 11. Readability test sur device
⏳ 12. Installer Nice Vibrations (optionnel)
Phase Long Terme (Sprint 8+)

⏳ 13. Installer Unity Localization
⏳ 14. Setup FR/EN strings