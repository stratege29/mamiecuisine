# Sprint Power-Up System — Acquisition, Progression & Tutoriel

## 1. VISION

Le joueur decouvre les power-ups un par un, naturellement, en les gagnant apres ses premieres victoires. Chaque gain est un moment de tutoriel : on explique le power-up, on le met dans l'inventaire, et au niveau suivant le joueur peut l'equiper. Les premiers niveaux sont genereux pour creer l'habitude, puis l'economie se stabilise.

**Principe cle** : Le joueur ne doit jamais etre submerge. Il apprend 1 power-up a la fois, dans un ordre pedagogique.

---

## 2. KIT DE DEMARRAGE

### A la premiere connexion
| Item | Quantite | Raison |
|------|----------|--------|
| Oeil de Mamie | 1 | Le plus simple a comprendre (hint visuel) |
| Cauris | 500 | Welcome gift (deja dans GameConstants) |

C'est tout. Le reste est gagne en jouant.

---

## 3. ORDRE DE DECOUVERTE DES POWER-UPS

Les power-ups sont introduits dans un ordre pedagogique, du plus simple au plus strategique :

| Ordre | Power-up | Deblocage | Tutoriel |
|-------|----------|-----------|----------|
| 1 | **Oeil de Mamie** | Kit demarrage (niveau 1) | "Appuie ici pour voir le meilleur coup" |
| 2 | **Pousse-pousse** | Victoire niveau 2 | "Tu gagnes un Pousse-pousse ! +5s de budget au marche" |
| 3 | **Allume-feu** | Victoire niveau 3 | "Tu gagnes un Allume-feu ! Le feu demarre plus fort en cuisine" |
| 4 | **Sablier** | Victoire niveau 5 | "Le Sablier booste ton feu de +15 au debut" |
| 5 | **Melangeur** | Victoire niveau 7 | "Le Melangeur melange toutes les tuiles. Utile quand tu es bloque !" |
| 6 | **Panier d'Avance** | Victoire niveau 10 | "Tu commences le marche avec des ingredients deja collectes" |
| 7 | **Pilon** | Victoire niveau 13 | "Le Pilon detruit la tuile de ton choix" |
| 8 | **Main de Mamie** | Victoire niveau 16 | "Echange 2 tuiles librement. Puissant !" |
| 9 | **Derniere Chance** | Victoire niveau 20 | "Si le feu s'eteint, Derniere Chance te sauve !" |

### Legendaires (rares, pas dans la progression normale)
| Legendaire | Source | Premiere apparition |
|------------|--------|---------------------|
| Adjovan | Recompense quotidienne jour 7 | ~1 semaine |
| Kankankan | Event special / Shop | Sprint 18 |
| Sel du Village | Victoire Mamie Challenge 3 etoiles | Quand debloque |

---

## 4. SYSTEME DE RECOMPENSES POST-STAGE

### 4.1 Recompense de victoire (Victory Rewards)

A chaque victoire de niveau, le joueur recoit des recompenses selon ses etoiles :

| Etoiles | Cauris | Power-up | Condition |
|---------|--------|----------|-----------|
| 1 etoile | 30 | — | Victoire minimale |
| 2 etoiles | 50 | — | Bonne performance |
| 3 etoiles | 50 | 1x power-up | Premiere fois 3 etoiles sur ce niveau |

**Regle power-up 3 etoiles** : le power-up offert est choisi dans un pool base sur la progression :
- Niveaux 1-10 : Oeil de Mamie, Pousse-pousse, Allume-feu (les basiques)
- Niveaux 11-20 : Sablier, Melangeur, Panier d'Avance (les intermediaires)
- Niveaux 21+ : Pilon, Main de Mamie, Derniere Chance (les avances)

**Important** : seulement la PREMIERE fois qu'on obtient 3 etoiles. Le replay donne 30 cauris, pas de power-up.

### 4.2 Recompense de progression (Milestone Unlocks)

