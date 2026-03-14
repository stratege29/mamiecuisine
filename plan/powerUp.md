# PLAN POWER-UPS — Audit, Corrections & Polish World-Class

> **Date** : 2026-03-06
> **Scope** : 9 Power-ups + 3 Legendaires + 1 Rescue + Systeme complet
> **Objectif** : Corriger TOUS les bugs, ajouter VFX/SFX, optimiser le code, rendre le systeme world-class
> **Equipe** : 7 agents specialises

---

## Table des Matieres

1. [Etat des lieux](#1-etat-des-lieux)
2. [Bugs critiques](#2-bugs-critiques--corrections)
3. [Bugs haute priorite](#3-bugs-haute-priorite)
4. [VFX & SFX](#4-vfx--sfx--le-gros-manque)
5. [UX & Polish](#5-ux--polish)
6. [Refactoring & Best Practices](#6-refactoring--best-practices)
7. [Performance](#7-performance--budget-phones)
8. [Nouvelles features](#8-nouvelles-features)
9. [Plan d'execution par agent](#9-plan-dexecution-par-agent)
10. [Checklist finale](#10-checklist-finale)

---

## 1. ETAT DES LIEUX

### Inventaire complet des power-ups

| # | Power-Up | Type | Stage | Code | UI | VFX | SFX | Decompte | Attribution |
|---|----------|------|-------|------|-----|-----|-----|----------|-------------|
| 1 | Pousse-Pousse | Passif | Market | OK | OK | ABSENT | ABSENT | Inventory OK | Milestone niv.2 |
| 2 | Allume-Feu | Passif | Kitchen | OK | OK | ABSENT | ABSENT | Inventory OK | Milestone niv.3 |
| 3 | Sablier | Passif | Kitchen | OK | OK | ABSENT | ABSENT | Inventory OK | Milestone niv.5 |
| 4 | Panier d'Avance | Passif | Market | OK | OK | ABSENT | ABSENT | Inventory OK | Milestone niv.10 |
| 5 | Melangeur | Actif | Kitchen | OK | OK | ABSENT | ABSENT | `_remainingUses--` OK | Milestone niv.7 |
| 6 | Oeil de Mamie | Actif | Both | PARTIEL | OK | ABSENT | ABSENT | `_remainingUses--` OK | Starter kit (1x) |
| 7 | Pilon | Actif+Target | Both | OK | OK | ABSENT | ABSENT | `_remainingUses--` OK | Milestone niv.13 |
| 8 | Main de Mamie | Actif+Target | Both | OK | OK | ABSENT | ABSENT | `_remainingUses--` OK | Milestone niv.16 |
| 9 | Derniere Chance | Rescue | Kitchen | OK | OK | ABSENT | ABSENT | Inventory OK | Milestone niv.20 |
| 10 | Adjovan | Legendaire | Kitchen | OK | OK | ABSENT | ABSENT | Inventory OK | Daily jour 7 |
| 11 | Kankankan | Legendaire | Kitchen | BUG | OK | ABSENT | ABSENT | Timer OK | Event/Shop |
| 12 | Sel du Village | Legendaire | Kitchen | BUG | OK | ABSENT | ABSENT | Timer OK | Challenge 3* |

### Verdict global
- **Mecanique** : 10/12 fonctionnent correctement (2 bugs multiplier)
- **VFX/SFX** : 0/12 — AUCUN effet visuel ou sonore
- **Decompte** : Tous fonctionnent mais double tracking UI/effet (bug sync)
- **Attribution** : Systeme de progression complet et fonctionnel
- **Edge cases** : Plusieurs non-geres (targeting cancel, rate-limit, concurrency)

---

## 2. BUGS CRITIQUES — Corrections

### BUG-01 : Conflit multiplicateur Kankankan / Sel du Village
**Fichiers** : `KankankanEffect.cs:55`, `SelDuVillageEffect.cs:45`
**Probleme** : Les deux ecrivent directement `DishTracker.DishMultiplier`. Le dernier a s'activer ecrase l'autre. A la desactivation, le reset a 1 annule l'effet restant.
**Impact** : Le joueur obtient 2x OU 3x au lieu de 6x (stacking attendu)

**Solution** :
```csharp
// Nouveau systeme de multiplicateurs dans DishProductionTracker
private float _baseMultiplier = 1f;
private Dictionary<string, float> _activeMultipliers = new();

public void AddMultiplier(string source, float value)
{
    _activeMultipliers[source] = value;
    RecalculateMultiplier();
}

public void RemoveMultiplier(string source)
{
    _activeMultipliers.Remove(source);
    RecalculateMultiplier();
}

private void RecalculateMultiplier()
{
    float total = _baseMultiplier;
    foreach (var mult in _activeMultipliers.Values)
        total *= mult;
    DishMultiplier = total;
}
```

**Agent** : `unity-gameplay-dev`
**Fichiers a modifier** :
- `Scripts/Gameplay/KankankanEffect.cs` → utiliser `AddMultiplier("kankankan", 3)`
- `Scripts/Gameplay/SelDuVillageEffect.cs` → utiliser `AddMultiplier("sel_du_village", 2)`
- `Scripts/Gameplay/DishProductionTracker.cs` → ajouter systeme multiplicateur
- `Utils/GameConstants.cs` → aucun changement

---

### BUG-02 : Double tracking du compteur d'uses
**Fichiers** : `PowerUpActivationUI.cs:160`, chaque `*Effect.cs` (`_remainingUses--`)
**Probleme** : Le UI decompte localement ET l'effet decompte dans `_remainingUses`. Les deux compteurs se desynchronisent → affichage incoherent entre le bouton d'activation et le HUD slots.

**Solution** : Source unique de verite = l'objet `IPowerUp.RemainingUses`
```csharp
// PowerUpActivationUI — NE PLUS decompter localement
public void OnActivateClicked()
{
    // Supprimer: _localRemainingUses--;
    // A la place, lire depuis le power-up directement
    OnActivationRequested?.Invoke();
    UpdateDisplay(_equippedPowerUp.RemainingUses); // Lire la source de verite
}
```

**Agent** : `unity-ui-expert`
**Fichiers a modifier** :
- `Scripts/UI/PowerUpActivationUI.cs` → supprimer compteur local, lire `IPowerUp.RemainingUses`
- `Scripts/UI/PowerUpSlotsHUD.cs` → s'abonner a un event post-activation pour refresh
- `Scripts/Gameplay/KitchenGameManager.cs` → publier event apres activation reussie

---

### BUG-03 : PowerUpContext sans validation null
**Fichiers** : `KitchenGameManager.cs:1049-1059`, `MarketGameManager.cs:513-522`
**Probleme** : `BuildPowerUpContext()` ne verifie pas que les systemes sont initialises. Si `GridData`, `RecipeIngredients` ou `FireGauge` sont null → NullReferenceException au moment de l'activation.

**Solution** :
```csharp
private PowerUpContext BuildPowerUpContext()
{
    var ctx = new PowerUpContext { ... };

    if (ctx.GridData == null)
        Debug.LogError("[BuildPowerUpContext] GridData is null — power-ups will crash");
    if (ctx.RecipeIngredients == null || ctx.RecipeIngredients.Length == 0)
        Debug.LogError("[BuildPowerUpContext] RecipeIngredients missing");

    return ctx;
}
```

**Agent** : `unity-core-architect`
**Fichiers a modifier** :
- `Scripts/Gameplay/PowerUpContext.cs` → ajouter methode `Validate()` qui retourne bool
- `Scripts/Gameplay/KitchenGameManager.cs` → appeler `ctx.Validate()` avant Apply/Activate
- `Scripts/Gameplay/MarketGameManager.cs` → idem

---

### BUG-04 : OeilDeMamie — Swap non reversi en cas d'exception
**Fichier** : `OeilDeMamieEffect.cs:141-167`
**Probleme** : `EvaluateSwap()` fait `grid.SwapTiles(posA, posB)` pour tester, puis revert. Mais si `FindRecipeMatches()` throw entre les deux, la grille reste corrompue.

**Solution** :
```csharp
private static bool EvaluateSwap(GridData grid, Vector2Int posA, Vector2Int posB, ...)
{
    grid.SwapTiles(posA, posB);
    try
    {
        // ... evaluation ...
        return result;
    }
    finally
    {
        grid.SwapTiles(posA, posB); // TOUJOURS revert
    }
}
```

**Agent** : `unity-gameplay-dev`
**Fichier a modifier** : `Scripts/Gameplay/OeilDeMamieEffect.cs`

---

### BUG-05 : DerniereChance — Race condition
**Fichier** : `DerniereChanceManager.cs:45-83`
**Probleme** : Si deux `OnFireExtinguished` arrivent dans le meme frame, les deux passent le check `IsAvailable`, le joueur obtient 2 rescues pour 1 item.

**Solution** :
```csharp
private static bool _isProcessingRescue = false;

public static bool UseRescue(FireGaugeManager fireGauge)
{
    if (_isProcessingRescue) return false; // Guard
    _isProcessingRescue = true;

    try
    {
        if (!IsAvailable) return false;
        bool consumed = InventoryManager.ConsumePowerUp(PowerUpType.DerniereChance);
        if (!consumed) return false;
        fireGauge.AddBoost(GameConstants.DERNIERE_CHANCE_FIRE_BOOST);
        return true;
    }
    finally
    {
        _isProcessingRescue = false;
    }
}
```

**Agent** : `unity-gameplay-dev`
**Fichier a modifier** : `Scripts/Gameplay/DerniereChanceManager.cs`

---

## 3. BUGS HAUTE PRIORITE

### BUG-06 : Pas d'annulation du mode targeting
**Fichiers** : `KitchenGameManager.cs:767-792`, `GridController.cs`
**Probleme** : Une fois le targeting lance (Pilon, Main de Mamie), pas de Cancel. Le joueur est piege.

**Solution** :
- Ajouter bouton "Annuler" visible pendant le targeting
- Timeout de 15s → auto-cancel
- `GridController.ExitTargetingMode()` restaure l'etat normal
- Refund: ne PAS decompter le use tant que le targeting n'est pas confirme

**Agent** : `unity-ui-expert` (bouton Cancel) + `unity-gameplay-dev` (timeout + logic)
**Fichiers a modifier** :
- `Scripts/Gameplay/GridController.cs` → ajouter `CancelTargeting()`, timeout coroutine
- `Scripts/Gameplay/KitchenGameManager.cs` → ne decompter uses qu'APRES targeting complete
- `Scripts/UI/PowerUpActivationUI.cs` → afficher bouton Cancel pendant targeting

---

### BUG-07 : Pas de rate-limiting sur le bouton d'activation
**Fichier** : `KitchenGameManager.cs` (OnPowerUpActivationButtonClicked)
**Probleme** : Double-tap peut activer 2 fois le meme power-up

**Solution** :
```csharp
private float _lastActivationTime = -1f;
private const float ACTIVATION_COOLDOWN = 0.5f;

public void OnPowerUpActivationButtonClicked()
{
    if (Time.time - _lastActivationTime < ACTIVATION_COOLDOWN) return;
    _lastActivationTime = Time.time;
    // ... activation logic
}
```

**Agent** : `unity-gameplay-dev`
**Fichier a modifier** : `Scripts/Gameplay/KitchenGameManager.cs`

---

### BUG-08 : OeilDeMamie ne trouve que le premier match
**Fichier** : `OeilDeMamieEffect.cs:170-182`
**Probleme** : S'arrete au premier match recette trouve, meme s'il y en a un meilleur ailleurs.

**Solution** : Evaluer TOUS les swaps, scorer chacun, retourner le meilleur.
```csharp
// Score = nombre d'ingredients dans le match * bonus cascade
// Priorite : match recette > match cascade > match simple
int score = isRecipeMatch ? 100 : matchCount;
if (score > bestScore)
{
    bestScore = score;
    bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
}
```

**Agent** : `unity-gameplay-dev`
**Fichier a modifier** : `Scripts/Gameplay/OeilDeMamieEffect.cs`

---

### BUG-09 : Factory retourne null pour type inconnu
**Fichier** : `PowerUpFactory.cs:29`
**Probleme** : `default => null` cree des NullReferenceException silencieuses

**Solution** :
```csharp
_ => throw new System.ArgumentException($"Unknown PowerUpType: {type}")
```

**Agent** : `unity-core-architect`
**Fichiers a modifier** :
- `Scripts/Gameplay/PowerUpFactory.cs`
- `Scripts/Gameplay/LegendaryEffectFactory.cs`

---

## 4. VFX & SFX — Le Gros Manque

**Constat** : AUCUN power-up n'a de feedback visuel ou sonore. Les events `PowerUpActivatedEvent` et `LegendaryActivatedEvent` sont publies mais personne ne les ecoute.

### 4.1 Systeme VFX a creer

**Nouveau fichier** : `Scripts/VFX/PowerUpVFXController.cs`

Ce controller s'abonne aux events et joue les effets :

| Power-Up | VFX Activation | VFX Effet | Duree |
|----------|---------------|-----------|-------|
| Pousse-Pousse | Flash vert sur timer budget | Particules "+5s" fly-in | 0.8s |
| Allume-Feu | Flamme qui grandit sur la jauge | Pulse orange sur jauge feu | 1.0s |
| Sablier | Sablier doree qui tourne | "+15" fly-in sur jauge | 0.8s |
| Panier d'Avance | Panier qui se remplit | Ingredients fly-in vers basket | 1.2s |
| Melangeur | Tourbillon sur la grille | Toutes les tuiles tournent 360° | 0.6s |
| Oeil de Mamie | Oeil qui cligne | Pulse glow sur les 2 tuiles suggerees | 3.0s |
| Pilon | Pilon qui descend (smash) | Explosion de particules sur la tuile | 0.5s |
| Main de Mamie | Main geante qui attrape | Arc lumineux entre les 2 tuiles, swap anime | 0.8s |
| Derniere Chance | Ecran rouge → vert | Phoenix/flamme qui remonte la jauge | 1.5s |
| Adjovan | Etoile magique | Tile wildcard brille/pulse en continu | Loop |
| Kankankan | Eclairs autour de la jauge feu | Aura doree x3 sur compteur plats | 20s loop |
| Sel du Village | Sel qui tombe | Badge x2 lumineux sur compteur | 15s loop |

### 4.2 Systeme SFX a creer

**Nouveau fichier** : `Scripts/Audio/PowerUpSFXController.cs`

| Power-Up | SFX Activation | SFX Loop |
|----------|---------------|----------|
| Pousse-Pousse | "ding" positif | — |
| Allume-Feu | "whoosh" flamme | — |
| Sablier | Sable qui coule | — |
| Panier d'Avance | "plop plop plop" (ingredients) | — |
| Melangeur | "whoooosh" tourbillon | — |
| Oeil de Mamie | "twinkle" magique | Pulse sonore douce 3s |
| Pilon | "BAM!" impact lourd | — |
| Main de Mamie | "swoosh" + "click" swap | — |
| Derniere Chance | Heartbeat → fanfare courte | — |
| Adjovan | Chime mystique | Hum leger en loop |
| Kankankan | Tonnerre + power-up jingle | Grondement sourd 20s |
| Sel du Village | Pluie de sel (pshhhh) | Shimmer ambiant 15s |

### 4.3 Animations DOTween pour le HUD

| Element | Animation |
|---------|-----------|
| Badge compteur | Punch scale quand decrement (1.3x → 1.0x en 0.2s) |
| Slot power-up | Glow pulse quand pret a utiliser |
| Slot deplete | Fade to grey + shake (0.3s) |
| Bouton activation | Bounce quand tap (0.15s) |
| Timer legendaire | Barre qui diminue avec couleur gradient (vert → orange → rouge) |

**Agent** : `unity-ui-expert` (DOTween HUD) + `unity-audio-engineer` (SFX)
**Fichiers a creer** :
- `Scripts/VFX/PowerUpVFXController.cs`
- `Scripts/Audio/PowerUpSFXController.cs`
- `Resources/VFX/PowerUp/` (prefabs particules)
- `Resources/Audio/SFX/PowerUps/` (clips audio)

---

## 5. UX & POLISH

### UX-01 : Feedback quand activation echoue
**Probleme** : Si Oeil de Mamie ne trouve aucun move ou Melangeur n'a pas assez de tuiles, RIEN ne se passe. Le joueur pense que le jeu a plante.

**Solution** :
- Toast/notification in-game : "Aucun coup disponible !" / "Pas assez de tuiles"
- NE PAS consommer le use si l'activation echoue
- Ajouter un event `PowerUpActivationFailedEvent` avec la raison

**Agent** : `unity-ui-expert`
**Fichiers a modifier** :
- `Scripts/Gameplay/OeilDeMamieEffect.cs` — publier event echec
- `Scripts/Gameplay/MelangeurEffect.cs` — publier event echec
- `Scripts/UI/` — nouveau `ToastNotificationUI.cs` (reutilisable)

---

### UX-02 : Indicateur visuel du mode targeting
**Probleme** : Quand le joueur active Pilon ou Main de Mamie, rien ne lui dit qu'il doit taper sur une tuile.

**Solution** :
- Overlay semi-transparent sur la grille
- Texte : "Choisis une tuile" (Pilon) / "Choisis 2 tuiles" (Main de Mamie)
- Tuiles selectionnables ont un glow/pulse
- Tuile selectionnee a un highlight fort
- Bouton "Annuler" en bas

**Agent** : `unity-ui-expert`
**Fichiers a creer** :
- `Scripts/UI/TargetingOverlayUI.cs`
**Fichiers a modifier** :
- `Scripts/Gameplay/GridController.cs` — activer overlay en mode targeting

---

### UX-03 : Passifs sans badge dans le HUD
**Fichier** : `PowerUpSlotView.cs:184-202`
**Probleme** : Les power-ups passifs n'ont pas de badge "1x" → le joueur ne sait pas si c'est actif.

**Solution** : Ajouter un petit badge "Actif" en vert ou une icone checkmark sur le slot passif apres application.

**Agent** : `unity-ui-expert`
**Fichier a modifier** : `Scripts/UI/PowerUpSlotView.cs`

---

### UX-04 : Derniere Chance — popup trop brusque
**Probleme** : Le popup apparait instantanement quand le feu s'eteint. Pas de transition emotionnelle.

**Solution** :
1. Ecran qui s'assombrit lentement (0.5s)
2. Heartbeat SFX
3. Flash rouge sur les bords
4. PUIS popup slide-in depuis le bas
5. Vibration haptic (si supporte)

**Agent** : `unity-ui-expert` + `unity-audio-engineer`

---

### UX-05 : Tooltip dans l'ecran de selection
**Probleme** : L'ecran de selection pre-stage montre les power-ups mais les descriptions sont statiques.

**Amelioration** :
- Ajouter info contextuelle : "Recommande pour ce niveau" si le niveau est difficile
- Ajouter compteur d'inventaire plus visible
- Griser + cadenas avec "Niveau X" pour les non-debloques (deja prevu mais verifier implementation)

**Agent** : `unity-ui-expert`
**Fichier a modifier** : `Scripts/UI/PowerUpSelectionUI.cs`

---

## 6. REFACTORING & BEST PRACTICES

### REF-01 : Remplacer SendMessage par events/interfaces
**Fichiers** : `KitchenGameManager.cs`, `MarketGameManager.cs`, `PowerUpActivationUI.cs`
**Probleme** : `SendMessage()` casse le typage, empeche le refactoring, et cree des bugs silencieux.

**Solution** : Utiliser le systeme `GameEvents` deja en place.
```csharp
// Au lieu de:
_recipeTrackerUIObject.SendMessage("InitializeFromManager", ...);

// Faire:
GameEvents.Publish(new GameEvents.RecipeTrackerInitEvent { ... });
```

**Agent** : `unity-core-architect`

---

### REF-02 : Injection de dependances pour les effets
**Probleme** : Les effets acceent au context directement, impossible a tester unitairement.

**Solution** : Le `PowerUpContext` devient l'unique point d'entree. Ajouter des interfaces pour chaque dependance.
```csharp
public interface IGridDataProvider { GridData GridData { get; } }
public interface IFireGaugeProvider { void AddBoost(float amount); void PauseFire(); void ResumeFire(); }
public interface IDishTrackerProvider { void AddMultiplier(string source, float value); void RemoveMultiplier(string source); }
```

**Agent** : `unity-core-architect`

---

### REF-03 : Standardiser le logging
**Probleme** : Formats de log inconsistants entre les fichiers.

**Solution** : Pattern unifie `[ClassName.MethodName] Message` + niveaux corrects :
- `Debug.Log` → info normale
- `Debug.LogWarning` → situation inattendue mais geree
- `Debug.LogError` → erreur qui va impacter le gameplay

**Agent** : `unity-qa-tooling` (audit) + chaque agent dans ses fichiers

---

### REF-04 : Organiser GameConstants en sous-classes
**Probleme** : Toutes les constantes power-up sont en vrac dans GameConstants.cs (853 lignes).

**Solution** :
```csharp
public static class GameConstants
{
    public static class PowerUps
    {
        public static class Costs { ... }
        public static class Effects { ... }
        public static class Durations { ... }
    }
}
```

**Agent** : `unity-core-architect`
**Fichier a modifier** : `Scripts/Utils/GameConstants.cs`

---

## 7. PERFORMANCE — Budget Phones

### PERF-01 : OeilDeMamie O(n^2 * m) trop lent
**Fichier** : `OeilDeMamieEffect.cs:95-123`
**Probleme** : Scan de 56 positions × 2 directions × match detection = potentiellement 112 evaluations completes. Sur Tecno Spark 10, frame drop visible.

**Solution** :
- Early exit apres le premier match recette OPTIMAL (score > seuil)
- Limiter a 50 evaluations max
- Executer en coroutine si > 30 evaluations
- Cache le resultat pour 0.5s (si grille n'a pas change)

**Agent** : `unity-gameplay-dev`

---

### PERF-02 : Allocations GC dans MelangeurEffect
**Fichier** : `MelangeurEffect.cs:57-58`
**Probleme** : 2 `new List<>` a chaque activation → GC pressure sur phones budget.

**Solution** : Pre-allouer des arrays statiques (taille max = 56 pour 7x8).
```csharp
private static readonly TileType[] _shuffleBuffer = new TileType[56];
private static readonly Vector2Int[] _positionBuffer = new Vector2Int[56];
```

**Agent** : `unity-gameplay-dev`

---

### PERF-03 : Adjovan placement naif
**Fichier** : `AdjovanEffect.cs:86-109`
**Probleme** : Prend la premiere case filler en row-major, pas la plus strategique.

**Solution** (optionnel, low priority) : Scorer chaque position filler → placer le wildcard la ou il maximise les possibilites de match recette.

**Agent** : `unity-gameplay-dev` (si temps disponible)

---

## 8. NOUVELLES FEATURES

### FEAT-01 : Systeme de combo power-up
**Concept** : Si le joueur equipe des power-ups complementaires, bonus affiche.
- Allume-Feu + Sablier = "Combo Feu" : +5 feu supplementaire
- Kankankan + Pilon = "Combo Destruction" : Pilon detruit en 3x3 au lieu de 1 tile

**Implementation** :
```csharp
// Scripts/Gameplay/PowerUpComboDetector.cs
public static class PowerUpComboDetector
{
    public static PowerUpCombo DetectCombo(PowerUpType powerUp, LegendaryIngredientType legendary)
    {
        // Return combo if found, null otherwise
    }
}
```

**Agent** : `unity-gameplay-dev` + `unity-data-economy`

---

### FEAT-02 : Achat legendaires dans le shop
**Probleme** : Le code UI de selection a un TODO pour l'achat des legendaires (Sprint 9).

**Solution** :
- Ajouter methode `PurchaseLegendary(type)` dans `InventoryManager`
- Prix : Adjovan = 100, Kankankan = 150, Sel du Village = 120
- Ajouter constantes dans `GameConstants.PowerUps.Costs`

**Agent** : `unity-data-economy`
**Fichiers a modifier** :
- `Scripts/Economy/InventoryManager.cs`
- `Scripts/UI/PowerUpSelectionUI.cs`
- `Scripts/Utils/GameConstants.cs`

---

### FEAT-03 : Analytics power-up
**Concept** : Tracker quels power-ups sont utilises, achetes, quand ils echouent.

**Events a tracker** :
- `powerup_equipped` (type, level, stage)
- `powerup_activated` (type, success, level, stage, remaining_uses)
- `powerup_purchased` (type, cost, balance_after)
- `powerup_activation_failed` (type, reason, level)
- `legendary_activated` (type, duration)
- `derniere_chance_used` (level, fire_after)
- `derniere_chance_declined` (level)

**Agent** : `unity-data-economy`
**Fichier a creer** : `Scripts/Analytics/PowerUpAnalytics.cs`

---

### FEAT-04 : Tutorial in-context pour premier usage
**Concept** : La premiere fois qu'un joueur utilise un power-up actif dans un niveau, mini-tutoriel overlay.
- Fleche pointant vers le bouton
- "Appuie ici pour activer le Pilon"
- "Maintenant, choisis une tuile a detruire"
- Se desactive apres le premier usage reussi

**Agent** : `unity-ui-expert`
**Fichier a creer** : `Scripts/UI/PowerUpFirstUseTutorial.cs`

---

## 9. PLAN D'EXECUTION PAR AGENT

### Phase 1 — Bugs Critiques (Priorite maximale)

#### Agent `unity-gameplay-dev`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | BUG-01 : Fix multiplicateur stacking | DishProductionTracker, KankankanEffect, SelDuVillageEffect | Important |
| 2 | BUG-04 : try-finally dans EvaluateSwap | OeilDeMamieEffect.cs | Rapide |
| 3 | BUG-05 : Guard concurrency DerniereChance | DerniereChanceManager.cs | Rapide |
| 4 | BUG-07 : Rate-limiting activation | KitchenGameManager.cs | Rapide |
| 5 | BUG-08 : OeilDeMamie trouver le MEILLEUR match | OeilDeMamieEffect.cs | Moyen |

#### Agent `unity-ui-expert`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | BUG-02 : Unifier compteur uses (source unique) | PowerUpActivationUI, PowerUpSlotsHUD | Moyen |
| 2 | BUG-06 : Bouton Cancel targeting + overlay | PowerUpActivationUI, nouveau TargetingOverlayUI | Moyen |
| 3 | UX-01 : Toast notification echec activation | Nouveau ToastNotificationUI | Moyen |
| 4 | UX-02 : Overlay mode targeting | Nouveau TargetingOverlayUI | Moyen |
| 5 | UX-03 : Badge "Actif" pour passifs | PowerUpSlotView | Rapide |

#### Agent `unity-core-architect`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | BUG-03 : Validation PowerUpContext | PowerUpContext, KitchenGameManager, MarketGameManager | Moyen |
| 2 | BUG-09 : Factory throw au lieu de null | PowerUpFactory, LegendaryEffectFactory | Rapide |
| 3 | REF-01 : Remplacer SendMessage | KitchenGameManager, MarketGameManager | Important |

---

### Phase 2 — VFX, SFX, Polish

#### Agent `unity-ui-expert`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 6 | VFX : DOTween animations HUD | PowerUpSlotView, PowerUpActivationUI | Moyen |
| 7 | VFX : PowerUpVFXController | Nouveau fichier + prefabs | Important |
| 8 | UX-04 : Derniere Chance transition emotionnelle | DerniereChancePopupUI | Moyen |
| 9 | UX-05 : Tooltip selection contextuelle | PowerUpSelectionUI | Moyen |
| 10 | FEAT-04 : Tutorial premier usage | Nouveau PowerUpFirstUseTutorial | Moyen |

#### Agent `unity-audio-engineer`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | SFX : PowerUpSFXController | Nouveau fichier | Important |
| 2 | SFX : 12 clips d'activation | Resources/Audio/SFX/PowerUps/ | Important |
| 3 | SFX : Loops legendaires (Kankankan 20s, Sel 15s) | Clips loop | Moyen |
| 4 | SFX : Derniere Chance heartbeat → fanfare | Clip sequence | Moyen |

---

### Phase 3 — Refactoring, Performance, Features

#### Agent `unity-core-architect`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 4 | REF-02 : Interfaces DI pour les effets | Nouveaux interfaces, PowerUpContext | Important |
| 5 | REF-04 : Reorganiser GameConstants | GameConstants.cs | Moyen |

#### Agent `unity-gameplay-dev`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 6 | PERF-01 : Optimiser OeilDeMamie | OeilDeMamieEffect.cs | Moyen |
| 7 | PERF-02 : Pre-allouer buffers Melangeur | MelangeurEffect.cs | Rapide |
| 8 | FEAT-01 : Combo power-up (si temps) | Nouveau PowerUpComboDetector.cs | Important |

#### Agent `unity-data-economy`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | FEAT-02 : Achat legendaires | InventoryManager, PowerUpSelectionUI, GameConstants | Moyen |
| 2 | FEAT-03 : Analytics power-up | Nouveau PowerUpAnalytics.cs | Moyen |

#### Agent `unity-qa-tooling`
| # | Tache | Fichiers | Estimation |
|---|-------|----------|------------|
| 1 | REF-03 : Audit logging standardise | Tous les fichiers power-up | Moyen |
| 2 | Tests unitaires : multiplicateur stacking | Nouveau test | Moyen |
| 3 | Tests unitaires : DerniereChance guard | Nouveau test | Rapide |
| 4 | Tests unitaires : PowerUpFactory exceptions | Nouveau test | Rapide |
| 5 | Tests integration : flow selection → activation → decompte | Nouveau test PlayMode | Important |

---

## 10. CHECKLIST FINALE

### Pre-release power-up
- [ ] BUG-01 : Multiplicateur stacking fonctionne (Kankankan 3x + Sel 2x = 6x)
- [ ] BUG-02 : Compteur uses unique, HUD et bouton synchronises
- [ ] BUG-03 : PowerUpContext valide avant activation
- [ ] BUG-04 : try-finally sur EvaluateSwap
- [ ] BUG-05 : DerniereChance guard anti-double
- [ ] BUG-06 : Cancel targeting fonctionne
- [ ] BUG-07 : Pas de double-activation possible
- [ ] BUG-08 : OeilDeMamie trouve le meilleur match
- [ ] BUG-09 : Factory throw sur type inconnu
- [ ] VFX : Chaque power-up a un feedback visuel a l'activation
- [ ] SFX : Chaque power-up a un son a l'activation
- [ ] UX : Toast affiche quand activation echoue
- [ ] UX : Mode targeting a overlay + bouton Cancel
- [ ] UX : Passifs ont badge "Actif" dans HUD
- [ ] PERF : OeilDeMamie < 16ms sur Tecno Spark 10
- [ ] PERF : MelangeurEffect zero-alloc
- [ ] TEST : Tests unitaires pour bugs critiques
- [ ] TEST : Test integration flow complet
- [ ] ANALYTICS : Events trackes pour chaque action power-up
- [ ] LEGENDAIRES : Achat possible dans le shop

### Definition of Done
Chaque power-up doit avoir :
1. Mecanique fonctionnelle et testee
2. Decompte correct (source unique de verite)
3. VFX d'activation
4. SFX d'activation
5. Feedback d'echec (toast)
6. Attribution initiale definie
7. Achetable dans le shop
8. Test unitaire couvrant les edge cases
9. Analytics event publie
10. Performance < 16ms sur device cible

---

## FICHIERS A CREER (Resume)

| Fichier | Agent | Phase |
|---------|-------|-------|
| `Scripts/VFX/PowerUpVFXController.cs` | unity-ui-expert | 2 |
| `Scripts/Audio/PowerUpSFXController.cs` | unity-audio-engineer | 2 |
| `Scripts/UI/TargetingOverlayUI.cs` | unity-ui-expert | 1 |
| `Scripts/UI/ToastNotificationUI.cs` | unity-ui-expert | 1 |
| `Scripts/UI/PowerUpFirstUseTutorial.cs` | unity-ui-expert | 2 |
| `Scripts/Analytics/PowerUpAnalytics.cs` | unity-data-economy | 3 |
| `Scripts/Gameplay/PowerUpComboDetector.cs` | unity-gameplay-dev | 3 |

## FICHIERS A MODIFIER (Resume)

| Fichier | Bugs fixes | Agent principal |
|---------|-----------|-----------------|
| `DishProductionTracker.cs` | BUG-01 | unity-gameplay-dev |
| `KankankanEffect.cs` | BUG-01 | unity-gameplay-dev |
| `SelDuVillageEffect.cs` | BUG-01 | unity-gameplay-dev |
| `OeilDeMamieEffect.cs` | BUG-04, BUG-08 | unity-gameplay-dev |
| `DerniereChanceManager.cs` | BUG-05 | unity-gameplay-dev |
| `KitchenGameManager.cs` | BUG-03, BUG-07, REF-01 | unity-core-architect + gameplay |
| `MarketGameManager.cs` | BUG-03, REF-01 | unity-core-architect |
| `PowerUpContext.cs` | BUG-03 | unity-core-architect |
| `PowerUpFactory.cs` | BUG-09 | unity-core-architect |
| `LegendaryEffectFactory.cs` | BUG-09 | unity-core-architect |
| `PowerUpActivationUI.cs` | BUG-02, BUG-06 | unity-ui-expert |
| `PowerUpSlotsHUD.cs` | BUG-02 | unity-ui-expert |
| `PowerUpSlotView.cs` | UX-03 | unity-ui-expert |
| `PowerUpSelectionUI.cs` | UX-05, FEAT-02 | unity-ui-expert + data |
| `DerniereChancePopupUI.cs` | UX-04 | unity-ui-expert |
| `GridController.cs` | BUG-06 | unity-gameplay-dev |
| `InventoryManager.cs` | FEAT-02 | unity-data-economy |
| `GameConstants.cs` | REF-04, FEAT-02 | unity-core-architect |
| `MelangeurEffect.cs` | PERF-02 | unity-gameplay-dev |
