# Level Editor & Simulator - Sprint 18

Two powerful Unity Editor tools for level design, testing, and balancing.

## Quick Start

1. Open Unity
2. Go to menu: **Mamie Cuisine > Level Editor**
3. Use the 4 tabs: Design | Simulate | Balance | Export

---

## LevelSimulator.cs

Headless simulation engine that runs kitchen gameplay without rendering. Used by the Level Editor and can be used for automated testing.

### Key Features

- **3 AI Strategies:**
  - **Random**: Picks random valid moves (baseline)
  - **Greedy**: Picks moves that destroy the most tiles (mid-level)
  - **RecipeFocused**: Prefers recipe matches over filler matches (optimal)

- **Tracks Key Metrics:**
  - Win rate (% of trials that complete target dishes)
  - Average score, min/max score
  - Average fire gauge value
  - Star distribution (0-3 stars per run)

- **Simulation Logic:**
  - Initializes kitchen grid with 20% ingredients, 80% fillers
  - Simulates swaps, matches, gravity, cascades
  - Tracks fire decay, boosts, and dish production
  - Applies star criteria: 1★=objective met, 2★=fire≥50 avg, 3★=fire≥66 avg + 2+ cascade x3

### Usage Example

```csharp
using MamieCuisine.Editor;

LevelSimulator sim = new LevelSimulator();
SO_LevelConfig level = ... // Your level config
SimulationResult result = sim.RunSimulation(level, trials: 100, strategy: AIStrategy.Greedy);

Debug.Log($"Win Rate: {result.WinRate * 100:F1}%");
Debug.Log($"Avg Score: {result.AvgScore:F0}");
Debug.Log($"Star Distribution: 0★={result.StarDistribution[0]}, 1★={result.StarDistribution[1]}, 2★={result.StarDistribution[2]}, 3★={result.StarDistribution[3]}");
```

---

## LevelEditorWindow.cs

Custom EditorWindow for level design, simulation, and balance analysis.

### Design Tab

- **Create/Duplicate Levels**: Quickly generate new level configs
- **Edit All Level Fields**:
  - Level number, dish reference
  - Market budget (100-500)
  - Target dishes (1-15)
  - Fire start value (20-100)
  - Fire decay multiplier (0.5-3.0)
  - Star thresholds
  - Mamie challenge settings (constraint type, move limit, obstacles)
- **Visual Grid Preview**: Shows kitchen grid with ingredient/filler distribution

### Simulate Tab

- **Run Simulation**: Test current level with configurable trials and AI strategy
- **View Results**:
  - Win rate (color-coded: green=40-70%, yellow=20-40%/70-90%, red=<20%/>90%)
  - Score statistics
  - Star distribution bar chart
- **Simulate All Levels**: Batch test all SO_LevelConfig assets and generate summary table

### Balance Tab

- **Cauris Flow Projection**: See how currency flows across level progression
- **Assumptions**:
  - 500 starting cauris
  - 50 cauris per star reward (avg 2 stars = 100 per level)
  - 50 cauris avg spend per level after level 10
- **Highlights Dangers**: Red text when balance drops below 100 (player stuck)
- **Export CSV**: Save cauris flow data for external analysis

### Export Tab

- **Export to JSON**: Serialize current level config to JSON file
- **Import from JSON**: Load JSON into a new SO_LevelConfig asset
- **Batch Generate**: Create N levels with linear difficulty ramp
  - Input: start/end level, base budget/decay, increment per level
  - Output: N .asset files in `Assets/_Project/Data/Levels/`

---

## Workflow Recommendations

### 1. Design New Level
1. Open Level Editor (Mamie Cuisine > Level Editor)
2. Click "New Level" in Design tab
3. Set level number, select dish, adjust budget/fire/target dishes
4. Save

### 2. Test Level Balance
1. Select your level in Design tab
2. Switch to Simulate tab
3. Set trials to 100, strategy to Greedy
4. Click "Run Simulation"
5. Check win rate:
   - **40-70%**: Balanced
   - **<40%**: Too hard (increase fire start, decrease decay, reduce target dishes)
   - **>70%**: Too easy (decrease fire start, increase decay, increase target dishes)

### 3. Verify Economy Balance
1. Switch to Balance tab
2. Set level range (e.g., 1-50)
3. Click "Calculate Cauris Flow"
4. Look for red "DANGER" levels (balance < 100)
5. Adjust rewards or reduce power-up costs if players would get stuck

### 4. Batch Create Levels
1. Switch to Export tab
2. Set start/end level (e.g., 1-50)
3. Set base budget and increment (e.g., 150 + 5 per level)
4. Set base decay and increment (e.g., 1.0 + 0.03 per level)
5. Click "Generate Levels"
6. Review generated assets in `Assets/_Project/Data/Levels/`

---

## Simulation Accuracy Notes

The simulator is **simplified** compared to real gameplay:

- ✅ Accurate: Match-3 logic, gravity, cascades, fire decay, score calculation
- ✅ Accurate: Recipe matching (3 different ingredients), filler scoring
- ✅ Accurate: Star criteria (fire avg, cascade x3 count)
- ⚠️ Simplified: No special tiles (Elan, Tornade, Explosion)
- ⚠️ Simplified: No power-ups
- ⚠️ Simplified: AI is not human-like (no mistakes, no delays)
- ⚠️ Simplified: No Maggi/Piment effects

**Use simulation for ballpark balance, not exact predictions.**

---

## Troubleshooting

### "Cannot simulate null level or level with null dish"
- Ensure your SO_LevelConfig has a valid SO_DishData assigned

### Win rate is 0% or 100%
- 0%: Level is impossible (fire decays too fast, target dishes too high)
- 100%: Level is trivial (fire decays too slow, target dishes too low)

### Balance tab shows all levels in DANGER
- Rewards are too low or costs are too high
- Increase cauris per star or reduce power-up costs in GameConstants

### Batch generate creates duplicate level numbers
- Manually delete old levels or use unique start/end ranges

---

## Performance

- Simulation: ~1ms per trial on modern hardware (100 trials = ~100ms)
- Simulate All Levels (50 levels × 50 trials): ~2-3 seconds
- Batch Generate (50 levels): <1 second

---

## Files Created

- `/Assets/Editor/LevelSimulator.cs` (19 KB)
- `/Assets/Editor/LevelEditorWindow.cs` (25 KB)
- `/Assets/Editor/LEVEL_EDITOR_README.md` (this file)

---

## Future Enhancements (Not in Sprint 18)

- Auto-tune: AI that auto-adjusts level params to hit target win rate
- Special tile simulation (Elan, Tornade, Explosion)
- Power-up simulation
- Heatmap visualization: show which grid cells get matched most often
- Deadlock detection: count how often simulator hits deadlock (no valid moves)
- Custom reward curves: non-linear cauris rewards per zone

---

**Created for Mamie Cuisine - Sprint 18**
QA & Tooling Engineer - Unity 6 Editor Tools
