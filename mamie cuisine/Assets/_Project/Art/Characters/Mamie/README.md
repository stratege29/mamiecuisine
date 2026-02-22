# 📁 Assets Mamie - Live2D Animation System

## 📖 Documentation Disponible

### 🚀 [QUICKSTART.md](./QUICKSTART.md)
**Commencez ici !** Guide pas-à-pas pour transformer vos PNG en animations Live2D fonctionnelles dans Unity.

- ✅ Étapes numérotées claires
- ✅ Checklist à chaque étape
- ✅ Temps estimé : ~2h pour le premier modèle
- ✅ Résolution de problèmes courants

**→ À lire en PREMIER si c'est votre première fois avec Live2D**

---

### 📚 [LIVE2D_WORKFLOW.md](./LIVE2D_WORKFLOW.md)
Documentation complète et approfondie du workflow Live2D.

- 🔍 Explications détaillées de chaque étape
- 🎯 Objectifs de performance pour budget phones
- 💡 Techniques de rigging avancées
- 🛠️ Optimisations Unity spécifiques
- 📊 Benchmarks et métriques

**→ À consulter pour comprendre le "pourquoi" et aller plus loin**

---

### 💻 Scripts Unity

#### [MamieLive2DController.cs](../../Scripts/UI/MamieLive2DController.cs)
Contrôleur principal optimisé pour les animations Live2D de Mamie.

**Fonctionnalités** :
- ✅ Gestion des émotions (Idle, Happy, Sad, Angry, Surprised, Thinking)
- ✅ Clignement automatique des yeux (configurable)
- ✅ Lip-sync basé sur l'analyse audio
- ✅ Optimisations pour budget phones (update centralisé)
- ✅ API simple et intuitive

**Usage** :
```csharp
var controller = GetComponent<MamieLive2DController>();
controller.SetEmotion(MamieLive2DController.Emotion.Happy);
controller.SetLipSyncEnabled(true);
```

---

#### [Example_MamieDialogueIntegration.cs](../../Scripts/UI/Example_MamieDialogueIntegration.cs)
Exemples d'intégration avec vos systèmes de dialogue, tutoriel, et événements.

**Contenu** :
- 🔌 Intégration avec MamieDialogueUI existant
- 🎮 Réactions aux événements de gameplay
- 💬 Système de dialogue avec typage progressif
- 🎭 Détection automatique d'émotion par mots-clés

**→ Adaptez ces exemples à votre code existant**

---

## 📂 Structure des Dossiers

```
Mamie/
├── README.md                    ← Vous êtes ici
├── QUICKSTART.md                ← Guide de démarrage rapide
├── LIVE2D_WORKFLOW.md           ← Documentation complète
│
├── NAN/                         ← Assets sources (PNG séparés)
│   ├── nan_face_base.png
│   ├── nan_hair.png
│   ├── nan_eye_left.png
│   ├── nan_eye_right.png
│   ├── nan_pupil_left.png
│   ├── nan_pupil_right.png
│   ├── nan_eyebrow_left.png
│   ├── nan_eyebrow_right.png
│   ├── nan_upper_lip.png
│   └── nan_lower_lip.png
│
├── Live2D/                      ← Modèles Live2D exportés
│   ├── Source/                  ← Fichiers PSD source
│   │   └── Mamie_NAN.psd
│   │
│   └── Mamie_NAN/               ← Export Unity (généré par Cubism)
│       ├── Mamie_NAN.moc3
│       ├── Mamie_NAN.model3.json
│       ├── textures/
│       │   └── texture_00.png
│       └── motions/
│           ├── idle.motion3.json
│           ├── happy.motion3.json
│           ├── sad.motion3.json
│           └── angry.motion3.json
│
└── Prefabs/                     ← Prefabs Unity (à créer)
    ├── Mamie_NAN_Dialogue.prefab
    ├── Mamie_NAN_Banner.prefab
    └── Mamie_NAN_Hostess.prefab
```

---

## 🎯 Workflow Résumé

```
PNG sources (NAN/)
        ↓
Photoshop (organiser en PSD)
        ↓
Live2D Cubism (rig + animations)
        ↓
Export .moc3 + textures
        ↓
Unity (import + MamieLive2DController)
        ↓
Intégration dans le jeu
```

**Temps total : ~2h pour le premier modèle, puis ~30 min par mamie suivante**

