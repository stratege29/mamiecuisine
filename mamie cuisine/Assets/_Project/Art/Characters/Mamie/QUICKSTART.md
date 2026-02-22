# 🚀 Quick Start - Animations Live2D Mamie

## ✅ Ce qui est déjà prêt

Vos assets sont **déjà séparés en couches** et prêts pour Live2D :

```
✅ 10 fichiers PNG dans NAN/
✅ Couches séparées (visage, yeux, sourcils, lèvres, cheveux)
✅ Nomenclature claire (nan_eye_left, nan_pupil_right, etc.)
✅ Scripts Unity créés (MamieLive2DController.cs)
```

---

## 📋 Prochaines Étapes (dans l'ordre)

### **ÉTAPE 1 : Installer Live2D Cubism** ⏱️ 10 min

1. Télécharger **Live2D Cubism Editor** (gratuit)
   - URL : https://www.live2d.com/en/download/cubism/
   - Version : **5.0 ou supérieur**
   - Plateforme : macOS / Windows

2. Créer un compte Live2D (gratuit)
   - Licence indie : OK si revenus < 1M$

3. Installer l'éditeur
   - Lancer l'installateur
   - Accepter les termes
   - Lancer Cubism Editor

---

### **ÉTAPE 2 : Créer le fichier PSD** ⏱️ 15 min

#### 2.1 Ouvrir Photoshop

```
Fichier > Nouveau
- Taille : 2048 x 2048 px
- Résolution : 72 dpi
- Mode couleur : RVB 8 bits
- Arrière-plan : Transparent
```

#### 2.2 Importer les couches dans l'ordre

**IMPORTANT** : Importer du FOND vers le PREMIER PLAN

```bash
# Depuis le Terminal (macOS) ou PowerShell (Windows)
cd "mamie cuisine/Assets/_Project/Art/Characters/Mamie/NAN"

# Vérifier que les fichiers sont bien là
ls -l *.png
```

**Dans Photoshop :**

1. `Fichier > Importer et incorporer` (ou drag & drop)
2. Sélectionner TOUS les fichiers PNG
3. Les placer au centre du canvas (2048x2048)

#### 2.3 Organiser en groupes hiérarchiques

```
Structure de calques (EXACTE) :
│
├── [Groupe] Hair
│   └── nan_hair
│
├── [Groupe] Face
│   │
│   ├── [Groupe] Eyebrows
│   │   ├── L_Eyebrow → Renommer nan_eyebrow_left
│   │   └── R_Eyebrow → Renommer nan_eyebrow_right
│   │
│   ├── [Groupe] Eyes
│   │   ├── [Groupe] L_Eye
│   │   │   ├── L_Eye_White → Renommer nan_eye_left
│   │   │   └── L_Pupil → Renommer nan_pupil_left
│   │   └── [Groupe] R_Eye
│   │       ├── R_Eye_White → Renommer nan_eye_right
│   │       └── R_Pupil → Renommer nan_pupil_right
│   │
│   ├── [Groupe] Mouth
│   │   ├── Upper_Lip → Renommer nan_upper_lip
│   │   └── Lower_Lip → Renommer nan_lower_lip
│   │
│   └── Base → Renommer nan_face_base
```

**ASTUCE Photoshop** :
- Créer un groupe : `Cmd/Ctrl + G`
- Renommer : Double-clic sur le nom
- Ordre Z : Les calques du bas sont DERRIÈRE

#### 2.4 Sauvegarder

```
Fichier > Enregistrer sous
- Nom : Mamie_NAN.psd
- Emplacement : mamie cuisine/Assets/_Project/Art/Characters/Mamie/Live2D/Source/
- Format : Photoshop (.psd)
```

**⚠️ Checklist avant de continuer** :
- [ ] Tous les calques sont nommés en ASCII (pas d'accents, pas d'espaces)
- [ ] Les groupes L_Eye et R_Eye contiennent bien 2 calques chacun
- [ ] Le fichier fait ~2048x2048 px
- [ ] Les couches sont ordonnées du fond au premier plan

---

### **ÉTAPE 3 : Importer dans Live2D Cubism** ⏱️ 20 min

#### 3.1 Créer un nouveau modèle

```
Live2D Cubism Editor > Fichier > Nouveau modèle
│
├── Nom du modèle : Mamie_NAN
├── Taille du canevas : 2048 x 2048
└── ✅ Importer un fichier PSD
```

#### 3.2 Sélectionner le PSD

```
Browse > Mamie_NAN.psd
│
Options d'import :
├── ✅ Conserver la hiérarchie des groupes
├── ✅ Créer automatiquement les ArtMeshes
└── ❌ Créer des déformateurs automatiquement (on le fera manuellement)
```

Cliquer sur **OK**

#### 3.3 Vérifier l'import

Vous devriez voir dans le panneau **Parts** (à gauche) :

