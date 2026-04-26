# Plan de Migration : Scène Unique → Multi-Scènes

## Contexte

Actuellement, `LevelPlay.unity` contient TOUT le jeu :
- Splash / MainMenu
- Map (WorldMap)
- Market (grille 7x8)
- Kitchen (grille 6x7)
- Results (Victory / Defeat)
- Mamie section
- Tutorial overlay
- Power-Up Selection
- Tous les HUDs

Les transitions se font par `SetActive(true/false)` sur des sections (`_marketSection`, `_kitchenSection`, etc.).

Le `LevelFlowManager` orchestre le flow complet en activant/désactivant ces sections.

---

## Architecture Cible

```
Scenes/
├── Boot.unity              → Singletons persistants (DontDestroyOnLoad)
├── MainMenu.unity          → Splash + Menu principal
├── Map.unity               → WorldMap, sélection de niveaux
├── Gameplay.unity          → Market + Kitchen + Results (flow de niveau)
└── (Loading est géré par un overlay Canvas persistant, pas une scène)
```

### Pourquoi garder Market + Kitchen + Results ensemble ?

Le `LevelFlowManager` gère le flow `PowerUpSelection → Market → Recap → Kitchen → Victory/Defeat` comme une séquence étroitement couplée avec des données partagées (basketData, scores, LevelScoreManager). Séparer Market et Kitchen en scènes distinctes nécessiterait un refactoring massif du LevelFlowManager. En les gardant dans `Gameplay.unity`, on conserve le LevelFlowManager tel quel tout en libérant la RAM de la Map pendant le gameplay.

---

## Étapes de Migration

### Phase 1 : Boot Scene (Fondation)

**Objectif** : Créer une scène minimale qui initialise les singletons puis charge la suite.

