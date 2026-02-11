# 🚀 Starting Sprint 4 - Grid Engine Marché

**Phase:** Prototype
**Duration:** 2 weeks (Weeks 7-8)
**Lead Agent:** Gameplay Developer
**Previous Sprint:** ✅ Sprint 3 Complete (92%)

---

## 📋 Sprint 3 Recap - What We Have

### ✅ Backend Foundation (100%)
- 12 API endpoints operational
- 5 database tables + seed data
- JWT authentication system
- NetworkManager & AuthManager (Unity)
- E2E flow validated

### ✅ Unity Data Layer (100%)
- 7 ScriptableObject templates
- PlayerProgress class
- Network integration ready

### ✅ Core Systems (From Sprints 1-2)
- Grid system (7x8 / 6x7)
- TileType, Tile, GridCell, GridData
- GridGenerator with match prevention
- SwipeInputManager (New Input System)
- GravitySystem
- TilePoolManager
- GridController
- 219 tests passing

---

## 🎯 Sprint 4 Objectives

Implement complete Match-3 engine for Market phase:
1. Match detection (3/4/5/L patterns)
2. Destruction & cascades
3. Special tiles (Élan, Tornade, Explosion)
4. Basket system (8/ingredient, 24 total cap)
5. Budget countdown (real-time Cauris)

---

## 📊 Sprint 4 Task Breakdown

### 4.1 Match Detection (7 tasks)
```
✅ Available: IMatchable interface, TileType system
🔨 Build: MatchDetector class
   - Detect horizontal/vertical matches (3/4/5)
   - Detect L-shaped matches
   - Validate swaps before execution
   - Invalid swap bounce-back animation
```

### 4.2 Destruction & Cascades (8 tasks)
```
✅ Available: GravitySystem, TilePoolManager
🔨 Build: Cascade loop
   - Destroy matched tiles (0.15s animation)
   - Apply gravity (tiles fall)
   - Spawn new tiles
   - Re-scan for auto-matches
   - Loop until no matches
   - Cascade counter for bonuses
   - Concurrent matching (swipe during cascades)
```

### 4.3 Special Tiles (7 tasks)
```
🔨 Build: Special tile system
   - Élan (match 4) → destroys line/column
   - Tornade (match 5) → tap to select type, destroys all
   - Explosion (L-match) → destroys 3x3 area
   - 6 mega-combos (Élan+Élan, Élan+Explosion, etc.)
```

### 4.4 Basket System (7 tasks)
```
🔨 Build: BasketManager
   - Track quantities per ingredient
   - +1 for match 3, +2/+3/+2 for 4/5/L
   - +1 per tile for special activations
   - Cap per ingredient: 8/8
   - Global cap: 24 total
   - Grey out tiles when ingredient capped
   - Basic UI: progress bars X/8
```

### 4.5 Budget & Timer (5 tasks)
```
🔨 Build: BudgetManager
   - Countdown: -1 Cauri/second
   - Cascade bonuses: x2→+2s, x3→+4s, x5+→+8s
   - Basic UI: Cauris counter
   - End condition: budget = 0
   - Recap screen with basket contents
```

**Total:** 34 tasks

---

## 🛠️ Technical Prerequisites

### Already Available (Sprint 2)
```csharp
✅ IMatchable interface (CanMatch(), TileType, IsMatched)
✅ GridData (7x8 or 6x7 grid)
✅ GridCell (position, isEmpty)
✅ Tile (TileType, GridCell reference)
✅ TileView (sprite rendering)
✅ TilePoolManager (object pooling)
✅ GridView (visual grid manager)
✅ SwipeInputManager (New Input System)
✅ GravitySystem (tiles fall physics)
✅ GridController (swap handling)
✅ GridGenerator (random generation)
```

### To Modify (Sprint 4)
```csharp
⚠️ GridGenerator → Add match prevention on spawn
⚠️ GridController.PerformSwap() → Add match validation
```

### To Create (Sprint 4)
```csharp
🆕 MatchDetector (detect 3/4/5/L patterns)
🆕 BasketManager (ingredient collection)
🆕 BudgetManager (Cauris countdown)
🆕 SpecialTileFactory (create Élan/Tornade/Explosion)
🆕 CascadeController (loop destruction → gravity → spawn)
```

---

## 📁 File Structure (Sprint 4)