```
✅ Mamie_NAN (racine)
  ✅ Hair
  ✅ Face
    ✅ Eyebrows (2 ArtMeshes)
    ✅ Eyes (4 ArtMeshes)
    ✅ Mouth (2 ArtMeshes)
    ✅ Base (1 ArtMesh)
```

**Total attendu : 9 ArtMeshes**

Si certains ArtMeshes sont manquants, vérifier le PSD et ré-importer.

---

### **ÉTAPE 4 : Rigging de base** ⏱️ 30 min

#### 4.1 Créer les paramètres

```
Panneau Parameters (droite) > Bouton [+]
```

**Créer ces 8 paramètres essentiels** :

| Nom du paramètre | Min  | Max | Default | Description |
|------------------|------|-----|---------|-------------|
| `ParamEyeLOpen`  | 0.0  | 1.0 | 1.0     | Ouverture œil gauche |
| `ParamEyeROpen`  | 0.0  | 1.0 | 1.0     | Ouverture œil droit |
| `ParamEyeBallX`  | -1.0 | 1.0 | 0.0     | Regard horizontal |
| `ParamEyeBallY`  | -1.0 | 1.0 | 0.0     | Regard vertical |
| `ParamBrowLY`    | -1.0 | 1.0 | 0.0     | Sourcil gauche haut/bas |
| `ParamBrowRY`    | -1.0 | 1.0 | 0.0     | Sourcil droit haut/bas |
| `ParamMouthOpenY`| 0.0  | 1.0 | 0.0     | Ouverture bouche |
| `ParamMouthForm` | -1.0 | 1.0 | 0.0     | Forme bouche (sourire/moue) |

#### 4.2 Rig du clignement (œil gauche)

**Tutoriel étape par étape** :

1. Sélectionner `L_Eye_White` et `L_Pupil` dans le panneau Parts
2. Menu : `Modèle > Créer un déformateur > Rotation Deformer`
3. Renommer le déformateur : `Deform_L_Eye_Blink`
4. Sélectionner le déformateur dans Parts
5. Clic droit sur `ParamEyeLOpen` > **Lier au déformateur**
6. Dans la timeline en bas :
   - **Key 0.0** : Tourner le déformateur pour fermer l'œil (rotation ~90°)
   - **Key 1.0** : Laisser l'œil ouvert (rotation 0°)

**Répéter pour l'œil droit** (R_Eye_White + R_Pupil → ParamEyeROpen)

**Test** : Bouger le slider `ParamEyeLOpen` → L'œil doit se fermer/ouvrir

#### 4.3 Rig du regard (pupilles)

1. Sélectionner `L_Pupil`
2. Créer un `Warp Deformer` (2x2 points)
3. Lier à `ParamEyeBallX` ET `ParamEyeBallY` (double liaison)
4. Dans la vue 2D :
   - **Key (-1, 0)** : Déplacer la pupille à GAUCHE
   - **Key (1, 0)** : Déplacer la pupille à DROITE
   - **Key (0, -1)** : Déplacer la pupille en HAUT
   - **Key (0, 1)** : Déplacer la pupille en BAS

**Répéter pour R_Pupil**

**Test** : Bouger les sliders `ParamEyeBallX/Y` → Les pupilles doivent suivre

#### 4.4 Rig de la bouche

1. Sélectionner `Upper_Lip` et `Lower_Lip`
2. Créer un `Rotation Deformer` sur chaque lèvre
3. Lier à `ParamMouthOpenY`
4. Keys :
   - **0.0** : Bouche fermée (lèvres proches)
   - **1.0** : Bouche grande ouverte (lèvre sup monte, lèvre inf descend)

**Test** : Bouger `ParamMouthOpenY` → La bouche s'ouvre/ferme

---

### **ÉTAPE 5 : Créer une animation Idle** ⏱️ 10 min

```
Panneau Animation (en bas) > Nouvelle animation
- Nom : idle
- Durée : 4 secondes (120 frames à 30 FPS)
- Type : Loop
```

**Keyframes à créer** :

| Frame | Paramètre | Valeur | Description |
|-------|-----------|--------|-------------|
| 0     | ParamEyeLOpen | 1.0 | Yeux ouverts |
| 30    | ParamEyeLOpen | 0.0 | Clignement |
| 36    | ParamEyeLOpen | 1.0 | Yeux rouverts |
| 90    | ParamEyeBallX | 0.2 | Regard légèrement à droite |
| 120   | ParamEyeBallX | 0.0 | Regard au centre (retour) |

**Lire l'animation** : Bouton Play ▶️ → Mamie doit cligner des yeux et bouger légèrement le regard

---

### **ÉTAPE 6 : Export pour Unity** ⏱️ 5 min

```
Fichier > Exporter modèle intégré > Runtime
│
Options :
├── Dossier de sortie : mamie cuisine/Assets/_Project/Art/Characters/Mamie/Live2D/Mamie_NAN/
├── ✅ Exporter le modèle (.moc3)
├── ✅ Exporter les textures (PNG)
├── ✅ Créer un atlas de texture (2048x2048)
└── ✅ Inclure les motions
```

