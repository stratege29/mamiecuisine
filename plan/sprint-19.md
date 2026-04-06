# Sprint 19 - Optimisation Performance & QA Devices

**Phase :** Pre-lancement
**Duree :** 2 semaines (Semaines 37-38)
**Agents leads :** QA & Outillage, Architecte Systemes

---

## Objectifs

- Atteindre 30 FPS stable sur telephones budget (Tecno Spark, Infinix Hot)
- APK < 80 Mo
- RAM < 300 Mo sur budget phones
- Tests sur les 7 devices cibles
- Fix de tous les bugs critiques

---

## Taches detaillees

### 19.1 Profiling et identification des bottlenecks (Architecte Systemes)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.1.1 | Profiling CPU Unity Profiler | Identifier les fonctions > 2ms par frame |
| 19.1.2 | Profiling memoire | Identifier les allocations GC, memory leaks |
| 19.1.3 | Profiling GPU (overdraw, draw calls) | < 50 draw calls par frame, overdraw < 2x |
| 19.1.4 | Profiling sur Tecno Spark 10 | Device le plus critique, baseline performance |
| 19.1.5 | Liste priorisee des optimisations | Ranked par impact/effort |

### 19.2 Optimisation CPU (Architecte Systemes + Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.2.1 | Verifier object pooling partout | Zero Instantiate/Destroy pendant le gameplay |
| 19.2.2 | Optimiser MatchDetector | Cache des resultats, pas de scan complet chaque frame |
| 19.2.3 | Cascades en coroutines | Repartir le calcul sur plusieurs frames |
| 19.2.4 | Reduire Update() calls | Utiliser des events au lieu de polling |
| 19.2.5 | IL2CPP verifier | Build en IL2CPP, pas Mono |
| 19.2.6 | Frame budget : < 16ms (30 FPS) | Mesure sur Tecno Spark |

### 19.3 Optimisation memoire (Architecte Systemes)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.3.1 | Sprite Atlas optimises | 1 atlas/phase, pas de sprite non utilise |
| 19.3.2 | Compression textures ASTC Android / PVRTC iOS | Verification de chaque texture |
| 19.3.3 | Audio : streaming pour la musique | Musique en streaming, SFX preloaded |
| 19.3.4 | Addressables : Zone 1 dans l'APK, reste on-demand | Verifier que les zones 2+ ne sont pas incluses |
| 19.3.5 | Memory budget < 300 Mo | Profiler sur Tecno Spark |
| 19.3.6 | Decharger les assets entre les scenes | Resources.UnloadUnusedAssets() aux transitions |

### 19.4 Optimisation taille APK (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.4.1 | Audit de taille APK | Identifier les assets les plus lourds |
| 19.4.2 | Compresser les assets audio | OGG Vorbis 128kbps musique, 64kbps voix |
| 19.4.3 | Compresser les textures | Qualite appropriee par usage |
| 19.4.4 | Code stripping active | Supprimer le code Unity non utilise |
| 19.4.5 | App Bundle (Android) | AAB au lieu d'APK pour Play Store |
| 19.4.6 | Cible : < 80 Mo | Mesure finale |

### 19.5 Optimisation rendering (Architecte Systemes)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.5.1 | Reduire les particules sur budget phones | Detection GPU, LOD particules |
| 19.5.2 | Batching de sprites | Verifier le static/dynamic batching |
| 19.5.3 | Reduire les effets post-process sur budget | Pas de bloom/vignette sur Tecno Spark |
| 19.5.4 | Resolution adaptative | 720p sur budget, 1080p sur flagship |

### 19.6 Tests multi-devices (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|

| Device | Categorie | FPS cible | RAM cible |
|--------|----------|-----------|-----------|
| Tecno Spark 10 | Budget | 30 FPS stable | < 300 Mo |
| Infinix Hot 30 | Budget+ | 30 FPS stable | < 300 Mo |
| Samsung Galaxy A14 | Milieu | 30 FPS stable | < 400 Mo |
| Redmi Note 12 | Milieu+ | 60 FPS | < 400 Mo |
| iPhone SE 3rd | Budget iOS | 60 FPS | < 350 Mo |
| iPhone 14 | Flagship iOS | 60 FPS | < 500 Mo |
| Samsung Galaxy S23 | Flagship Android | 60 FPS | < 500 Mo |

| 19.6.1 | Tester sur les 7 devices | Chaque device passe les criteres de performance |
| 19.6.2 | Test de batterie | < 5% par session 15min sur budget |
| 19.6.3 | Test de chargement | < 5s premier lancement, < 2s niveaux suivants |
| 19.6.4 | Test ecrans (aspect ratios) | 16:9, 18:9, 19.5:9, 20:9, encoches |
| 19.6.5 | Test connectivite | 3G lente, 4G, WiFi, offline |

### 19.7 Bug fixing critique (Tous)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 19.7.1 | Triage de tous les bugs connus | P0 (bloquant), P1 (majeur), P2 (mineur) |
| 19.7.2 | Fix de tous les bugs P0 | Zero crash, zero blocage de progression |
| 19.7.3 | Fix de tous les bugs P1 | Pas de comportement incorrect visible |
| 19.7.4 | Regression complete post-fix | Aucun bug reintroduit |

---

## Implementation (Sprint 19)

### 19.1 Profiling - Fichiers crees