Quand le joueur atteint un niveau-cle pour la premiere fois, il recoit un power-up specifique (section 3 ci-dessus). Ceci est distinct de la recompense de victoire — c'est un bonus additionnel avec popup de tutoriel.

```
[Victoire niveau 5]
  → Reward screen: "50 cauris + 1 etoile bonus"
  → Puis popup special: "NOUVEAU ! Tu debloques le Sablier !"
    → Explication illustree du power-up
    → "1x Sablier ajoute a ton inventaire"
    → Bouton "Compris !"
```

### 4.3 Recompenses quotidiennes (deja en place, a ajuster)

| Jour | Cauris | Power-up | Legendaire |
|------|--------|----------|------------|
| 1 | 25 | — | — |
| 2 | 35 | — | — |
| 3 | 50 | — | — |
| 4 | 50 | 1x Oeil de Mamie | — |
| 5 | 75 | — | — |
| 6 | 75 | 1x Melangeur | — |
| 7 | 100 | — | 1x aleatoire |

*(Inchange par rapport a l'existant — deja bien equilibre)*

### 4.4 Pub rewardee (AdManager — deja code)

- Apres une defaite : "Regarde une pub pour 1x power-up aleatoire"
- Depuis le shop : "Pub pour 50 cauris"
- Cooldown : max 5 pubs rewardees par jour

### 4.5 Coffre gratuit (nouveau — timer)

- Timer de 4 heures
- Donne 1x power-up aleatoire parmi ceux debloques
- Le joueur doit revenir dans l'app pour ouvrir
- Retention tool classique des F2P

---

## 5. DONNEES TECHNIQUES

### 5.1 Nouveau fichier : `PowerUpProgressionData`

ScriptableObject definissant l'ordre de deblocage et les pools de recompenses.

```csharp
// Scripts/Data/SO_PowerUpProgression.cs
[CreateAssetMenu(fileName = "PowerUpProgression", menuName = "MamieCuisine/PowerUp Progression")]
public class SO_PowerUpProgression : ScriptableObject
{
    [Serializable]
    public class MilestoneReward
    {
        public int levelNumber;           // Niveau requis (victoire)
        public PowerUpType powerUpType;   // Power-up offert
        public string tutorialTitleFR;    // "NOUVEAU ! Le Pilon"
        public string tutorialDescFR;     // "Detruit 1 tuile de ton choix"
    }

    public MilestoneReward[] milestones;  // 9 entries (1 par power-up)

    [Serializable]
    public class VictoryPool
    {
        public int minLevel;
        public int maxLevel;
        public PowerUpType[] pool;        // Power-ups possibles en recompense 3 etoiles
    }

    public VictoryPool[] victoryPools;    // 3 tiers
}
```

### 5.2 Nouveau manager : `PowerUpRewardManager`

```csharp
// Scripts/Economy/PowerUpRewardManager.cs
public class PowerUpRewardManager : MonoBehaviour
{
    [SerializeField] SO_PowerUpProgression _progression;

    // Appele par LevelFlowManager apres une victoire
    public RewardResult ProcessVictoryRewards(int levelNumber, int stars, bool isFirstClear, bool isFirst3Stars)
    {
        var result = new RewardResult();

        // 1. Cauris de base (deja gere par LevelScoreManager)
        // result.cauris = stars >= 3 ? 50 : stars >= 2 ? 50 : 30;

        // 2. Milestone unlock (premiere victoire sur ce niveau specifique)
        if (isFirstClear)
        {
            var milestone = FindMilestone(levelNumber);
            if (milestone != null)
            {
                InventoryManager.GrantPowerUp(milestone.powerUpType);
                result.milestoneUnlock = milestone;
            }
        }

        // 3. Recompense 3 etoiles (premiere fois seulement)
        if (stars >= 3 && isFirst3Stars)
        {
            var pool = FindVictoryPool(levelNumber);
            if (pool != null && pool.pool.Length > 0)
            {
                var randomType = pool.pool[Random.Range(0, pool.pool.Length)];
                InventoryManager.GrantPowerUp(randomType);
                result.bonusPowerUp = randomType;
            }
        }

        return result;
    }
}
```

### 5.3 Nouveau fichier : `FreeChestManager`

```csharp
// Scripts/Economy/FreeChestManager.cs
public static class FreeChestManager
{
    private const string CHEST_TIMER_KEY = "FreeChestNextTime";
    private const float CHEST_COOLDOWN_HOURS = 4f;

    public static bool IsChestReady()
    public static TimeSpan GetTimeRemaining()
    public static PowerUpType OpenChest()          // Grant + reset timer
    public static PowerUpType[] GetUnlockedPool()  // Basé sur progression
}
```

### 5.4 Nouveau UI : `PowerUpUnlockPopupUI`

Popup tutoriel qui apparait quand un nouveau power-up est debloque.

```
┌─────────────────────────────────┐
│        NOUVEAU POWER-UP !       │
│                                 │
│         [Icone 128x128]        │
│                                 │
│          LE PILON               │
│                                 │
│   Detruit 1 tuile de ton       │
│   choix. Tap sur une tuile     │
│   pour la detruire !            │
│                                 │
│   1x ajoute a ton inventaire   │
│                                 │
│        [ Compris ! ]            │
└─────────────────────────────────┘
```

### 5.5 Suivi de progression : `PlayerProgressionTracker`

Stocke quels milestones ont ete atteints (pour ne pas re-offrir).

```csharp
// Ajout dans PlayerPrefs ou PlayerProgress existant
{
    "unlockedMilestones": [1, 2, 3, 5],  // niveaux deja recompenses
    "first3Stars": [1, 2, 4],             // niveaux avec 3 etoiles obtenues
    "highestLevelCleared": 7
}
```

---

## 6. MODIFICATIONS FICHIERS EXISTANTS

### LevelFlowManager.cs
- Dans `OnKitchenEnded()` / victoire : appeler `PowerUpRewardManager.ProcessVictoryRewards()`
- Afficher `PowerUpUnlockPopupUI` si milestone atteint
- Puis afficher l'ecran de victoire normal

### InventoryManager.cs
- Ajouter `GrantStarterKit()` : appele une seule fois au premier lancement
- Verifie flag `PlayerPrefs "StarterKitGranted"`

### GameConstants.cs
- Ajouter constantes :
  ```csharp
  public const int STARTER_KIT_OEIL_DE_MAMIE = 1;
  public const float FREE_CHEST_COOLDOWN_HOURS = 4f;
  public const int MAX_REWARDED_ADS_PER_DAY = 5;
  ```

### PowerUpSelectionUI.cs
- Griser les power-ups non encore debloques (milestone non atteint)
- Ajouter tooltip "Termine le niveau X pour debloquer"
- Derniere Chance reste visible mais achete uniquement, pas equipe (systeme special)

---

## 7. FLUX JOUEUR COMPLET

### Premier lancement
```
Premiere ouverture
  → Welcome gift: 500 cauris
  → Starter kit: 1x Oeil de Mamie
  → Popup: "Bienvenue ! Tu recois 1 Oeil de Mamie pour t'aider"
  → Niveau 1 (tutoriel)
```

### Niveaux 1-5 (apprentissage genereux)
```
Niveau 1: Tutoriel basique (pas de power-up requis)
  → Victoire: deblocage Oeil de Mamie explique (deja dans inventaire)

Niveau 2: Premier vrai match
  → Victoire: MILESTONE → 1x Pousse-pousse + popup tutoriel
  → Si 3 etoiles: +1 power-up basique bonus

Niveau 3: Introduction cuisine
  → Victoire: MILESTONE → 1x Allume-feu + popup tutoriel

Niveau 5: Difficulte augmente legerement
  → Victoire: MILESTONE → 1x Sablier + popup tutoriel
```

### Niveaux 5-20 (economie normale)
```
Le joueur a maintenant 4 power-ups debloques.
Il gagne ~50 cauris par niveau → peut acheter 1 power-up tous les 1-2 niveaux.
Les milestones continuent a offrir de nouveaux types.
Les 3 etoiles offrent des bonus ponctuels.
```

### Niveaux 20+ (economie mature)
```
Tous les 9 power-ups debloques.
Le joueur choisit strategiquement quel power-up equiper.
Les legendaires commencent a apparaitre (daily day 7, events).
Le coffre gratuit fournit un flux regulier de power-ups basiques.
```

---

## 8. EQUILIBRE ECONOMIQUE

### Gains moyens par session (20 min)
| Source | Cauris | Power-ups |
|--------|--------|-----------|
| 2-3 niveaux completes | 100-150 | 0-1 (si 3 etoiles) |
| Daily reward (si jour) | 25-100 | 0-1 (jours 4,6) |
| Coffre gratuit | — | 0-1 (si timer pret) |
| Pub rewardee (optionnel) | 50 | 0-1 |
| **Total session** | **175-350** | **0-3** |

### Depenses moyennes par session
| Depense | Cauris |
|---------|--------|
| 1 power-up equipe | 25-60 |
| Achat power-up bonus | 25-60 |
| **Total session** | **50-120** |

**Ratio gain/depense** : ~2:1 a 3:1 → le joueur accumule lentement, ce qui est sain pour la retention.

---

## 9. FICHIERS A CREER

| Fichier | Assembly | Description |
|---------|----------|-------------|
| `Scripts/Data/SO_PowerUpProgression.cs` | MamieCuisine.Data | ScriptableObject config des milestones |
| `Scripts/Economy/PowerUpRewardManager.cs` | MamieCuisine.Economy | Gere les recompenses post-victoire |
| `Scripts/Economy/FreeChestManager.cs` | MamieCuisine.Economy | Timer coffre gratuit |
| `Scripts/Economy/PlayerProgressionTracker.cs` | MamieCuisine.Economy | Track milestones atteints |
| `Scripts/UI/PowerUpUnlockPopupUI.cs` | MamieCuisine.UI | Popup tutoriel power-up |
| `Scripts/UI/FreeChestUI.cs` | MamieCuisine.UI | UI coffre dans le menu |
| `Assets/Data/PowerUpProgression.asset` | — | Instance SO avec les 9 milestones |

## 10. FICHIERS A MODIFIER

| Fichier | Modification |
|---------|-------------|
| `LevelFlowManager.cs` | Appeler PowerUpRewardManager apres victoire |
| `InventoryManager.cs` | GrantStarterKit() au premier lancement |
| `GameConstants.cs` | Nouvelles constantes (cooldown, limites) |
| `PowerUpSelectionUI.cs` | Griser power-ups non debloques |
| `GameEvents.cs` | Ajouter PowerUpUnlockedEvent, FreeChestReadyEvent |
| `MainMenuUI.cs` | Ajouter bouton coffre gratuit avec timer |

---

## 11. PRIORITE D'IMPLEMENTATION

### Phase 1 — Minimum Viable (critique)
1. `SO_PowerUpProgression` + asset avec les 9 milestones
2. `PlayerProgressionTracker` (track milestones + first 3 stars)
3. `PowerUpRewardManager` (milestone unlock + recompense 3 etoiles)
4. `InventoryManager.GrantStarterKit()` (1x Oeil de Mamie)
5. `PowerUpUnlockPopupUI` (popup tutoriel basique)
6. Integration dans `LevelFlowManager` (victoire → rewards → popup)
7. `PowerUpSelectionUI` : griser power-ups non debloques

### Phase 2 — Engagement
8. `FreeChestManager` + `FreeChestUI`
9. Integration pub rewardee post-defaite (offrir power-up)

### Phase 3 — Polish
10. Animations de gain (power-up fly-in, particules)
11. Notification push pour coffre gratuit
12. A/B testing des seuils de deblocage