Cliquer sur **Exporter**

**Fichiers générés** :

```
Mamie_NAN/
├── Mamie_NAN.moc3
├── Mamie_NAN.model3.json
├── Mamie_NAN.physics3.json (optionnel)
├── textures/
│   └── texture_00.png (~500 KB)
└── motions/
    └── idle.motion3.json
```

---

### **ÉTAPE 7 : Import dans Unity** ⏱️ 15 min

#### 7.1 Installer le SDK Live2D

```
Unity > Window > Package Manager
> [+] > Add package from git URL
> https://github.com/Live2D/CubismUnityComponents.git
```

**OU** télécharger le .unitypackage depuis :
https://www.live2d.com/en/sdk/download/unity/

#### 7.2 Importer le modèle

1. **Rafraîchir Unity** (les fichiers sont déjà dans Assets/)
2. Sélectionner `Mamie_NAN.model3.json` dans le Project
3. Inspector : Vérifier que c'est bien détecté comme "Cubism Model"
4. **Glisser-déposer** `Mamie_NAN.model3.json` dans la scène

Unity génère automatiquement un GameObject avec :
```
Mamie_NAN
├── CubismModel
├── CubismRenderController
├── CubismMouthController
└── CubismEyeBlinkController
```

#### 7.3 Ajouter le contrôleur custom

1. Sélectionner le GameObject `Mamie_NAN`
2. Add Component > `MamieLive2DController` (script créé précédemment)
3. Dans l'Inspector :
   ```
   MamieLive2DController
   ├── Model : [Auto-assigné]
   ├── Auto Play Idle : ✅
   ├── Enable Blinking : ✅
   ├── Blink Interval Min : 3
   ├── Blink Interval Max : 5
   └── Target Frame Rate : 30
   ```

#### 7.4 Test en Play Mode

1. **Play** ▶️
2. Vérifier :
   - [ ] Mamie est visible
   - [ ] L'animation idle joue
   - [ ] Les yeux clignent naturellement
   - [ ] Pas d'erreur dans la Console

**Si tout fonctionne** → **BRAVO ! 🎉** Vous avez intégré Live2D avec succès !

---

## 🧪 Tests Avancés

### Test des émotions

Dans l'Inspector du `MamieLive2DController`, faites un clic droit :

```
> Test Happy Emotion
> Test Sad Emotion
> Test Angry Emotion
```

Mamie doit changer d'expression instantanément.

### Test dans le jeu

Créer un script de test :

```csharp
// Test en jeu
void Update()
{
    if (Input.GetKeyDown(KeyCode.Alpha1))
        GetComponent<MamieLive2DController>().SetEmotion(MamieLive2DController.Emotion.Happy);

    if (Input.GetKeyDown(KeyCode.Alpha2))
        GetComponent<MamieLive2DController>().SetEmotion(MamieLive2DController.Emotion.Sad);
}
```

---

## 🎯 Checklist Finale

- [ ] Live2D Cubism Editor installé
- [ ] PSD créé avec les 9 couches organisées
- [ ] Modèle importé dans Cubism (9 ArtMeshes)
- [ ] 8 paramètres créés (yeux, bouche, sourcils)
- [ ] Rigging des yeux (clignement + regard)
- [ ] Rigging de la bouche (ouverture)
- [ ] Animation idle créée et testée
- [ ] Modèle exporté (.moc3 + textures)
- [ ] SDK Unity installé
- [ ] Modèle importé dans Unity
- [ ] MamieLive2DController attaché
- [ ] Test en Play Mode réussi

---

## ⚠️ Problèmes Courants

### "ArtMeshes manquants après import"
→ Vérifier que le PSD a bien tous les calques visibles et nommés correctement

### "Les yeux ne clignent pas"
→ Vérifier que les déformateurs sont bien liés aux paramètres `ParamEyeLOpen/ROpen`

### "Textures manquantes dans Unity"
→ Re-exporter depuis Cubism avec "Créer un atlas de texture" activé

### "Performance trop lente"
→ Réduire la taille de texture à 1024x1024 dans les paramètres d'export

### "Mamie ne s'affiche pas dans Unity"
→ Vérifier le Sorting Layer et Order in Layer (doit être > 0)

---

## 📚 Ressources

- **Tutoriel officiel Live2D** : https://docs.live2d.com/en/cubism-editor-manual/
- **SDK Unity docs** : https://docs.live2d.com/en/cubism-sdk-tutorials/unity/
- **Forum Live2D** : https://community.live2d.com/
- **Votre guide complet** : [LIVE2D_WORKFLOW.md](./LIVE2D_WORKFLOW.md)

---

**Temps total estimé : ~2h pour le premier modèle**

Une fois le workflow maîtrisé, les suivants (autres mamies) prendront seulement ~30 minutes chacun ! 🚀