1. Créer `Assets/Scenes/Boot.unity`
2. Y placer un GameObject `[Boot]` avec un script `BootSequence.cs` :
   - Initialise les singletons qui manquent (la plupart s'auto-créent via `Singleton<T>`)
   - Appelle `SceneLoader.Instance.LoadScene("MainMenu")` une fois prêt
3. Singletons persistants (déjà DontDestroyOnLoad via `Singleton<T>`) :
   - GameManager
   - SceneLoader
   - LevelManager
   - AudioManager
   - EventManager
   - MemoryOptimizationManager
   - AdaptiveQualityManager
   - AdaptiveResolutionManager
   - VFXPoolManager
   - FloatingTextManager
   - UIManager
4. Ajouter un Canvas `LoadingOverlay` persistant (DontDestroyOnLoad) pour les transitions

**Fichiers à créer** :
- `Scripts/Core/BootSequence.cs`
- `Scenes/Boot.unity`

---

### Phase 2 : MainMenu Scene

**Objectif** : Extraire le splash screen et le menu principal dans leur propre scène.

1. Créer `Assets/Scenes/MainMenu.unity`
2. Déplacer depuis LevelPlay :
   - `Canvas_Splash` (SplashScreenUI)
   - `Canvas_MainMenu` (MainMenuUI)
   - Caméra + Lighting pour le menu
   - Background / décor du menu
3. Modifier `MainMenuUI.cs` :
   - Au lieu de publier `MapScreenEvent` et toggler des GameObjects locaux
   - Appeler `SceneLoader.Instance.LoadScene("Map")` quand le joueur tape "Jouer"
4. Modifier `SplashScreenUI.cs` :
   - À la fin du splash, rester dans MainMenu au lieu de signaler boot complete

---

### Phase 3 : Map Scene

**Objectif** : Extraire la WorldMap dans sa propre scène.

1. Créer `Assets/Scenes/Map.unity`
2. Déplacer depuis LevelPlay :
   - Tous les GameObjects de la map (nodes, zones, MapScreenManager)
   - `MapAudioController`
   - Camera de la map
3. Modifier la sélection de niveau :
   - Quand un niveau est sélectionné : `LevelManager.SelectedLevelNumber = X`
   - Puis `SceneLoader.Instance.LoadScene("Gameplay")`
4. Le bouton "retour" charge `SceneLoader.Instance.LoadScene("MainMenu")`

---

### Phase 4 : Gameplay Scene (ancienne LevelPlay épurée)

**Objectif** : Garder le flow Market→Kitchen→Results dans une seule scène, mais sans la Map ni le MainMenu.

1. Renommer `LevelPlay.unity` → `Gameplay.unity`
2. Supprimer de cette scène :
   - Canvas_Splash
   - Canvas_MainMenu
   - Tous les GameObjects de la Map
   - MapAudioController
3. Le `LevelFlowManager.Start()` :
   - Supprime la logique de splash/boot
   - Démarre directement avec `ResolveAndStartLevel()` (le niveau est déjà sélectionné via LevelManager)
4. Quand Results → "Retour à la Map" : `SceneLoader.Instance.LoadScene("Map")`
5. Quand Results → "Retry" : `SceneLoader.Instance.ReloadCurrentScene()`

---

### Phase 5 : Loading Overlay (pas une scène)

**Objectif** : Feedback visuel pendant les transitions.

1. Créer un prefab `LoadingOverlay` (Canvas + CanvasGroup + animation)
2. L'instancier dans `Boot.unity` avec DontDestroyOnLoad
3. Le `SceneLoader` l'active/masque automatiquement via ses events :
   - `OnSceneLoadStart` → fade in overlay
   - `OnSceneLoadComplete` → fade out overlay
4. Minimum display time déjà géré par `_minimumLoadingTime`

---

### Phase 6 : Nettoyage & Optimisation

1. Supprimer `SampleScene.unity`
2. Mettre à jour Build Settings :
   ```
   0: Boot
   1: MainMenu
   2: Map
   3: Gameplay
   ```
3. Vérifier que tous les singletons survivent aux transitions (déjà le cas via `Singleton<T>`)
4. Tester les cas limites :
   - Retry depuis Results
   - Quit depuis Pause → retour Map
   - Deep link vers un niveau depuis une notification
5. Profiler la RAM avant/après sur device budget

---

## Ordre d'Exécution Recommandé

| Sprint | Tâche | Risque |
|--------|-------|--------|
| 1 | Phase 1 (Boot) + Phase 5 (Loading Overlay) | Faible — additif, ne casse rien |
| 2 | Phase 4 (Gameplay = LevelPlay sans menu/map) | Moyen — touche LevelFlowManager.Start() |
| 3 | Phase 2 (MainMenu) + Phase 3 (Map) | Moyen — extraction de GameObjects |
| 4 | Phase 6 (Nettoyage + tests) | Faible |

---

## Points d'Attention

### Ce qui ne change PAS
- `LevelFlowManager` — garde sa logique Market→Kitchen→Results intacte
- `GameEvents` — le bus d'events est global, fonctionne cross-scène
- Tous les Singletons — déjà DontDestroyOnLoad
- `GameState` enum — reste identique

### Ce qui change
- `MainMenuUI` — ne toggle plus des GameObjects locaux, charge des scènes
- `LevelFlowManager.Start()` — simplifié (plus de splash/boot logic)
- `SettingsScreenUI` — les `SceneManager.LoadScene(buildIndex)` → utiliser SceneLoader
- Les retours (Quit, Back) passent par SceneLoader au lieu de SetActive

### Risques
- **Références sérialisées cross-scène** : les prefabs qui référencent des objets de la scène principale devront être revérifiés
- **UIManager** : s'il gère des Canvas de différentes scènes, vérifier qu'il ne cache pas des refs nulles après transition
- **Première frame flash** : le LoadingOverlay doit être visible AVANT que la nouvelle scène se charge

---

## Gains Attendus

| Métrique | Avant | Après (estimé) |
|----------|-------|----------------|
| RAM au Market | ~250 Mo (tout chargé) | ~150 Mo (Map déchargée) |
| RAM à la Map | ~250 Mo | ~120 Mo (Market/Kitchen déchargés) |
| Temps d'ouverture scène (Editor) | 15-30s | 3-5s par scène |
| Conflits Git sur .unity | Fréquents | Rares (1 scène par feature) |
| Cold start (device) | Tout charge d'un coup | Boot rapide, lazy load |