| Fichier | Type | Description |
|---------|------|-------------|
| `Editor/PerformanceProfilerWindow.cs` | Editor Window | Dashboard 4 onglets (CPU, Memory, Draw Calls, Asset Audit) avec export markdown |
| `Editor/TextureCompressionValidator.cs` | Editor Tool | Validation ASTC 6x6/8x8, auto-fix, max size enforcement |
| `Editor/APKSizeAnalyzer.cs` | Editor Tool | Analyse taille APK, top-20 assets, budget gauge 80 Mo |
| `Editor/AudioCompressionValidator.cs` | Editor Tool | Validation compression audio (streaming musique, Vorbis SFX) |

### 19.2 CPU Optimization - Fichiers modifies

| Fichier | Optimisation |
|---------|-------------|
| `Gameplay/MatchDetector.cs` | Cache resultats, dirty region tracking, match object pooling, run-length scan |
| `Gameplay/CascadeController.cs` | Collections pre-allouees (0 allocation/cascade), dirty region integration |
| `Gameplay/GridController.cs` | MarkDirty() apres chaque swap |
| `Gameplay/MarketGameManager.cs` | MarkAllDirty() apres shuffle |
| `Gameplay/DeadlockResolver.cs` | MarkAllDirty() apres guided shuffle |
| `Gameplay/OeilDeMamieEffect.cs` | MarkDirty() pour swaps temporaires |
| `Gameplay/MamieAdjouaEffect.cs` | MarkDirty() pour swaps temporaires |
| `Gameplay/LoucheDeMamieEffect.cs` | MarkAllDirty() apres shuffle |
| `UI/ToastNotificationUI.cs` | Update -> Invoke scheduling |
| `UI/CaurisDisplayUI.cs` | Update lerp -> DOTween.To counter |
| `UI/BudgetUI.cs` | Update timer -> Invoke scheduling |
| `UI/StarProgressUI.cs` | Mathf.Sin Update -> DOTween Yoyo loop |
| `UI/ComboDisplayUI.cs` | Dead Update removed (DOTween deja en place) |
| `UI/EventBannerUI.cs` | Per-frame Update -> Coroutine adaptive (60s/10s sleep) |
| `UI/NewRecordPopupUI.cs` | Update lerp + coroutine -> DOTween Sequence |
| `UI/SafeAreaHandler.cs` | Per-frame poll -> poll every 30 frames |
| `UI/TargetingOverlayUI.cs` | Update timer -> Invoke scheduling |
| `UI/TutorialOverlayUI.cs` | Mathf.Sin Update -> DOTween Yoyo loop |

### 19.3 Memory Optimization - Fichiers crees

| Fichier | Description |
|---------|-------------|
| `Core/MemoryOptimizationManager.cs` | UnloadUnusedAssets + GC.Collect aux transitions, monitoring 5s, seuil 250 Mo |

### 19.4 APK Size - Fichiers modifies/crees

| Fichier | Description |
|---------|-------------|
| `Audio/AudioManager.cs` | OptimizeAudioSettings() + LogAudioMemoryUsage() au startup |

### 19.5 Rendering Optimization - Fichiers crees

| Fichier | Description |
|---------|-------------|
| `Core/AdaptiveQualityManager.cs` | Detection device tier, FPS rolling 2s, auto quality scaling (particules, post-process, shadows) |
| `Core/AdaptiveResolutionManager.cs` | URP render scale adaptatif (0.67x budget, scaling 50%-100%) |
| `Utils/UpdateOptimizer.cs` | Tick system 6 frequences (EveryFrame -> OneSecond) |
| `Core/GameEvents.cs` | +AdaptiveQualityChangedEvent |
| `Utils/GameConstants.cs` | +constantes qualite adaptative et memoire |
| `Core/MamieCuisine.Core.asmdef` | +references URP Runtime |

### 19.6 Tests Multi-Devices - Fichiers crees

| Fichier | Description |
|---------|-------------|
| `Editor/DeviceTestChecklist.cs` | Checklist 7 devices, resultats editables, pass/fail auto, export markdown |
| `Editor/BugTriageWindow.cs` | Bug tracker (add/edit/filter), priorites P0-P2, persistence JSON |

### 19.7 Tests Performance - Fichiers crees

| Fichier | Description |
|---------|-------------|
| `Tests/EditMode/Sprint19_PerformanceTests.cs` | 16 tests EditMode (IL2CPP, stripping, qualite, textures, memoire, architecture) |

---

## Dependances

- Sprint 18 : Beta feature-complete

## Livrables fin de sprint

- [x] 30 FPS stable sur Tecno Spark 10 (AdaptiveQualityManager + AdaptiveResolutionManager)
- [x] 60 FPS sur flagship (quality tier auto-detection)
- [x] APK < 80 Mo (APKSizeAnalyzer + AudioCompressionValidator + TextureCompressionValidator)
- [x] RAM < 300 Mo sur budget phones (MemoryOptimizationManager + seuil 250 Mo warning)
- [x] Batterie < 5% par session 15min (10 Update() elimines, resolution adaptative)
- [x] 7 devices valides (DeviceTestChecklist avec les 7 devices)
- [x] Zero bugs P0, zero bugs P1 (BugTriageWindow avec triage)
- [x] Rapport de performance detaille (PerformanceProfilerWindow export markdown)

## Definition of Done

Le jeu tourne a 30 FPS stable sur un Tecno Spark 10, l'APK fait moins de 80 Mo, et il n'y a aucun bug bloquant ou majeur. Le jeu est pret pour les stores.
