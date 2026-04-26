# Scene Split Migration Plan: LevelPlay.unity -> Additive Scenes

**Status**: PLANNING  
**Target**: Mamie Cuisine (Unity 6 + URP, mobile, budget phones)  
**Current**: 1 monolithic scene (LevelPlay.unity, ~212K lines)  
**Goal**: 4-5 additive scenes with clean load/unload lifecycle  

---

## Table of Contents

1. [Current Architecture Analysis](#1-current-architecture-analysis)
2. [Target Architecture](#2-target-architecture)
3. [Cross-Scene Dependency Map](#3-cross-scene-dependency-map)
4. [Migration Phases](#4-migration-phases)
5. [Phase 0: Pre-Migration Safety Net](#phase-0-pre-migration-safety-net)
6. [Phase 1: Extract Boot Scene](#phase-1-extract-boot-scene)
7. [Phase 2: Extract Splash Scene](#phase-2-extract-splash-scene)
8. [Phase 3: Extract MainMenu Scene](#phase-3-extract-mainmenu-scene)
9. [Phase 4: Extract Results Scene](#phase-4-extract-results-scene)
10. [Phase 5: Refactor LevelFlowManager for Additive Loading](#phase-5-refactor-levelflowmanager)
11. [Phase 6: Cleanup and Optimization](#phase-6-cleanup-and-optimization)
12. [Risk Register](#7-risk-register)
13. [Performance Budget](#8-performance-budget)
14. [Testing Checklist](#9-testing-checklist)

---

## 1. Current Architecture Analysis

### Scene Layout (LevelPlay.unity)

Everything lives in one scene loaded at build index 0. The flow is:

```
Scene loads -> LevelFlowManager.Awake() hides sections
            -> LevelFlowManager.Start() shows splash
            -> SplashScreenUI plays 3-phase animation
            -> OnSplashComplete() calls GameManager.OnBootComplete()
            -> GameManager transitions Boot -> MainMenu
            -> Map visible, player selects level
            -> LevelFlowManager orchestrates Market -> Kitchen -> Results
            -> Retry: calls RetryLevel() (no scene reload)
            -> Quit: returns to Map via ChangeState(MainMenu)
```

### Singleton Managers (DontDestroyOnLoad)

These survive scene reloads and are auto-created if missing:
- `GameManager` (Singleton<T>) -- state machine, init order 1
- `SceneLoader` (Singleton<T>) -- async scene loading, init order 2
- `LevelManager` (Singleton<T>) -- level configs, progression, init order 2
- `UIManager` -- custom singleton (not Singleton<T>), manages canvas layers
- `AudioManager` (assumed DontDestroyOnLoad)

### Critical SerializeField References in LevelFlowManager

LevelFlowManager holds **17+ SerializeField references** to GameObjects in the scene:

```csharp
// Direct references that CANNOT survive scene splits:
[SerializeField] private GameObject _splashScreenObject;      // Canvas_Splash
[SerializeField] private GameObject _marketSection;            // Market root
[SerializeField] private GameObject _kitchenSection;           // Kitchen root
[SerializeField] private GameObject _mamieSection;             // Mamie root
[SerializeField] private GameObject _resultsSection;           // Results root
[SerializeField] private GameObject _victoryScreen;            // VictoryScreen child
[SerializeField] private GameObject _defeatScreen;             // DefeatScreen child
[SerializeField] private MarketGameManager _marketManager;     // Market manager
[SerializeField] private KitchenGameManager _kitchenManager;   // Kitchen manager
[SerializeField] private MamieChallengeManager _mamieManager;  // Mamie challenge
[SerializeField] private TutorialManager _tutorialManager;     // Tutorial
[SerializeField] private GameObject _tutorialOverlay;           // Tutorial overlay
[SerializeField] private GameObject _powerUpSelectionSection;   // PowerUp UI
[SerializeField] private GameObject _noLivesPopup;              // Popup
[SerializeField] private GameObject _creditMamiePopup;          // Popup
[SerializeField] private GameObject _insufficientCaurisPopup;   // Popup
[SerializeField] private VoiceManager _voiceManager;            // Voice
[SerializeField] private GameObject _mamieHostessUIObject;      // Hostess UI
```

**This is the core problem.** SerializeField references cannot point across scenes. Each of these must be resolved dynamically after additive scene load.

### Current Retry/Reload Flow

```csharp
// LevelFlowManager.RetryLevel() -- in-scene reset, no scene reload:
UnsubscribeAll();
SetSectionActive(false) for all sections;
_marketManager.ResetMarket();
StartLevel();

// LevelFlowManager.ReloadScene() -- full scene reload:
SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
```

RetryLevel() works by toggling GameObjects on/off within the same scene. This is efficient and must be preserved.

---

## 2. Target Architecture

### Scene Layout

| # | Scene Name | Build Index | Content | Lifecycle |
|---|-----------|-------------|---------|-----------|
| 0 | **Boot** | 0 | Empty scene + [Initializer] GO that creates singletons | Loaded once, never unloaded. Active scene for lighting. |
| 1 | **Splash** | 1 | Canvas_Splash + SplashScreenUI | Additive at boot, unloaded after completion |
| 2 | **MainMenu** | 2 | CoteIvoireMap_Canvas, MainMenu_Canvas, Canvas_Gallery, Canvas_RecipeBook, Settings_Canvas, Canvas_Hostess | Additive after splash, unloaded during gameplay |
| 3 | **Level** | 3 | Market + Kitchen + Mamie + HUDs + Tutorial + Transitions + PowerUp Selection + Popups (NoLives, CreditMamie, InsufficientCauris) | Additive when level selected, unloaded on return to map |
| 4 | **Results** | 4 | VictoryScreen, DefeatScreen, RecapScreen | Additive after level end, unloaded on continue/retry |

### Why NOT split Market and Kitchen into separate scenes

Market and Kitchen share too much state through LevelFlowManager:
- `_basketData` dictionary passes from Market to Kitchen
- `_equippedPowerUps` array spans both stages
- `_levelScoreManager` accumulates across stages
- `_kitchenManager`/`_marketManager` are configured before activation
- RetryLevel() and OnRetryKitchen() toggle sections on/off instantly

Splitting them would require serializing basket data, power-up state, and score across scenes with no benefit. Keeping them in one "Level" scene preserves the current efficient toggle-based flow.

### Scene Loading Flow

```
[Boot loads at startup]
  |
  v
Boot.AppInitializer creates singletons (GameManager, SceneLoader, LevelManager, AudioManager)
  |
  v
SceneLoader.LoadSceneAdditive("Splash")
  |
  v
SplashScreenUI plays -> OnComplete fires event
  |
  v
SceneLoader.UnloadScene("Splash")
SceneLoader.LoadSceneAdditive("MainMenu")
  |
  v
Player on map -> selects level
  |
  v
SceneLoader.UnloadScene("MainMenu")      // free map memory
SceneLoader.LoadSceneAdditive("Level")    // load gameplay
  |
  v
LevelFlowManager.Start() -> detects level config -> StartLevel()
  Market -> Kitchen -> EnterVictory/EnterDefeat
  |
  v
SceneLoader.LoadSceneAdditive("Results")  // overlay on top
  |
  v
[Continue] -> UnloadScene("Results") + UnloadScene("Level") + LoadSceneAdditive("MainMenu")
[Retry]    -> UnloadScene("Results") + LevelFlowManager.RetryLevel() (no scene reload)
[RetryKitchen] -> UnloadScene("Results") + LevelFlowManager.OnRetryKitchen()
```

---

## 3. Cross-Scene Dependency Map

### References that must become event-driven or runtime-resolved

| From | To | Current Mechanism | New Mechanism |
|------|----|-------------------|---------------|
| SplashScreenUI | LevelFlowManager | SendMessage("OnSplashComplete") on _callbackTarget | GameEvents: `SplashCompletedEvent` |
| LevelFlowManager | Canvas_Splash | SerializeField _splashScreenObject | Removed: splash is a separate scene |
| LevelFlowManager | MarketSection, KitchenSection, etc. | SerializeField | Same scene (Level), no change needed |
| LevelFlowManager | VictoryScreen, DefeatScreen | SerializeField | **Option A**: Keep in Level scene. **Option B**: Load Results additive, find via tag/name. Recommend Option A for simplicity. |
| UIManager | Canvas layers | SerializeField | Runtime FindObjectByType after scene load, or self-registration pattern |
| CoteIvoireMapUI | LevelFlowManager | GameEvents.MapLevelSelectedEvent | No change (already event-driven) |
| VictoryScreenUI | LevelFlowManager | SendMessage("OnVictoryContinue") | GameEvents: `ResultsContinueEvent` or keep SendMessage if same scene |

### References that are safe (already decoupled)

- GameManager <-> all systems: via `GameEvents.GameStateChangedEvent` (safe)
- LevelFlowManager <-> GameManager: via `GameManager.Instance` singleton (safe)
- LevelFlowManager <-> LevelManager: via `LevelManager.Instance` singleton (safe)
- All UI <-> gameplay: via GameEvents event bus (safe)

---

## 4. Migration Phases Summary

Each phase is independently testable. The game must work correctly after each phase before proceeding.

| Phase | Description | Risk | Effort |
|-------|-------------|------|--------|
| 0 | Safety net: backup, version tag, test harness | None | 1 day |
| 1 | Extract Boot scene (singletons only) | Low | 2 days |
| 2 | Extract Splash scene | Low | 1 day |
| 3 | Extract MainMenu scene | **Medium** | 3-4 days |
| 4 | Extract Results scene (optional, can defer) | Low-Medium | 2 days |
| 5 | Refactor LevelFlowManager for additive loading | **Medium** | 3-4 days |
| 6 | Cleanup, memory profiling, build verification | Low | 2 days |

**Total estimate: 12-15 working days**

---

## Phase 0: Pre-Migration Safety Net

### Steps

1. **Git tag the current working state**
   ```bash
   git tag pre-scene-split-v1
   ```

2. **Create a new branch**
   ```bash
   git checkout -b feature/scene-split
   ```

3. **Document the current Build Settings**
   - Screenshot or note: Build index 0 = LevelPlay, 1 = KitchenPrototype, 2 = MarketPrototype
   - KitchenPrototype and MarketPrototype are UNUSED and can be removed from build settings

4. **Verify the current game works end-to-end**
   - Launch -> Splash -> Map -> Select level -> Market -> Kitchen -> Victory -> Continue -> Map
   - Launch -> Level -> Market -> Kitchen -> Defeat -> Retry Kitchen
   - Launch -> Level -> Market -> Kitchen -> Defeat -> Retry Market
   - Launch -> Level -> Pause -> Quit to map
   - Cold start with no save data

5. **Create a test level shortcut** (optional but recommended)
   - Editor menu item that loads level 1 directly, bypassing splash and map
   - Useful for rapid iteration during migration

### Deliverable
- Git tag `pre-scene-split-v1` on working commit
- Feature branch `feature/scene-split`
- Manual test pass documented

---

## Phase 1: Extract Boot Scene

**Goal**: Create a minimal Boot scene that initializes singletons, then loads the rest additively.

### What goes in Boot scene

- Empty scene with a single root GameObject: `[AppInitializer]`
- `AppInitializer.cs` component that:
  1. Ensures all singletons exist (GameManager, SceneLoader, LevelManager, AudioManager, UIManager)
  2. Loads the next scene additively (Splash or MainMenu depending on first launch)

### New file: `AppInitializer.cs`

Location: `Assets/_Project/Scripts/Core/AppInitializer.cs`

```csharp
namespace MamieCuisine.Core
{
    /// <summary>
    /// Boot scene entry point. Ensures all singletons are initialized in the correct order,
    /// then loads the Splash scene (first launch) or MainMenu scene (returning player).
    ///
    /// This is the ONLY MonoBehaviour in the Boot scene.
    /// All other content is loaded additively.
    /// </summary>
    public class AppInitializer : MonoBehaviour
    {
        [SerializeField] private bool _skipSplash;  // Editor convenience

        private void Start()
        {
            // Touch singletons to force creation in order
            _ = GameManager.Instance;     // Order 1
            _ = SceneLoader.Instance;     // Order 2
            _ = LevelManager.Instance;    // Order 2

            // Load splash or main menu
            if (_skipSplash || HasSeenSplashThisSession())
            {
                SceneLoader.Instance.LoadSceneAdditive("MainMenu", OnMainMenuLoaded);
            }
            else
            {
                SceneLoader.Instance.LoadSceneAdditive("Splash");
            }
        }
    }
}
```

### Scene creation steps

1. In Unity Editor: File > New Scene > Empty
2. Save as `Assets/Scenes/Boot.unity`
3. Create empty GameObject named `[AppInitializer]`
4. Add `AppInitializer` component
5. **Move singleton prefabs from LevelPlay to Boot**:
   - `[GameManager]` GameObject
   - `[SceneLoader]` GameObject
   - `[LevelManager]` GameObject (with `_allLevels` array reference preserved)
   - `[AudioManager]` GameObject
   - `[UIManager]` GameObject (this one needs special handling, see below)
6. Update Build Settings:
   - Index 0: Boot (replaces LevelPlay)
   - Index 1: LevelPlay (temporary, until fully split)
   - Remove KitchenPrototype, MarketPrototype, SampleScene

### UIManager special handling

UIManager currently holds SerializeField references to 5 Canvas objects in the scene. After the split, those canvases will be in different scenes. Two options:

**Option A (recommended)**: UIManager uses a self-registration pattern.
- Each Canvas has a small `CanvasLayerRegistrar` component that calls `UIManager.Instance.RegisterCanvas(layer, this)` in OnEnable
- UIManager no longer needs SerializeField references to canvases
- Canvases register/unregister as their scenes load/unload

**Option B**: UIManager stays in the Level/MainMenu scene (not DontDestroyOnLoad)
- Simpler but loses the singleton benefit
- Would need to be recreated on each scene load

### Code changes in Phase 1

**GameManager.cs** -- No changes needed (already a proper Singleton<T>)

**SceneLoader.cs** -- Add queue support for sequential loads:

```csharp
// New: allow loading while another load is in progress by queuing
private Queue<(string sceneName, LoadSceneMode mode, Action onComplete)> _loadQueue = new();
```

This prevents the "Cannot load: another scene is already loading" warning when Boot needs to load Splash and then immediately MainMenu.

**LevelFlowManager.cs** -- Phase 1 change: Remove singleton initialization responsibility.
- Remove `EnsureEventSystemInputModule()` from Awake (move to Boot's AppInitializer)
- Remove splash screen logic from Start() (splash is now a separate scene)
- Start() now only handles level flow (detect pre-selected level or wait for events)

### LevelPlay.unity changes

- Remove `[GameManager]`, `[SceneLoader]`, `[LevelManager]`, `[AudioManager]` GameObjects (they are now in Boot)
- Remove `Canvas_Splash` GameObject (it will go to Splash scene in Phase 2)
- Keep everything else for now

### Testing Phase 1

1. Boot scene loads -> singletons created -> LevelPlay loaded additively
2. All existing flows work identically
3. Check no duplicate singletons (watch for "[Singleton] Duplicate detected" warnings)
4. Profile: memory should be nearly identical (Boot scene is tiny)

---

## Phase 2: Extract Splash Scene

**Goal**: Canvas_Splash becomes its own scene, loaded/unloaded additively from Boot.

### What goes in Splash scene

- `Canvas_Splash` root GameObject with all children (PhaseStudio, PhaseTitle, PhaseContinue)
- `SplashScreenUI` component stays on Canvas_Splash
- A small `SplashSceneBridge.cs` that connects SplashScreenUI to the Boot flow

### New file: `SplashSceneBridge.cs`

Location: `Assets/_Project/Scripts/Core/SplashSceneBridge.cs`

```csharp
namespace MamieCuisine.Core
{
    /// <summary>
    /// Placed on the root of the Splash scene. On Awake, wires SplashScreenUI's
    /// completion callback to publish a GameEvent, then triggers Show().
    ///
    /// Replaces the LevelFlowManager.OnSplashComplete() coupling.
    /// </summary>
    public class SplashSceneBridge : MonoBehaviour
    {
        private void Start()
        {
            var splashUI = GetComponentInChildren<SplashScreenUI>();
            if (splashUI != null)
            {
                splashUI.Show(OnSplashComplete);
            }
        }

        private void OnSplashComplete()
        {
            // Publish event so AppInitializer can unload Splash and load MainMenu
            GameEvents.Publish(new GameEvents.SplashCompletedEvent());
        }
    }
}
```

### New event in GameEvents.cs

```csharp
#region Boot Events

/// <summary>
/// Fired when the splash screen animation finishes (user tapped or auto-timeout).
/// Published by: SplashSceneBridge
/// Consumed by: AppInitializer (unloads Splash scene, loads MainMenu scene)
/// </summary>
public struct SplashCompletedEvent { }

#endregion
```

### SplashScreenUI.cs changes

- Remove `_callbackTarget` and `_callbackMessage` SerializeFields (no longer needed)
- Keep the `Show(Action onComplete)` API (SplashSceneBridge passes its callback)
- OR: Keep SendMessage as fallback, but SplashSceneBridge is cleaner

### AppInitializer.cs changes

```csharp
private void OnEnable()
{
    GameEvents.Subscribe<GameEvents.SplashCompletedEvent>(OnSplashDone);
}

private void OnSplashDone(GameEvents.SplashCompletedEvent evt)
{
    SceneLoader.Instance.UnloadScene("Splash", () =>
    {
        SceneLoader.Instance.LoadSceneAdditive("MainMenu", () =>
        {
            GameManager.Instance.OnBootComplete();
        });
    });
}
```

### Scene creation steps

1. In Unity Editor: create new empty scene, save as `Assets/Scenes/Splash.unity`
2. Move `Canvas_Splash` from LevelPlay to Splash scene (copy, then delete from LevelPlay)
3. Add `SplashSceneBridge` to the scene root
4. Wire SplashScreenUI references (all internal to Canvas_Splash, no cross-scene refs)
5. Add to Build Settings at index 1

### LevelFlowManager.cs changes

- Remove `_splashScreenObject` SerializeField
- Remove splash-related code from `Start()`:
  ```csharp
  // REMOVE: Auto-find Canvas_Splash, Show splash, OnSplashComplete
  ```
- `Start()` now only checks if a level is pre-selected and starts it

### Testing Phase 2

1. Boot -> Splash appears with all 3 phases -> fades out -> Map appears
2. No flash of map content behind splash (masterCG.alpha = 1 from Awake covers it)
3. Memory: Splash assets freed after unload (check with Memory Profiler)
4. Skip splash in Editor with `_skipSplash` flag on AppInitializer

---

## Phase 3: Extract MainMenu Scene

**Goal**: Map, gallery, recipe book, settings, hostess screens become their own scene.

### What goes in MainMenu scene

- `CoteIvoireMap_Canvas` (map with level nodes, zone scroll)
- `MainMenu_Canvas` (if separate from map)
- `Canvas_Gallery` (Mamie gallery)
- `Canvas_RecipeBook` / `CahierRecettes_Canvas`
- `Settings_Canvas`
- `Canvas_Hostess` (pre-market/pre-kitchen Mamie screens)
- `LoadingScreen` (transition overlay between map and level)
- Any MainMenu-specific EventSystem configuration

### Key challenge: Map <-> Level transition

Currently, when a player selects a level on the map:
1. `CoteIvoireMapUI` publishes `MapLevelSelectedEvent`
2. `LevelFlowManager.OnGameStateChanged` detects `Loading` state
3. LevelFlowManager calls `ResolveAndStartLevel()` within the same scene

After the split:
1. `CoteIvoireMapUI` publishes `MapLevelSelectedEvent` (unchanged)
2. A new `MapToLevelBridge` (in MainMenu scene or on a singleton) handles the event
3. Bridge calls `SceneLoader.UnloadScene("MainMenu")` then `LoadSceneAdditive("Level")`
4. When Level scene loads, LevelFlowManager.Start() picks up the pre-selected level

### New file: `SceneFlowController.cs`

Location: `Assets/_Project/Scripts/Core/SceneFlowController.cs`

This replaces the scene-management responsibilities currently split between LevelFlowManager and various UI scripts. It lives on a DontDestroyOnLoad object in the Boot scene.

```csharp
namespace MamieCuisine.Core
{
    /// <summary>
    /// Orchestrates additive scene loading/unloading in response to game state changes.
    /// Bridges the gap between GameManager state transitions and SceneLoader operations.
    ///
    /// Responsibilities:
    /// - Load MainMenu scene after splash
    /// - Unload MainMenu and load Level scene when a level is selected
    /// - Load Results scene after level completion
    /// - Unload Level/Results and reload MainMenu on return to map
    ///
    /// Lives in the Boot scene (DontDestroyOnLoad).
    /// </summary>
    public class SceneFlowController : MonoBehaviour
    {
        private const string SCENE_SPLASH   = "Splash";
        private const string SCENE_MAINMENU = "MainMenu";
        private const string SCENE_LEVEL    = "Level";
        private const string SCENE_RESULTS  = "Results";

        private bool _mainMenuLoaded;
        private bool _levelLoaded;
        private bool _resultsLoaded;
    }
}
```

### UIManager migration

UIManager currently references canvases via SerializeField. After the split, canvases exist in different scenes. The solution:

**Create `CanvasLayerRegistrar.cs`**:

```csharp
namespace MamieCuisine.UI
{
    /// <summary>
    /// Attach to any Canvas that should be managed by UIManager.
    /// Self-registers on enable, self-unregisters on disable.
    /// Replaces the SerializeField wiring in UIManager.
    /// </summary>
    public class CanvasLayerRegistrar : MonoBehaviour
    {
        [SerializeField] private UIManager.CanvasLayer _layer;

        private void OnEnable()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.RegisterCanvas(_layer, GetComponent<Canvas>());
        }

        private void OnDisable()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.UnregisterCanvas(_layer);
        }
    }
}
```

**UIManager.cs changes**:
- Add `RegisterCanvas(CanvasLayer, Canvas)` and `UnregisterCanvas(CanvasLayer)` public methods
- Make SerializeField canvas references optional (fallback if registrar not used)
- Handle canvases appearing/disappearing as scenes load/unload

### LevelFlowManager.cs changes for Phase 3

- Remove `OnSplashComplete()` method entirely (handled by SplashSceneBridge now)
- Remove map-activation code from `OnSplashComplete()` (map is in MainMenu scene)
- `OnVictoryContinue()` and `OnReturnToMap()` now publish a `ReturnToMapRequestedEvent` instead of directly calling `GameManager.ChangeState(MainMenu)`
- `SceneFlowController` handles the actual scene swap

### New events in GameEvents.cs

```csharp
#region Scene Flow Events

/// <summary>
/// Fired when gameplay finishes and the player should return to the map.
/// Published by: LevelFlowManager (via VictoryContinue or ReturnToMap)
/// Consumed by: SceneFlowController (unloads Level, loads MainMenu)
/// </summary>
public struct ReturnToMapRequestedEvent { }

/// <summary>
/// Fired when the Level scene is fully loaded and ready for gameplay.
/// Published by: SceneFlowController (after Level scene additive load)
/// Consumed by: LevelFlowManager (begins level flow)
/// </summary>
public struct LevelSceneReadyEvent
{
    public int LevelNumber;
}

#endregion
```

### Canvas_Hostess decision

`Canvas_Hostess` (the Mamie hostess screen shown pre-market and pre-kitchen) is referenced by LevelFlowManager via `_mamieHostessUIObject`. Two options:

**Option A (recommended)**: Keep Canvas_Hostess in the Level scene.
- Pre-market and pre-kitchen hostess screens are part of the level flow
- LevelFlowManager's SerializeField reference stays valid
- No additional cross-scene complexity

**Option B**: Put in MainMenu scene.
- Would require dynamic lookup or event-driven display
- Adds complexity for no benefit

**Decision: Option A.** Canvas_Hostess stays with Level scene.

### Scene creation steps

1. Create new scene: `Assets/Scenes/MainMenu.unity`
2. Move from LevelPlay to MainMenu:
   - `CoteIvoireMap_Canvas` (with all zone nodes, scroll content, buttons)
   - `MainMenu_Canvas`
   - `Canvas_Gallery`
   - `Canvas_RecipeBook`
   - `Settings_Canvas`
   - `FlyAnimation_Canvas` (map-level flying icons)
   - `LoadingScreen` (loading transition overlay)
   - Any Camera specific to map rendering (if separate from gameplay camera)
3. Add `CanvasLayerRegistrar` to each Canvas that UIManager should manage
4. Update Build Settings: index 2 = MainMenu
5. Test that map works independently

### Testing Phase 3

1. Boot -> Splash -> MainMenu loads -> map visible with all zones and level nodes
2. Select a level -> MainMenu unloads -> Level loads -> Market starts
3. Complete level -> Results -> Continue -> Level unloads -> MainMenu reloads -> map visible
4. **Critical**: Map node states (stars, unlocked) persist correctly across load/unload
5. Gallery, RecipeBook, Settings all accessible from map
6. Memory: MainMenu assets freed when Level scene is active (check profiler)
7. No duplicate EventSystems (only one in Boot scene or handled by LevelFlowManager's EnsureEventSystemInputModule)

---

## Phase 4: Extract Results Scene

**Goal**: Victory/Defeat screens become their own additive scene, loaded on top of the Level scene.

### Rationale for separate Results scene

- Results screens are heavy (star animations, score counters, Mamie portrait, reward animations)
- They are only needed for ~5-10 seconds per level attempt
- Loading them additively means their assets are only in memory when needed
- The Level scene's grid and gameplay objects can start cleanup while results show

### What goes in Results scene

- `VictoryScreen` (VictoryScreenUI component, star animation, score display)
- `DefeatScreen` (DefeatScreenUI component, retry buttons)
- Results-specific Canvas with high sort order (110, as currently set by EnsureResultsCanvasOnTop)
- `RecapScreen` (if it exists as a separate screen)

### Key challenge: Data passing to Results

Currently, LevelFlowManager calls:
```csharp
_victoryScreen.BroadcastMessage("ShowVictory", data, SendMessageOptions.DontRequireReceiver);
_defeatScreen.BroadcastMessage("ShowDefeat", data, SendMessageOptions.DontRequireReceiver);
```

After the split, LevelFlowManager cannot hold SerializeField references to objects in the Results scene.

**Solution**: Use GameEvents to pass result data.

### New events in GameEvents.cs

```csharp
#region Results Events

/// <summary>
/// Fired when the victory screen should be shown with result data.
/// Published by: LevelFlowManager (after kitchen success)
/// Consumed by: VictoryScreenUI (in Results scene)
/// </summary>
public struct ShowVictoryEvent
{
    public int Score;
    public int Stars;
    public int CaurisEarned;
    public string DishName;
    public int LevelNumber;
    public string LegendaryIngredient;
    public int KitchenScore;
    public int KitchenStars;
    public float KitchenAvgFire;
    public int KitchenCascadeX3;
    public string MilestoneUnlockName;
    public string BonusPowerUpName;
}

/// <summary>
/// Fired when the defeat screen should be shown with result data.
/// Published by: LevelFlowManager (after kitchen failure)
/// Consumed by: DefeatScreenUI (in Results scene)
/// </summary>
public struct ShowDefeatEvent
{
    public int Reason;  // KitchenEndReason as int for cross-assembly safety
    public string DishName;
    public int Score;
    public string StageName;
}

/// <summary>
/// Fired when the player taps Continue on the victory screen.
/// Published by: VictoryScreenUI
/// Consumed by: SceneFlowController (triggers Level unload + MainMenu load)
/// </summary>
public struct VictoryScreenContinueEvent { }

/// <summary>
/// Fired when the player taps Retry Kitchen on the defeat screen.
/// Published by: DefeatScreenUI
/// Consumed by: LevelFlowManager (restarts kitchen), SceneFlowController (unloads Results)
/// </summary>
public struct DefeatRetryKitchenEvent { }

/// <summary>
/// Fired when the player taps Retry Market on the defeat screen.
/// Published by: DefeatScreenUI
/// Consumed by: LevelFlowManager (restarts from market), SceneFlowController (unloads Results)
/// </summary>
public struct DefeatRetryMarketEvent { }

/// <summary>
/// Fired when the player taps Return to Map on the defeat screen.
/// Published by: DefeatScreenUI
/// Consumed by: SceneFlowController (unloads Results + Level, loads MainMenu)
/// </summary>
public struct DefeatReturnToMapEvent { }

#endregion
```

### LevelFlowManager.cs changes for Phase 4

Replace direct SerializeField + BroadcastMessage with events:

```csharp
// BEFORE:
SetSectionActive(_resultsSection, true);
SetSectionActive(_victoryScreen, true);
_victoryScreen.BroadcastMessage("ShowVictory", data, SendMessageOptions.DontRequireReceiver);

// AFTER:
// Request Results scene load, then publish event
SceneFlowController.Instance.LoadResults(() =>
{
    GameEvents.Publish(new GameEvents.ShowVictoryEvent { /* fields */ });
});
```

Remove `_resultsSection`, `_victoryScreen`, `_defeatScreen` SerializeFields.
Remove `EnsureResultsCanvasOnTop()` (Results scene has its own Canvas with sort order 110).
Remove `ResetResultsCanvasSortOrder()`.

### VictoryScreenUI.cs and DefeatScreenUI.cs changes

```csharp
// Subscribe to events instead of receiving SendMessage
private void OnEnable()
{
    GameEvents.Subscribe<GameEvents.ShowVictoryEvent>(OnShowVictory);
}

private void OnShowVictory(GameEvents.ShowVictoryEvent evt)
{
    // Populate UI with evt data (same logic as current ShowVictory(VictoryData))
}

// Button callbacks publish events instead of calling LevelFlowManager directly
public void OnContinueButtonClicked()
{
    GameEvents.Publish(new GameEvents.VictoryScreenContinueEvent());
}
```

### Alternative: Keep Results in Level scene (simpler)

If the memory savings from extracting Results are not meaningful (the screens are just UI with a few images), this phase can be **deferred or skipped entirely**. The VictoryScreen and DefeatScreen can remain in the Level scene with their current SerializeField wiring.

**Recommendation**: Defer Phase 4 unless memory profiling shows Results assets are significant (> 10-15 MB). The current toggle-based approach in LevelFlowManager is simpler and has no cross-scene issues.

---

## Phase 5: Refactor LevelFlowManager for Additive Loading

**Goal**: LevelFlowManager works correctly when the Level scene is loaded/unloaded additively.

### Key changes

#### 1. Remove splash and map responsibilities

LevelFlowManager should ONLY manage the Market -> Kitchen -> Results flow within the Level scene. It should NOT:
- Show/hide splash screens (now in Splash scene)
- Activate map canvases (now in MainMenu scene)
- Manage boot sequence

#### 2. Start() simplification

```csharp
private void Start()
{
    EnsureHudCanvasesActive();

    // Level was pre-selected by LevelManager before this scene loaded
    if (LevelManager.HasInstance && LevelManager.SelectedLevelNumber > 0)
    {
        GameManager.Instance.ChangeState(GameState.Loading);
        ResolveAndStartLevel();
    }
    else
    {
        Debug.LogError("[LevelFlowManager] Level scene loaded but no level selected!");
    }
}
```

#### 3. Retry flow preservation

The current RetryLevel() and OnRetryKitchen() work by toggling sections on/off within the same scene. This must continue to work since Market + Kitchen are still in the same Level scene.

```csharp
// RetryLevel() -- NO CHANGES NEEDED (stays in-scene)
public void RetryLevel()
{
    UnsubscribeAll();
    SetSectionActive(false) for all;
    _marketManager.ResetMarket();
    _currentFlowState = FlowState.Idle;
    StartLevel();
}

// OnRetryKitchen() -- NO CHANGES NEEDED (stays in-scene)
public void OnRetryKitchen()
{
    SetSectionActive(_resultsSection, false);  // or unload Results scene
    StartKitchenPhase();
}
```

#### 4. Return to map flow

```csharp
// BEFORE:
public void OnReturnToMap()
{
    SetSectionActive(_resultsSection, false);
    UnsubscribeAll();
    _currentFlowState = FlowState.Idle;
    GameManager.Instance.ChangeState(GameState.MainMenu);
}

// AFTER:
public void OnReturnToMap()
{
    UnsubscribeAll();
    _currentFlowState = FlowState.Idle;
    GameEvents.Publish(new GameEvents.ReturnToMapRequestedEvent());
    // SceneFlowController handles: unload Level + load MainMenu
}
```

#### 5. Remove ReloadScene()

```csharp
// BEFORE:
private void ReloadScene()
{
    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
}

// AFTER: This method is no longer needed.
// RetryLevel() handles in-scene reset.
// Return to map is handled by SceneFlowController.
// If a full reset is ever needed, SceneFlowController can unload+reload the Level scene.
```

#### 6. OnNoLivesReturn flow

```csharp
// BEFORE:
private void OnNoLivesReturn()
{
    if (_noLivesPopup != null) _noLivesPopup.SetActive(false);
    ReloadScene();  // Full scene reload
}

// AFTER:
private void OnNoLivesReturn()
{
    if (_noLivesPopup != null) _noLivesPopup.SetActive(false);
    GameEvents.Publish(new GameEvents.ReturnToMapRequestedEvent());
}
```

### EventSystem handling

Currently, LevelFlowManager.Awake() calls `EnsureEventSystemInputModule()` which creates an EventSystem if missing.

After the split:
- The EventSystem lives in the Boot scene (DontDestroyOnLoad)
- Each additive scene must NOT have its own EventSystem (duplicates cause input bugs)
- Remove EventSystem from MainMenu and Level scenes
- `EnsureEventSystemInputModule()` moves to `AppInitializer.Start()`

### Camera handling

If the game uses a single Camera:
- Camera stays in Boot scene (DontDestroyOnLoad)
- All UI Canvases use Screen Space - Overlay (no camera reference needed)
- OR Canvases use Screen Space - Camera and find the camera at runtime

If there are scene-specific cameras (e.g., map camera vs gameplay camera):
- Each scene has its own Camera
- Enable/disable via gameObject.SetActive based on which scene is active
- Set proper depth ordering

### Testing Phase 5

1. Full flow: Boot -> Splash -> Map -> Level Select -> Market -> Kitchen -> Victory -> Map
2. Retry from defeat (kitchen only): stays in Level scene, no reload
3. Retry from defeat (full level): stays in Level scene, resets market
4. Quit from pause: Level unloads, MainMenu loads
5. No lives: returns to map cleanly
6. Play 3 levels in sequence without restarting the app
7. Memory stable after multiple level load/unload cycles (no leaks)

---

## Phase 6: Cleanup and Optimization

### 1. Remove unused scenes from build

- Remove `KitchenPrototype` (build index 1, unused)
- Remove `MarketPrototype` (build index 2, unused)
- Remove `SampleScene` (build index 3, disabled, unused)

### 2. Final build settings

| Index | Scene | Purpose |
|-------|-------|---------|
| 0 | Boot | Singletons + AppInitializer |
| 1 | Splash | Splash screen (loaded/unloaded) |
| 2 | MainMenu | Map + menus (loaded/unloaded) |
| 3 | Level | Market + Kitchen + HUDs (loaded/unloaded) |
| 4 | Results | Victory/Defeat (optional, loaded/unloaded) |

### 3. Memory profiling

Run on a budget device (Tecno Spark 10 or equivalent):

| Checkpoint | Expected RAM | Action if exceeded |
|-----------|-------------|-------------------|
| Boot only | < 50 MB | Baseline |
| Boot + MainMenu | < 120 MB | Check map texture sizes |
| Boot + Level | < 200 MB | Check grid tile pool size |
| Boot + Level + Results | < 230 MB | Check result screen assets |
| After Level unload, back to MainMenu | < 130 MB | If higher, assets not unloading (check Resources.UnloadUnusedAssets) |

### 4. Asset bundle considerations (future)

For even better memory management, the Level scene could be split into:
- Level_Core (grids, managers, HUD)
- Level_VFX (particle systems, loaded on demand)
- Level_Audio (music clips, streamed)

This is NOT in scope for this migration but is a natural next step.

### 5. Light probe / lighting

Each additive scene inherits lighting from the active scene. Ensure:
- Boot scene has the correct ambient light and URP settings
- Additive scenes do not bake their own lightmaps (UI-only scenes do not need them)
- Set `Auto Generate` off for all additive scenes

### 6. `Resources.UnloadUnusedAssets()` calls

SceneLoader already calls `Resources.UnloadUnusedAssets()` after unloading a scene (line 230). Verify this runs after every scene unload to prevent memory accumulation on budget devices.

---

## 7. Risk Register

| Risk | Impact | Likelihood | Mitigation |
|------|--------|------------|------------|
| **Duplicate singletons** on scene reload | Broken state, double events | Medium | Singleton<T>.Awake() already handles this (destroys duplicate). Verify with debug logs. |
| **SerializeField references break** after moving GameObjects | NullReferenceException, broken UI | High | Phase-by-phase migration with testing after each move. Use `[Header]` comments to document which scene owns each reference. |
| **EventSystem duplicates** cause input to stop working | No touch input | Medium | Ensure only Boot scene has EventSystem. Add warning log if duplicate detected. |
| **UIManager canvas references null** after scene unload | Invisible UI | Medium | Implement self-registration pattern (CanvasLayerRegistrar). UIManager handles null canvases gracefully. |
| **Memory not freed** after scene unload | RAM > 300 MB on budget phones | Medium | `Resources.UnloadUnusedAssets()` after each unload. Profile on device. |
| **Race condition** between scene unload and load | Missing references, events lost | Low | SceneLoader queues operations. Use callbacks (not fire-and-forget). |
| **LevelManager._allLevels** loses SO references after move to Boot | Cannot start levels | High | Verify the SerializeField array is preserved when moving the GameObject. If lost, rewire in inspector or use a ScriptableObject registry. |
| **DOTween sequences broken** by scene unload | Frozen animations, leaked tweens | Medium | DOTween.KillAll() before scene unload. Each scene's OnDisable kills its tweens. |

---

## 8. Performance Budget

### Scene load times (targets for Tecno Spark 10)

| Transition | Max Load Time | Strategy |
|-----------|---------------|----------|
| Boot -> Splash | < 0.5s | Splash scene is tiny (1 canvas) |
| Splash -> MainMenu | < 1.0s | Map textures are the heaviest |
| MainMenu -> Level | < 1.5s | Grid prefabs, tile sprites, managers |
| Level -> Results | < 0.3s | Additive overlay, small scene |
| Results -> MainMenu | < 1.0s | Unload Level + load MainMenu |

### Memory targets

| State | RAM Target | Current (estimated) |
|-------|-----------|-------------------|
| Boot + Splash | < 80 MB | N/A (everything in one scene: ~250 MB) |
| Boot + MainMenu | < 150 MB | N/A |
| Boot + Level | < 220 MB | N/A |
| Peak (Boot + Level + Results) | < 250 MB | ~250 MB (current monolith) |

The key win is that MainMenu assets (~50-80 MB of map textures, zone backgrounds) are freed during gameplay, and Level assets are freed when returning to the map.

---

## 9. Testing Checklist

### Per-Phase Gate (must pass before proceeding to next phase)

- [ ] App launches without errors
- [ ] No duplicate singleton warnings in console
- [ ] Splash screen plays correctly (all 3 phases)
- [ ] Map loads with correct level unlock states
- [ ] Level 1 can be played: Market -> Kitchen -> Victory
- [ ] Level 1 can be failed: Kitchen defeat -> Retry Kitchen works
- [ ] Level 1 can be retried from market: Defeat -> Retry Market works
- [ ] Return to map from victory works
- [ ] Return to map from defeat works
- [ ] Pause -> Quit to map works
- [ ] Play 3 levels in sequence without app restart
- [ ] No memory leaks (watch for monotonically increasing RAM)
- [ ] Settings screen accessible and functional
- [ ] Gallery accessible and functional
- [ ] Recipe Book accessible and functional
- [ ] Tutorial levels (1-3) play correctly
- [ ] Audio plays correctly across scene transitions
- [ ] No input loss (EventSystem intact)
- [ ] Build and run on Android device

### Device-Specific Tests

- [ ] Tecno Spark 10: 30 FPS during gameplay
- [ ] Tecno Spark 10: < 300 MB RAM peak
- [ ] Tecno Spark 10: < 2s total load time (boot to map)
- [ ] Low-end device: no black screens during transitions
- [ ] Low-end device: no ANR during scene loads

---

## Appendix A: File Change Summary

### New Files

| File | Purpose |
|------|---------|
| `Scripts/Core/AppInitializer.cs` | Boot scene entry point, singleton init |
| `Scripts/Core/SplashSceneBridge.cs` | Splash scene completion bridge |
| `Scripts/Core/SceneFlowController.cs` | Additive scene orchestration |
| `Scripts/UI/CanvasLayerRegistrar.cs` | Self-registering canvas for UIManager |
| `Scenes/Boot.unity` | Singleton scene |
| `Scenes/Splash.unity` | Splash screen scene |
| `Scenes/MainMenu.unity` | Map + menus scene |
| `Scenes/Level.unity` | Gameplay scene (renamed from LevelPlay) |
| `Scenes/Results.unity` | Victory/Defeat scene (optional Phase 4) |

### Modified Files

| File | Changes |
|------|---------|
| `Scripts/Core/GameEvents.cs` | Add SplashCompletedEvent, ReturnToMapRequestedEvent, LevelSceneReadyEvent, ShowVictoryEvent, ShowDefeatEvent, result button events |
| `Scripts/Core/SceneLoader.cs` | Add load queue for sequential operations |
| `Scripts/Core/GameManager.cs` | Minor: ensure Boot state handles additive loads |
| `Scripts/Gameplay/LevelFlowManager.cs` | Major refactor: remove splash/map responsibilities, simplify Start(), change return-to-map to events |
| `Scripts/UI/UIManager.cs` | Add RegisterCanvas/UnregisterCanvas API, make SerializeField refs optional |
| `Scripts/UI/SplashScreenUI.cs` | Remove _callbackTarget (optional cleanup) |
| `Scripts/UI/VictoryScreenUI.cs` | Subscribe to ShowVictoryEvent (Phase 4 only) |
| `Scripts/UI/DefeatScreenUI.cs` | Subscribe to ShowDefeatEvent, publish button events (Phase 4 only) |

### Deleted/Removed from Build

| Item | Reason |
|------|--------|
| `Scenes/KitchenPrototype.unity` | Unused |
| `Scenes/MarketPrototype.unity` | Unused |
| `Scenes/SampleScene.unity` | Unused |

---

## Appendix B: SceneLoader Enhancement

The current SceneLoader rejects concurrent loads:

```csharp
if (_isLoading)
{
    Debug.LogWarning($"Cannot load '{sceneName}': another scene is already loading.");
    return;
}
```

This must be enhanced for sequential operations like "unload MainMenu, then load Level":

```csharp
/// <summary>
/// Queues a scene load operation. If a load is already in progress,
/// the request is queued and executed when the current load finishes.
/// </summary>
public void QueueLoadSceneAdditive(string sceneName, Action onComplete = null)
{
    if (_isLoading)
    {
        _loadQueue.Enqueue((sceneName, LoadSceneMode.Additive, onComplete));
        return;
    }
    LoadSceneAdditive(sceneName, () =>
    {
        onComplete?.Invoke();
        ProcessQueue();
    });
}

private void ProcessQueue()
{
    if (_loadQueue.Count > 0)
    {
        var (name, mode, callback) = _loadQueue.Dequeue();
        StartCoroutine(LoadSceneCoroutine(name, mode, () =>
        {
            callback?.Invoke();
            ProcessQueue();
        }));
    }
}
```

Alternatively, SceneFlowController chains operations using the existing callback pattern:

```csharp
SceneLoader.Instance.UnloadScene("MainMenu", () =>
{
    // Only called after unload completes, so _isLoading is false
    SceneLoader.Instance.LoadSceneAdditive("Level", OnLevelLoaded);
});
```

This sequential chaining via callbacks works with the current SceneLoader without modification, since `UnloadScene` does not set `_isLoading`. Only `LoadScene`/`LoadSceneAdditive` set it, and callbacks fire after `_isLoading` is reset. So the current SceneLoader may not need changes at all.

---

## Appendix C: Decision Log

| Decision | Reasoning |
|----------|-----------|
| Keep Market + Kitchen in one scene | Too much shared state (basket, powerups, score). Toggle-based switching is more efficient than scene load/unload. |
| Results scene is optional (Phase 4 can be deferred) | The toggle approach works. Only extract if memory profiling shows benefit. |
| Self-registration for UIManager canvases | Avoids fragile cross-scene SerializeField references. Each canvas owns its registration lifecycle. |
| Events over SendMessage for cross-scene communication | Type-safe, debuggable, no string-based coupling. Consistent with existing GameEvents architecture. |
| Boot scene holds all singletons | Single initialization point. No race conditions on who initializes first. Clear ownership. |
| SceneFlowController as new orchestrator | Separates scene management concerns from gameplay flow (LevelFlowManager). Single Responsibility Principle. |
