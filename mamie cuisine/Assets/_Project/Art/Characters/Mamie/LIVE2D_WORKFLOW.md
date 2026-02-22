# Workflow Live2D - Mamie NAN

## 📁 Assets Disponibles
Vos assets sont déjà parfaitement préparés dans `NAN/` :

```
✅ nan_face_base.png    (1.7 MB - base du visage)
✅ nan_hair.png         (609 KB - cheveux)
✅ nan_eye_left.png     (75 KB - œil gauche blanc)
✅ nan_eye_right.png    (75 KB - œil droit blanc)
✅ nan_pupil_left.png   (23 KB - pupille gauche)
✅ nan_pupil_right.png  (23 KB - pupille droite)
✅ nan_eyebrow_left.png (156 KB - sourcil gauche)
✅ nan_eyebrow_right.png(157 KB - sourcil droit)
✅ nan_upper_lip.png    (77 KB - lèvre supérieure)
✅ nan_lower_lip.png    (115 KB - lèvre inférieure)
```

**Total : ~3.3 MB** → Optimisable à ~500 KB après export Live2D

---

## 🚀 Étapes du Workflow

### **ÉTAPE 1 : Préparation PSD pour Live2D**

#### 1.1 Créer le fichier Photoshop
```bash
# Ouvrir Photoshop
# Fichier > Nouveau > 2048x2048 px (résolution de travail)
```

#### 1.2 Importer les couches dans l'ordre Z (du fond au premier plan)
```
Ordre des calques (de bas en haut) :
├── nan_face_base
├── nan_eyebrow_left
├── nan_eyebrow_right
├── nan_eye_left
├── nan_eye_right
├── nan_pupil_left
├── nan_pupil_right
├── nan_upper_lip
├── nan_lower_lip
└── nan_hair (au-dessus de tout)
```

#### 1.3 Organisation des groupes (IMPORTANT pour Live2D)
```
Mamie_NAN (racine)
├── Hair
│   └── nan_hair
├── Face
│   ├── Eyebrows
│   │   ├── L_Eyebrow (nan_eyebrow_left)
│   │   └── R_Eyebrow (nan_eyebrow_right)
│   ├── Eyes
│   │   ├── L_Eye
│   │   │   ├── L_Eye_White (nan_eye_left)
│   │   │   └── L_Pupil (nan_pupil_left)
│   │   └── R_Eye
│   │       ├── R_Eye_White (nan_eye_right)
│   │       └── R_Pupil (nan_pupil_right)
│   ├── Mouth
│   │   ├── Upper_Lip (nan_upper_lip)
│   │   └── Lower_Lip (nan_lower_lip)
│   └── Base (nan_face_base)
```

**ASTUCE** : Les noms avec `L_` et `R_` sont automatiquement détectés par Live2D pour le mirroring.