```
Assets/_Project/Scripts/Gameplay/
├── Existing (Sprint 2):
│   ├── TileType.cs
│   ├── Tile.cs
│   ├── GridCell.cs
│   ├── GridData.cs
│   ├── GridGenerator.cs (to modify)
│   ├── TileView.cs
│   ├── TilePoolManager.cs
│   ├── GridView.cs
│   ├── SwipeInputManager.cs
│   ├── GravitySystem.cs
│   └── GridController.cs (to modify)
│
├── New (Sprint 4):
│   ├── MatchDetector.cs
│   ├── CascadeController.cs
│   ├── SpecialTileFactory.cs
│   ├── SpecialTileType.cs (enum)
│   ├── BasketManager.cs
│   ├── BudgetManager.cs
│   └── MarketGameManager.cs (orchestrator)
│
└── Tests/ (Sprint 4):
    ├── MatchDetectorTests.cs (20+ tests)
    ├── CascadeTests.cs
    ├── BasketManagerTests.cs
    └── BudgetManagerTests.cs
```

---

## 🎮 Definition of Done

**Target:**
> On peut jouer un stage Marché complet : swiper des tuiles, voir des matchs de 3/4/5/L, créer et activer des tuiles spéciales, remplir un panier jusqu'aux caps, avec un budget qui s'écoule. Le stage se termine quand le budget atteint 0.

**Acceptance Criteria:**
```
✅ Can swipe tiles to swap them
✅ Invalid swaps bounce back
✅ Match 3/4/5/L detected correctly
✅ Matched tiles destroyed with animation
✅ Gravity makes tiles fall to fill gaps
✅ New tiles spawn from top
✅ Cascades automatically continue until no matches
✅ Special tiles created on match 4/5/L
✅ Special tiles can be activated
✅ Basket fills with ingredients
✅ Ingredients cap at 8, tiles grey out
✅ Total basket caps at 24
✅ Budget counts down 1 Cauri/second
✅ Cascades add time bonuses
✅ Market ends when budget = 0
✅ Recap screen shows basket contents
✅ Concurrent matching works (swipe during cascades)
✅ 20+ unit tests passing
```

---

## 🚧 Known Limitations (Acceptable for Sprint 4)

### Visual (Placeholder OK)
- ✅ White square sprites with programmatic colors
- ✅ Coroutine + Lerp animations (no DOTween yet)
- ✅ Basic UI text (no fancy HUD)

### Deferred to Later Sprints
- ⏳ Real sprites → Sprint 5+
- ⏳ DOTween animations → Sprint 11 (UI polish)
- ⏳ Score calculation → Sprint 10 (scoring system)
- ⏳ Stars (1-3) → Sprint 10
- ⏳ Audio/SFX → Sprint 14
- ⏳ Backend integration → Sprint 6

---

## 📊 Success Metrics

| Metric | Target |
|--------|--------|
| Match detection accuracy | 100% (all patterns) |
| Tests passing | 20+ new tests |
| Cascade stability | No infinite loops |
| Performance | 30 FPS on budget phone |
| Code quality | No compiler warnings |
| Playable prototype | Market stage start→end |

---

## 🔗 Key References

- [Sprint 4 Plan](plan/sprint-04.md) - Full task list
- [Sprint 3 Audit](plan/sprint-03-final-audit.md) - What was delivered
- [General Plan](plan/plan-general.md) - Updated roadmap
- Sprint 2 Code - Existing grid system

---

## 🎯 First Steps

1. **Read Sprint 4 plan** - Understand all 34 tasks
2. **Review existing code** - GridController, GridGenerator, IMatchable
3. **Create MatchDetector** - Core match detection logic
4. **Write tests** - TDD approach for match patterns
5. **Implement cascades** - Destruction → gravity → spawn loop
6. **Build special tiles** - Élan, Tornade, Explosion
7. **Add basket system** - Collection & caps
8. **Add budget manager** - Countdown & bonuses
9. **Create test scene** - MarketPrototype.unity
10. **Playtest** - Validate full Market flow

---

## ⚠️ Risk Mitigation

| Risk | Mitigation |
|------|------------|
| Complex match detection (L, T, cross) | Exhaustive unit tests for each pattern |
| Infinite cascades | Safety limit (max 20 cascades) |
| Performance on cascades | Profiling, coroutines for load distribution |
| Concurrent matching bugs | State machine for grid locked/unlocked |

---

## 🎊 Sprint 4 Ready to Start!

**Backend:** ✅ Ready (not needed for Sprint 4)
**Grid System:** ✅ Ready (Sprint 2)
**Tools:** ✅ Ready (Unity 6, New Input System)
**Team:** 🚀 Gameplay Developer lead

**Status:** 🟢 **READY TO BEGIN**

---

*Transition Document - Sprint 3 → Sprint 4*
*Generated: February 11, 2026*
*Next: Implement Match-3 engine for Market phase*
