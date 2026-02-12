# MarketPrototype Scene Setup Guide

**Sprint 4 - Market Phase Prototype**
**Date:** February 12, 2026

---

## Overview

This guide provides step-by-step instructions for setting up the **MarketPrototype.unity** scene to test the complete Market phase gameplay implemented in Sprint 4.

**What you'll create:**
- Playable Market grid (7x8 tiles)
- Complete Match-3 engine with cascades
- Basket system with UI
- Budget countdown with UI
- Market recap screen

---

## Scene Hierarchy

```
MarketPrototype
├── Main Camera
├── MarketGameManager
│   └── GridController
│       └── Grid (generated at runtime)
├── Canvas
│   ├── BasketUI
│   ├── BudgetUI
│   └── MarketRecapUI (hidden by default)
└── EventSystem
```

---

## Step-by-Step Setup

### 1. Create New Scene

1. In Unity, create a new scene: **File > New Scene**
2. Save as `Assets/Scenes/MarketPrototype.unity`
3. Set up basic scene structure:
   - Keep **Main Camera** (position: 0, 0, -10, orthographic)
   - Add **EventSystem** if not present (**GameObject > UI > Event System**)

---

### 2. Setup MarketGameManager

1. **Create GameObject:**
   - Right-click in Hierarchy > **Create Empty**
   - Name: `MarketGameManager`
   - Position: (0, 0, 0)

2. **Add Component:**
   - Add **MarketGameManager** script

3. **Configure MarketGameManager:**
   ```
   Market Settings:
   - Starting Budget: 100
   - Num Tile Types: 3
   ```

4. **Leave references empty for now** (will connect after creating children)

---

### 3. Setup GridController

1. **Create as child of MarketGameManager:**
   - Right-click **MarketGameManager** > **Create Empty**
   - Name: `GridController`

2. **Add Component:**
   - Add **GridController** script

3. **Configure GridController:**
   ```
   Grid Settings:
   - Cols: 7
   - Rows: 8
   - Num Tile Types: 3

   Visual Settings:
   - Cell Size: 0.8
   - Cell Spacing: 0.05

   Concurrent Matching:
   - Enable Input Queuing: ✓ (checked)
   - Max Queued Swipes: 3
   ```

4. **Tile Prefab:**
   - Create a **TileView** prefab if not exists:
     - Create empty GameObject in scene
     - Add **TileView** script
     - Add **SpriteRenderer** component
     - Add **BoxCollider2D** component (size: 0.8x0.8)
     - Drag to Project to create prefab
     - Delete from scene
   - Assign this prefab to **GridController > Tile Prefab**

---

### 4. Setup Canvas UI

1. **Create Canvas:**
   - **GameObject > UI > Canvas**
   - Name: `Canvas`
   - Canvas Scaler:
     - UI Scale Mode: **Scale With Screen Size**
     - Reference Resolution: **1080 x 1920** (portrait)
     - Match: **0.5** (Width/Height)

---

### 5. Setup BasketUI

1. **Create UI Panel:**
   - Right-click **Canvas** > **UI > Panel**
   - Name: `BasketUI`

2. **Add Component:**
   - Add **BasketUI** script

3. **Configure Layout:**
   - **RectTransform:**
     - Anchor: Top-Left
     - Position: X=200, Y=-100
     - Width: 350, Height: 600

4. **Create Child Elements:**

   **Title Text:**
   - Right-click **BasketUI** > **UI > Text - TextMeshPro**
   - Name: `TitleText`
   - Text: "PANIER"
   - Font Size: 32
   - Alignment: Center
   - Position: Top center

   **Ingredient List Container:**
   - Right-click **BasketUI** > **Create Empty**
   - Name: `IngredientListContainer`
   - Add **Vertical Layout Group** component:
     - Spacing: 10
     - Child Alignment: Upper Center
   - Add **Content Size Fitter**:
     - Vertical Fit: Preferred Size

   **Ingredient Item Prefab:**
   - Create prefab with:
     - Panel (background)
     - NameText (TextMeshPro): ingredient name
     - CountText (TextMeshPro): "X/8"
     - ProgressBar (Slider): 0-8 range
   - Assign to **BasketUI > Ingredient Item Prefab**

5. **Assign References in BasketUI:**
   - Title Text: drag TitleText
   - Ingredient List Container: drag IngredientListContainer
   - Ingredient Item Prefab: drag prefab

---

### 6. Setup BudgetUI

1. **Create UI Panel:**
   - Right-click **Canvas** > **UI > Panel**
   - Name: `BudgetUI`

2. **Add Component:**
   - Add **BudgetUI** script

3. **Configure Layout:**
   - **RectTransform:**
     - Anchor: Top-Center
     - Position: X=0, Y=-50
     - Width: 300, Height: 100