#### 1.4 Vérification avant export
- [ ] Tous les calques sont nommés en ASCII (pas d'accents)
- [ ] Les calques sont bien ordonnés en Z
- [ ] Pas de calques vides ou cachés
- [ ] Résolution : 2048x2048 minimum

#### 1.5 Sauvegarder
```
Fichier > Enregistrer sous > nan_mamie.psd
```

---

### **ÉTAPE 2 : Import dans Live2D Cubism**

#### 2.1 Installer Live2D Cubism (gratuit)
- Télécharger : https://www.live2d.com/en/download/cubism/
- Version recommandée : **Cubism Editor 5.0+** (compatible Unity 6)
- Licence : Gratuite pour revenus < 1M$

#### 2.2 Créer un nouveau modèle
```
Live2D Cubism > Fichier > Nouveau modèle
├── Nom : Mamie_NAN
├── Taille canvas : 2048x2048
└── Importer PSD : nan_mamie.psd
```

**⚠️ IMPORTANT** : Cocher "Conserver la hiérarchie des groupes"

#### 2.3 Vérification post-import
- [ ] Tous les ArtMeshes sont créés
- [ ] La hiérarchie est préservée
- [ ] Les textures sont correctement appliquées

---

### **ÉTAPE 3 : Rigging Facial (Setup des paramètres)**

#### 3.1 Paramètres de base à créer

**Yeux** (8 paramètres)
```
- ParamEyeLOpen      (0.0 à 1.0) → Ouverture œil gauche
- ParamEyeROpen      (0.0 à 1.0) → Ouverture œil droit
- ParamEyeLSmile     (-1.0 à 1.0) → Forme œil gauche (plissé/surpris)
- ParamEyeRSmile     (-1.0 à 1.0) → Forme œil droit
- ParamEyeBallX      (-1.0 à 1.0) → Regard horizontal
- ParamEyeBallY      (-1.0 à 1.0) → Regard vertical
- ParamBrowLY        (-1.0 à 1.0) → Sourcil gauche haut/bas
- ParamBrowRY        (-1.0 à 1.0) → Sourcil droit haut/bas
```

**Bouche** (3 paramètres)
```
- ParamMouthOpenY    (0.0 à 1.0) → Ouverture bouche
- ParamMouthForm     (-1.0 à 1.0) → Forme bouche (sourire/moue)
- ParamMouthSizeX    (-1.0 à 1.0) → Largeur bouche
```

**Tête** (3 paramètres - optionnel)
```
- ParamAngleX        (-30.0 à 30.0) → Rotation gauche/droite
- ParamAngleY        (-30.0 à 30.0) → Inclinaison haut/bas
- ParamAngleZ        (-30.0 à 30.0) → Rotation sur l'axe Z
```

**TOTAL : ~14 paramètres** (bon pour budget phones)

#### 3.2 Techniques de rigging

**Clignement des yeux**
```
1. Sélectionner L_Eye_White et L_Pupil
2. Créer déformateur de rotation (rotation deformer)
3. Lier au ParamEyeLOpen
4. Key 0.0 : Yeux fermés (déformation verticale à 0%)
5. Key 1.0 : Yeux ouverts (100%)
```

**Mouvement des pupilles**
```
1. Sélectionner L_Pupil
2. Créer déformateur de déplacement (warp deformer 2x2)
3. Lier à ParamEyeBallX et ParamEyeBallY
4. Key (-1,-1) : Pupille en haut à gauche
5. Key (1,1) : Pupille en bas à droite
```

**Bouche pour lip-sync**
```
1. Sélectionner Upper_Lip et Lower_Lip
2. Créer rotation deformer sur chaque lèvre
3. Lier à ParamMouthOpenY
4. Key 0.0 : Bouche fermée
5. Key 1.0 : Bouche grande ouverte (phonème "A")
```

---

### **ÉTAPE 4 : Animations (Motions)**

#### 4.1 Créer les animations de base

**Idle (boucle passive)**
```
Durée : 3-5 secondes
- Clignement naturel (0.2s fermé, 3s ouvert)
- Micro-mouvements du regard (±5° aléatoires)
- Respiration subtile (ParamBodyY si créé)
```

**Happy (joie)**
```
Durée : 1-2 secondes
- Sourcils relevés (ParamBrowY = 0.8)
- Yeux plissés (ParamEyeSmile = 0.6)
- Bouche souriante (ParamMouthForm = 1.0)
```

**Sad (tristesse)**
```
Durée : 1-2 secondes
- Sourcils abaissés (ParamBrowY = -0.7)
- Yeux légèrement fermés (ParamEyeOpen = 0.7)
- Bouche vers le bas (ParamMouthForm = -0.8)
```

**Angry (colère)**
```
Durée : 1-2 secondes
- Sourcils froncés et baissés
- Yeux grands ouverts (ParamEyeOpen = 1.0)
- Bouche pincée
```

**Lip-sync (parole)**
```
Durée : Variable (selon dialogue)
- Automatique via SDK Unity
- Phonèmes : A, I, U, E, O + Fermé
```

#### 4.2 Exporter les motions
```
Fichier > Export Motion > Format .motion3.json
├── idle.motion3.json
├── happy.motion3.json
├── sad.motion3.json
├── angry.motion3.json
└── lipsync.motion3.json
```

---

### **ÉTAPE 5 : Export pour Unity**

#### 5.1 Embedded vs Runtime
**Choisir Runtime** (recommandé pour APK léger)
```
Fichier > Export Embedded > Runtime
├── Format : .moc3 (binaire)
├── Texture Atlas : 2048x2048 (1 texture unique)
└── Include motions : ✅
```

#### 5.2 Fichiers générés
```
Mamie_NAN/
├── Mamie_NAN.moc3          (modèle binaire ~100 KB)
├── Mamie_NAN.model3.json   (métadonnées)
├── Mamie_NAN.physics3.json (physique cheveux - optionnel)
├── Mamie_NAN.cdi3.json     (données Cubism)
├── textures/
│   └── Mamie_NAN.2048.png  (~500 KB après compression)
└── motions/
    ├── idle.motion3.json
    ├── happy.motion3.json
    ├── sad.motion3.json
    └── angry.motion3.json
```

**TOTAL APK : ~700 KB par mamie** (vs 3.3 MB PNG originaux)

---

### **ÉTAPE 6 : Intégration Unity**

#### 6.1 Installer Live2D Cubism SDK for Unity
```bash
# Dans Unity Package Manager
Window > Package Manager > Add package from git URL
https://github.com/Live2D/CubismUnityComponents.git
```

**OU** télécharger depuis : https://www.live2d.com/en/sdk/download/unity/

#### 6.2 Importer le modèle
```
1. Copier le dossier Mamie_NAN/ dans Assets/_Project/Art/Characters/Mamie/Live2D/
2. Glisser Mamie_NAN.model3.json dans la scène
3. Unity génère automatiquement le prefab
```

#### 6.3 Structure Unity générée
```
Mamie_NAN (GameObject)
├── CubismModel (component)
├── CubismRenderController
├── CubismMouthController (pour lip-sync)
└── CubismEyeBlinkController (clignement auto)
```

#### 6.4 Script de contrôle centralisé (PERFORMANCE)

**IMPORTANT** : Ne PAS utiliser le LateUpdate() par défaut du SDK !

Créer un contrôleur centralisé :

```csharp
// Assets/_Project/Scripts/UI/MamieLive2DController.cs
using UnityEngine;
using Live2D.Cubism.Core;
using Live2D.Cubism.Framework;

public class MamieLive2DController : MonoBehaviour
{
    [SerializeField] private CubismModel _model;
    private CubismParameter[] _parameters;

    // États émotionnels
    public enum Emotion { Idle, Happy, Sad, Angry }
    private Emotion _currentEmotion = Emotion.Idle;

    void Awake()
    {
        // Cache tous les paramètres une seule fois
        _parameters = _model.Parameters;
    }

    void Update() // UN SEUL Update centralisé
    {
        // Batch update de tous les paramètres
        UpdateEmotion();
        UpdateBlinking();
        UpdateLipSync();

        // Force update du modèle en une seule fois
        _model.ForceUpdateNow();
    }

    public void SetEmotion(Emotion emotion)
    {
        _currentEmotion = emotion;
        // Jouer l'animation correspondante
        PlayMotion(emotion.ToString().ToLower());
    }

    private void UpdateEmotion()
    {
        // Interpolation fluide des paramètres selon _currentEmotion
    }

    private void UpdateBlinking()
    {
        // Clignement naturel (~3-5 secondes)
    }

    private void UpdateLipSync()
    {
        // Si dialogue actif, moduler ParamMouthOpenY
        if (DialogueManager.Instance.IsSpeaking)
        {
            float volume = AudioManager.GetVoiceVolume();
            SetParameter("ParamMouthOpenY", volume);
        }
    }

    private void SetParameter(string name, float value)
    {
        foreach (var param in _parameters)
        {
            if (param.Id == name)
            {
                param.Value = value;
                break;
            }
        }
    }

    private void PlayMotion(string motionName)
    {
        // Charger et jouer le .motion3.json
        var motion = Resources.Load<TextAsset>($"Live2D/Mamie_NAN/motions/{motionName}");
        // ... logique de playback
    }
}
```

#### 6.5 Optimisation pour budget phones

**Réduire les draw calls**
```csharp
// Dans l'inspector du CubismRenderController
├── Update Mode : Manual (contrôlé par notre script)
├── Sorting Order : 10 (au-dessus du HUD)
└── Culling : Enable (masquer si hors écran)
```

**Limiter les paramètres actifs**
```
- Désactiver ParamAngleX/Y/Z si pas de rotation de tête
- Garder seulement 8-10 paramètres actifs
- Utiliser Blend Shapes au lieu de Warp Deformers quand possible
```

**Compression de texture**
```
1. Sélectionner Mamie_NAN.2048.png dans Unity
2. Inspector :
   ├── Max Size : 1024 (suffisant pour mobile)
   ├── Compression : ASTC 6x6 (Android) / PVRTC 4bits (iOS)
   └── Mipmap : Désactivé
→ Taille finale : ~200-300 KB
```

---

## 📊 Performances Cibles

### Budget Phones (Tecno Spark 10)
```
✅ 1 mamie visible : 0.5-1 ms/frame
✅ APK footprint : ~500 KB par mamie
✅ RAM usage : ~10-15 MB par modèle chargé
✅ Draw calls : 1-2 par mamie (texture atlas)
```

### Limites à respecter
```
❌ NE PAS : Charger plus de 1 mamie en même temps
❌ NE PAS : Utiliser LateUpdate() du SDK (trop lent)
❌ NE PAS : Dépasser 100 paramètres par modèle
✅ FAIRE : Centraliser update dans un seul contrôleur
✅ FAIRE : Désactiver le modèle quand invisible
✅ FAIRE : Pré-charger les motions essentiels
```

---

## 🎯 Checklist Finale

### Avant export Live2D
- [ ] PSD bien organisé en groupes
- [ ] Noms de calques en ASCII
- [ ] Pas de calques vides
- [ ] Hiérarchie L_/R_ respectée

### Dans Live2D Cubism
- [ ] ≤ 15 paramètres créés
- [ ] Rigging des yeux (clignement + regard)
- [ ] Rigging de la bouche (lip-sync)
- [ ] Sourcils animés
- [ ] 4-5 motions exportés (idle, happy, sad, angry, lipsync)
- [ ] Physics sur cheveux (optionnel)

### Dans Unity
- [ ] SDK Live2D installé
- [ ] Modèle importé dans Live2D/Mamie_NAN/
- [ ] Prefab généré automatiquement
- [ ] Contrôleur centralisé créé
- [ ] Texture compressée (ASTC/PVRTC)
- [ ] Test sur device Android (30 FPS stable)

---

## 🔗 Ressources

### Téléchargements
- **Live2D Cubism Editor** : https://www.live2d.com/en/download/cubism/
- **Cubism SDK for Unity** : https://www.live2d.com/en/sdk/download/unity/
- **Documentation officielle** : https://docs.live2d.com/en/

### Tutoriels recommandés
1. **Setup de base** : https://docs.live2d.com/en/cubism-editor-manual/first-step/
2. **Rigging facial** : https://www.youtube.com/watch?v=... (Live2D official)
3. **Unity integration** : https://docs.live2d.com/en/cubism-sdk-tutorials/unity/

### Support
- Forum officiel : https://community.live2d.com/
- Discord Live2D : https://discord.gg/live2d

---

## 📝 Notes pour Mamie Cuisine

### Cas d'usage dans le jeu
```
1. MamieBannerUI (haut d'écran)
   → Mamie_NAN en petit (256x256), idle loop, pas de lip-sync

2. MamieDialogueUI (dialogue complet)
   → Mamie_NAN en grand (512x512), lip-sync actif, émotions changeantes

3. MamieHostessUI (écran d'accueil)
   → Mamie_NAN medium (384x384), idle + happy au tap, pas de lip-sync
```

### Autres mamies à créer
Si vous avez d'autres mamies (Mamie Abidjan, Mamie Bouaké, etc.) :
- Réutiliser le même rig (copier les paramètres)
- Juste changer les textures (swap PSD)
- = Gain de temps massif !

---

**Version** : 1.0
**Auteur** : Workflow pour Mamie Cuisine
**Dernière mise à jour** : 2026-02-22