---

## 📊 Performances Cibles

### Budget Phones (Tecno Spark 10)

| Métrique | Objectif | Réel (à mesurer) |
|----------|----------|------------------|
| **FPS impact** | < 1 ms/frame | - |
| **APK size** | ~500 KB/mamie | - |
| **RAM usage** | ~10-15 MB chargé | - |
| **Draw calls** | 1-2 par mamie | - |
| **Texture size** | 1024x1024 (200 KB) | - |

### Optimisations Appliquées

✅ **Update centralisé** (pas de LateUpdate par composant)
✅ **Culling** (désactivation hors écran)
✅ **Texture atlas** (1 seule texture par mamie)
✅ **Compression ASTC** (Android) / PVRTC (iOS)
✅ **Limitation à 1 mamie visible** simultanément

---

## 🧩 Intégration avec le Jeu

### Cas d'Usage Identifiés

#### 1. **MamieBannerUI** (haut d'écran)
```
Taille : 256x256 px
Animation : Idle loop seulement
Lip-sync : Non
Émotions : Non (toujours neutre)
```

#### 2. **MamieDialogueUI** (dialogue complet)
```
Taille : 512x512 px
Animation : Idle + émotions dynamiques
Lip-sync : Oui (synchronisé avec audio)
Émotions : Oui (Happy, Sad, Angry selon contexte)
```

#### 3. **MamieHostessUI** (écran d'accueil)
```
Taille : 384x384 px
Animation : Idle + Happy au tap
Lip-sync : Non
Émotions : Idle ↔ Happy
```

---

## 🔧 Prochaines Étapes Recommandées

### Phase 1 : Setup Initial (maintenant)
- [ ] Lire QUICKSTART.md
- [ ] Installer Live2D Cubism
- [ ] Créer le PSD Mamie_NAN
- [ ] Import + rig dans Cubism

### Phase 2 : Intégration Unity (après rig)
- [ ] Installer SDK Live2D Unity
- [ ] Import du modèle .moc3
- [ ] Tester MamieLive2DController
- [ ] Créer les 3 prefabs (Banner, Dialogue, Hostess)

### Phase 3 : Connexion au Jeu (final)
- [ ] Intégrer avec MamieDialogueUI existant
- [ ] Connecter aux événements GameEvents
- [ ] Ajouter les voix audio pour lip-sync
- [ ] Tester sur device Android réel

### Phase 4 : Autres Mamies (optionnel)
- [ ] Identifier les autres mamies à animer
- [ ] Réutiliser le rig (copier paramètres)
- [ ] Swap uniquement les textures PSD
- [ ] Export et import Unity

---

## 🐛 Débogage

### Si problème dans Live2D Cubism
1. Vérifier que le PSD a tous les calques visibles
2. Noms de calques en ASCII (pas d'accents)
3. Groupes L_/R_ respectés pour mirroring auto

### Si problème dans Unity
1. Console Unity → chercher erreurs Live2D
2. Vérifier que le SDK est bien installé
3. Modèle .model3.json bien détecté (icône Cubism)
4. Sorting Layer > 0 pour affichage

### Si performance trop lente
1. Texture > 1024x1024 → réduire à 512 ou 1024
2. Désactiver physics si activé
3. Limiter à 10-15 paramètres actifs max
4. Vérifier que Update() centralisé (pas LateUpdate)

---

## 📞 Support

### Ressources Live2D Officielles
- **Docs** : https://docs.live2d.com/
- **Forum** : https://community.live2d.com/
- **Discord** : https://discord.gg/live2d
- **Tutoriels vidéo** : https://www.youtube.com/c/Live2D

### Documentation Projet
- **Plan du jeu** : `mamie cuisine/plan/`
- **GDD** : (à définir)
- **Specs UI** : (à définir)

---

## 📝 Notes

### Licence Live2D
```
✅ Gratuite pour indie devs (revenus < 1M$/an)
✅ Utilisation commerciale autorisée
✅ Pas de watermark
```

### Assets Existants
Les PNG dans `NAN/` sont **déjà prêts** - pas besoin de KomikoAI ou Z-Image car les couches sont déjà séparées ! 🎉

---

**Version** : 1.0
**Date** : 2026-02-22
**Auteur** : Mamie Cuisine - Live2D Integration