4. **Create Child Elements:**

   **Budget Text:**
   - Right-click **BudgetUI** > **UI > Text - TextMeshPro**
   - Name: `BudgetText`
   - Font Size: 48
   - Alignment: Center
   - Color: White

   **Budget Slider (optional):**
   - Right-click **BudgetUI** > **UI > Slider**
   - Name: `BudgetSlider`
   - Min Value: 0, Max Value: 1
   - Fill Area: customize color

   **Bonus Text (optional):**
   - Right-click **BudgetUI** > **UI > Text - TextMeshPro**
   - Name: `BonusText`
   - Font Size: 24
   - Color: Yellow
   - Hidden by default

5. **Assign References in BudgetUI:**
   - Budget Text: drag BudgetText
   - Budget Slider: drag BudgetSlider
   - Bonus Text: drag BonusText

6. **Configure Colors:**
   - Normal Color: White
   - Low Color: Yellow
   - Critical Color: Red
   - Low Threshold: 0.3
   - Critical Threshold: 0.15

---

### 7. Setup MarketRecapUI

1. **Create UI Panel:**
   - Right-click **Canvas** > **UI > Panel**
   - Name: `MarketRecapUI`
   - **Disable by default** (uncheck in Inspector)

2. **Add Component:**
   - Add **MarketRecapUI** script

3. **Configure Layout:**
   - **RectTransform:**
     - Anchor: Stretch (full screen)
     - Offsets: all 0
   - Background: semi-transparent dark (e.g., RGBA: 0, 0, 0, 200)

4. **Create Child Elements:**

   **Title Text:**
   - Name: `TitleText`
   - Text: "Marché Terminé"
   - Font Size: 48
   - Position: Top center

   **Reason Text:**
   - Name: `ReasonText`
   - Text: "Budget épuisé!"
   - Font Size: 28
   - Position: Below title

   **Ingredient List Container:**
   - Name: `IngredientListContainer`
   - Vertical Layout Group

   **Continue Button:**
   - Right-click **MarketRecapUI** > **UI > Button - TextMeshPro**
   - Name: `ContinueButton`
   - Text: "CONTINUER"
   - Position: Bottom center

5. **Assign References in MarketRecapUI:**
   - Title Text: drag TitleText
   - Reason Text: drag ReasonText
   - Ingredient List Container: drag IngredientListContainer
   - Continue Button: drag ContinueButton
   - Ingredient Item Prefab: reuse from BasketUI or create new

6. **Configure Colors:**
   - Good Color: Green
   - Warning Color: Yellow
   - Missing Color: Red
   - Warning Threshold: 3

---

### 8. Wire Up MarketGameManager References

1. **Select MarketGameManager in Hierarchy**

2. **Core Systems:**
   - Grid Controller: drag **GridController** GameObject

3. **UI:**
   - Basket UI Object: drag **BasketUI** GameObject
   - Budget UI Object: drag **BudgetUI** GameObject
   - Recap Screen: drag **MarketRecapUI** GameObject

4. **Settings:**
   - Starting Budget: 100
   - Num Tile Types: 3

---

## Testing the Scene

### 1. Basic Functionality Test

1. **Enter Play Mode**
2. **Verify:**
   - ✅ Grid generates (7x8, colored tiles)
   - ✅ No initial matches present
   - ✅ Basket UI shows 0/8 for all ingredients
   - ✅ Budget UI shows "100" and counts down

### 2. Match-3 Engine Test

1. **Swipe two adjacent tiles** (drag with mouse)
2. **Verify:**
   - ✅ Invalid swaps bounce back
   - ✅ Valid swaps create matches
   - ✅ Matched tiles destroy with animation
   - ✅ Tiles fall to fill gaps
   - ✅ New tiles spawn from top
   - ✅ Cascades continue until no matches

### 3. Basket System Test

1. **Make matches:**
   - Match 3: +1 ingredient
   - Match 4: +2 ingredients (Élan created)
   - Match 5: +3 ingredients (Tornade created)
   - Match L: +2 ingredients (Explosion created)

2. **Verify:**
   - ✅ Basket UI updates correctly
   - ✅ Ingredient caps at 8/8
   - ✅ Total caps at 24
   - ✅ Capped ingredients turn gray

### 4. Special Tiles Test

1. **Create special tiles** (Match 4/5/L)
2. **Activate them** (swap or tap)
3. **Verify:**
   - ✅ Élan: destroys line/column
   - ✅ Tornade: select type → destroys all
   - ✅ Explosion: destroys 3x3 area
   - ✅ Combos: Élan+Élan, Élan+Explosion, etc.

### 5. Budget System Test

1. **Wait and observe budget countdown**
2. **Make cascades** (x2, x3, x5+)
3. **Verify:**
   - ✅ Budget decreases 1/second
   - ✅ Cascade x2: +2s bonus
   - ✅ Cascade x3: +4s bonus
   - ✅ Cascade x5+: +8s bonus
   - ✅ Color changes at low/critical

### 6. Market End Test

1. **Let budget reach 0** OR **fill basket to 24**
2. **Verify:**
   - ✅ Gameplay stops
   - ✅ Recap screen shows
   - ✅ Ingredients displayed with counts
   - ✅ Warnings for missing/low ingredients
   - ✅ Continue button works

### 7. Concurrent Matching Test

1. **Make a swap**
2. **While cascades are animating, swipe again**
3. **Verify:**
   - ✅ Second swipe is queued (not ignored)
   - ✅ After cascades finish, queued swipe processes
   - ✅ Up to 3 swipes can be queued
   - ✅ Console shows queue messages

---

## Common Issues & Solutions

### Issue: Grid doesn't generate
- **Solution:** Check TileView prefab is assigned to GridController
- **Solution:** Check GridController.Start() is being called

### Issue: Swipes don't work
- **Solution:** Ensure EventSystem exists in scene
- **Solution:** Check Camera is orthographic
- **Solution:** Check TileView has BoxCollider2D

### Issue: UI doesn't update
- **Solution:** Check GameObject references in MarketGameManager
- **Solution:** Check SendMessage calls are working (enable console)
- **Solution:** Verify assembly references (UI → Gameplay)

### Issue: Cascades don't happen
- **Solution:** Check GridController.OnValidSwapComplete is subscribed
- **Solution:** Verify CascadeController is initialized
- **Solution:** Check MatchDetector is detecting matches

### Issue: Budget doesn't count down
- **Solution:** Verify BudgetManager.StartCountdown() is called
- **Solution:** Check MarketGameManager.Update() is running
- **Solution:** Ensure Time.timeScale = 1

---

## Performance Optimization (Optional)

For better performance on budget phones:

1. **Reduce particle effects** (if added later)
2. **Limit active coroutines**:
   - Use object pooling (already implemented)
   - Batch destruction animations
3. **Optimize UI**:
   - Use TextMeshPro over legacy UI.Text
   - Minimize layout rebuilds
   - Disable raycasts on non-interactive elements

---

## Next Steps After Scene Setup

1. ✅ **Playtest** with the checklist above
2. ✅ **Tune values**:
   - Starting budget (100 → adjust based on testing)
   - Cascade bonuses
   - Animation durations
3. ✅ **Add polish**:
   - Sound effects (match, cascade, special activation)
   - Particle effects for specials
   - Juice (screen shake, tile squash/stretch)
4. ✅ **Performance test** on target device (Tecno, Infinix)
5. ✅ **Move to Sprint 5**: Kitchen phase implementation

---

## Technical Notes

### Assembly Dependencies
```
MamieCuisine.Gameplay (no UI dependency)
  ↑
MamieCuisine.UI (depends on Gameplay)
  - BasketUI
  - BudgetUI
  - MarketRecapUI
```

### Event Flow
```
1. SwipeInputManager detects swipe
2. GridController.OnSwipeDetected() → validates → performs swap
3. GridController.OnValidSwapComplete fires
4. MarketGameManager.OnSwapComplete() → locks input
5. CascadeController.ProcessCascades() → destroys, gravity, spawns
6. CascadeController.OnTilesDestroyed → BasketManager collects
7. CascadeController.OnCascadeComplete → BudgetManager adds bonus
8. MarketGameManager unlocks input → processes queued swipes
```

### Concurrent Matching Flow
```
During cascades:
- Player swipes → GridController queues input (max 3)
- Cascades continue uninterrupted
- Queue displayed in console

After cascades:
- MarketGameManager unlocks input
- GridController.UnlockInput() → processes next queued swipe
- Repeat until queue empty
```

---

## Troubleshooting Commands

### Console Commands (for debugging)

```csharp
// Force end market (test recap screen)
FindObjectOfType<MarketGameManager>().ForceEndMarket();

// Regenerate grid
FindObjectOfType<GridController>().RegenerateGrid();

// Check basket contents
FindObjectOfType<MarketGameManager>().BasketManager.GetSummary();

// Check budget
FindObjectOfType<MarketGameManager>().BudgetManager.GetBudgetInt();
```

---

## Success Criteria

Scene setup is complete when:

- ✅ All GameObjects created and wired
- ✅ All UI elements visible and functional
- ✅ Grid generates without matches
- ✅ Swipes work (valid/invalid)
- ✅ Matches detected and destroyed
- ✅ Cascades work correctly
- ✅ Special tiles create and activate
- ✅ Basket caps work (8/ingredient, 24 total)
- ✅ Budget counts down with bonuses
- ✅ Market ends correctly (recap shown)
- ✅ Concurrent matching queues input
- ✅ No console errors

---

**Scene Setup Complete!** 🎉

You now have a fully functional Market phase prototype ready for playtesting and Sprint 5 integration.

For issues or questions, refer to the Sprint 4 audit report: `SPRINT-4-AUDIT.md`
