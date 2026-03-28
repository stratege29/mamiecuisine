# Audit Gameplay & Plan de Deploiement des Ameliorations
> Date: 2026-03-22 | Equipe: Panel d'experts gameplay addictif

---

## PARTIE 1 — ETAT ACTUEL DU GAMEPLAY (Post-Refactor)

### Changement majeur detecte: Suppression du mode Beverage

Le flow de jeu est desormais **Market → Kitchen → Victory/Defeat** (2 phases au lieu de 3).
- Tous les scripts Beverage ont ete supprimes (BeverageGameManager, BeverageGridController, FaucetController, LiquidLevelManager, RecipeTracker, IceCubeEffect, BeverageScoringManager, BeverageLiquidOverlay, BeverageGridAdapter)
- Les types Beverage retires de TileType.cs (Glacon, Souffle, 18 ingredients Bev*, 4 fillers Bev*)
- GameState.Beverage supprime
- LevelFlowManager: ~225 lignes retirees (flow Beverage, hostess pre-beverage, scoring beverage)
- SO_BeverageData.cs et SO_ContainerGridData.cs supprimes
- FlowState.Beverage retire de l'enum

### Impact sur le gameplay
- **Positif**: Flow plus court, moins de fatigue par niveau, focus sur le core Market+Kitchen
- **Negatif**: Perte de variete, perte d'un 3e acte qui creait de la tension narrative
- **Risque**: La boucle Market→Kitchen seule risque d'etre repetitive apres 20+ niveaux

### Architecture actuelle du flow

```
LevelSelection (Map)
  → PowerUpSelection (choix power-up + legendary)
    → Market (7x8, move-based, caisses, parasites, basket=24 items)
      → MarketRecap (resume panier)
        → Hostess Pre-Kitchen (commentaire Mamie sur qualite panier)
          → Kitchen (6x7, recipe match 3 differents, fire gauge, fillers)
            → Victory (score + etoiles + cauris)
            → Defeat (feu eteint / deadlock / no moves)
```

### Systemes gameplay actifs

| Systeme | Fichier | Etat |
|---------|---------|------|
| Market move-based | MarketGameManager.cs | Actif, Sprint 19 |
| Caisses obstacles | GridGenerator.PlaceCaisses | Actif, sante configurable |
| Parasites | GridGenerator.FillGridWithParasites | Actif, ratio 30% |
| Kitchen recipe match | RecipeMatchDetector | Actif, 3 ingredients differents |
| Fire gauge 5 zones | FireGaugeManager | Actif, decay progressif 3 phases |
| 5 fillers avec effets | FillerEffectManager | Actif (Charbon/Maggi/Piment/Eau/Ustensile) |
| Scoring centralize | ScoringManager | Actif, multiplicateurs empiles |
| Etoiles par performance | StageStarTracker | Actif, feu moyen + cascades x3 |
| Deadlock resolution | DeadlockResolver | Actif, 3 shuffles max |
| 9 power-ups | PowerUpFactory | Actif, activation par slot |
| 3 legendaries | LegendaryEffectFactory | Actif (Adjovan/Kankankan/SelDuVillage) |
| Mamie Challenges | MamieChallengeManager | Actif, 6 types |
| Specials (Elan/Tornade/Explosion) | SpecialTile | Actif, market only |
| Carte CI progression | WorldMapUI | Actif, 5 zones, 50 niveaux |

---

## PARTIE 2 — ANALYSE D'EXPERTS MISE A JOUR

### Expert 1: Game Designer Systemique — Retention

#### Forces consolidees
- Le flow 2-phases est plus rapide et moins fatigant → sessions plus accessibles
- Le market move-based (Sprint 19) est un upgrade majeur vs time-based: decisions strategiques, pas de stress temporel
- Les caisses + parasites ajoutent de la profondeur au market sans complexite cognitive
- 9 power-ups + 3 legendaries = forte customisation pre-partie

#### Problemes critiques de retention

**P1 (CRITIQUE) — Surcharge cognitive en cuisine**
- 3 ingredients recette + 5 fillers + specials (market) = 8-12 types visuels sur grille 6x7
- Le recipe match (3 DIFFERENTS alignes) demande un scan mental constant, contrairement au pattern matching passif du match-3 classique
- Impact: fatigue apres 2-3 niveaux, sessions courtes involontaires
- KPI affecte: D7 retention, session length

**P2 (CRITIQUE) — Absence de near-miss emotionnel**
- StageStarTracker calcule les etoiles en fin de partie (fire moyen + cascades x3)
- Le joueur ne voit pas en temps reel sa progression vers 2★/3★
- Pas de "j'etais a 95% des 3 etoiles!" → pas de "juste une partie de plus"
- KPI affecte: retry rate, D1 retention

**P3 (ELEVE) — Monotonie post-suppression Beverage**
- Le flow Market→Kitchen est le meme pour 50 niveaux
- Seuls 2 leviers de difficulte changent significativement: targetDishes et decayMultiplier
- Les Mamie Challenges ajoutent des contraintes, pas des mecaniques nouvelles
- KPI affecte: D14/D30 retention, level progression rate

**P4 (MOYEN) — Deadlock = frustration pure**
- 3 shuffles max puis defaite (DeadlockResolver.IsExhausted)
- Le joueur n'a aucun controle sur le deadlock = sentiment d'injustice
- Impact amplifie par la suppression du Beverage (pas de "rattrapage" possible)

### Expert 2: Psychologue du Flow — Fun

#### Courbe de flow actuelle

```
  FLOW    ┌─────────────┐
  ZONE    │  MARKET      │     ┌──KITCHEN──┐
          │ (decisions   │     │           │
  ────────│  strategiques│─────│ 0-30s=mou │────── t
          │  pace joueur)│     │30-60=ok   │
  ENNUI   └─────────────┘     │60+=stress │
                               └───────────┘
```

**Probleme**: La phase 1 du feu (0-30s, decay 0.6x) est trop molle. Le joueur n'entre pas en flow avant 30s.

**Probleme**: Input verrouille pendant cascades. Le code:
```csharp
// GridController.cs:373
_isAnimating = true;
_inputManager.IsLocked = true;
```
- Input queue max 3 swipes, mais l'input est LOCK pendant cascade processing
- Le joueur regarde passivement pendant 2-4s a chaque cascade
- C'est l'anti-flow

**Probleme**: Les animations sont trop longues pour un jeu mobile:
- SWAP_DURATION = 0.25s (correct)
- MATCH_DISAPPEAR_DURATION = 0.15s (ok)
- CASCADE_DELAY = 0.15s entre chaque cascade step
- PlaySwapSquashStretch = 0.45s (trop long, depasse le swap de 0.20s)
- Cascade x5 = ~2s d'attente passive minimum

#### Juice present vs manquant

| Element | Present | Qualite |
|---------|---------|---------|
| Squash/stretch swap | Oui (0.45s) | Trop long (reduire a 0.25s) |
| Shake swap invalide | Oui | OK |
| Land bounce gravity | Oui (PlayLandBounce) | OK |
| Screen shake cascade | Oui (SCREEN_SHAKE_SPECIAL=0.08, SCREEN_SHAKE_MEGA=0.15) | OK |
| Haptic feedback | Oui (HAPTIC_LIGHT/MEDIUM/HEAVY/MEGA) | OK |
| VFX particles match | Oui (VFX_MATCH_BURST_COUNT=10) | OK |
| DJAKOUADJO celebration | Oui (cascade x5+, 2.5s) | OK |
| Score popup flottant | Oui (SCORE_POPUP_DURATION=1.0s) | OK |
| Camera zoom cascade | Oui (VFX_CAMERA_ZOOM_AMOUNT=0.2) | OK |
| Elastic swap overshoot | Oui (SWAP_ELASTIC_OVERSHOOT=0.15) | OK |
| **Slow-motion dernier plat** | **NON** | Manquant |
| **Celebration 3 etoiles** | **NON** | Manquant |
| **Feedback feu dans la grille** | **NON** | Manquant critique |
| **Highlight paires proches** | **NON** | Manquant |

### Expert 3: Economiste de Jeu — Monetisation

#### Boucle economique actuelle
```
Market Budget (cauris) → Moves → Basket → Kitchen → Score → Etoiles → Cauris reward
   ^                                                                       |
   +--- Shop (IAP) ←────── Cauris ←── Daily Login ←── Credit Mamie ←──────+
```

**Force**: L'economie est bien construite:
- 1★=50%, 2★=80%, 3★=110% du cout du niveau → la 3e etoile est le seul moyen de profiter
- Credit Mamie (safety net) = excellent pour retention des joueurs en difficulte
- Free chest toutes les 4h = raison de revenir

**Faiblesse P5 (ELEVE)**: Le rescue (DerniereChance) est mal exploite:
- DERNIERE_CHANCE_FIRE_BOOST = 20f → trop genereux, pas besoin de payer souvent
- Pas d'info emotionnelle au moment de la defaite (plats produits, % completion, etc.)

**Faiblesse P6 (MOYEN)**: Pas de daily challenge ni d'evenement temporaire:
- Aucun mecanisme pour ramener le joueur chaque jour au-dela du daily login
- Les jeux competitors (Candy Crush, Royal Match) ont des events hebdomadaires

### Expert 4: Level Designer — Difficulte

#### Leviers de difficulte actuels

| Levier | Valeurs | Zones |
|--------|---------|-------|
| Moves market | 30/25/22/20/18 | Z1-Z5 |
| Caisses count | 0/2/4/5/6 | Z1-Z5 |
| Caisse health | 1 (default) / 2 (hard) | Variable |
| Parasites count | 0/1/1/2/2 types | Z1-Z5 |
| Parasite ratio | 30% fixe | Toutes |
| Target dishes | 5-10 | Par niveau |
| Fire decay multiplier | 1.2-2.5x | Par niveau |
| Fire start value | Configurable | Par niveau |
| Mamie challenge type | 6 types | Optionnel |

**Force**: Le Sprint 19 a significativement enrichi les leviers Market.

**P7 (ELEVE) — Leviers kitchen insuffisants pour 50 niveaux**
- En cuisine, seuls targetDishes et decayMultiplier varient
- Manquant:
  - Nombre d'ingredients actifs par recette (toujours 3, pourrait etre 2 ou 4)
  - Ratio fillers/ingredients dans la grille (KITCHEN_INGREDIENT_RARITY=0.20 fixe)
  - Types de fillers actifs (Ustensile ne fait rien, en retirer progressivement)
  - Taille de grille variable (toujours 6x7)
  - Nombre de charbon dans la grille initiale

**P8 (MOYEN) — Pas de niveaux "breather"**
- La difficulte monte lineairement sans pause gratification
- Tous les 5-6 niveaux, un niveau facile est necessaire

### Expert 5: UX Mobile — Jouabilite

**Force**: Le SWIPE_DEAD_ZONE est correctement configure a 5f points. Les tailles de tuile minimum sont definies (TILE_SIZE_MARKET_MIN=46pt, TILE_SIZE_KITCHEN_MIN=53pt).

**P9 (ELEVE) — Lisibilite 12+ types visuels**
- En cuisine: 3 ingredients + 5 fillers + specials + caisses = 12+ types
- Au-dela de 8-10, la discrimination visuelle rapide est compromise
- Sur Tecno Spark 10 (6.6"), les tuiles font ~8mm → en-dessous du minimum tactile Apple (9mm)

**P10 (MOYEN) — Feedback feu deconnecte de la grille**
- Le joueur fixe la grille, pas la jauge de feu
- La zone de feu change silencieusement (seul un event GameEvents est publie)
- Il faut integrer le feedback visuellement DANS la grille

---

## PARTIE 3 — PLAN DE DEPLOIEMENT

### Phase 1: Quick Wins (Sprint 20 — 2 semaines)
> Impact maximum, effort minimum. Aucun changement architectural.

#### 1.1 Reduire la surcharge cognitive cuisine [P1]
- **Action**: Limiter les fillers actifs par zone de difficulte
  - Zone 1-2: Charbon + Eau + Ustensile (3 fillers, visuellement simples)
  - Zone 3: +Maggi (4 fillers)
  - Zone 4-5: +Piment (5 fillers, tous actifs)
- **Fichier**: `KitchenGridGenerator.cs` → filtrer les fillers par zone
- **Config**: Ajouter `activeFillerTypes` dans `SO_LevelConfig.cs`
- **Effort**: 2-3h
- **KPI**: Session length +15%, D7 retention +5%

#### 1.2 Afficher les seuils d'etoiles en temps reel [P2]
- **Action**: Ajouter dans le KitchenHUD un indicateur visuel 1★/2★/3★ base sur le feu moyen courant
  - Lire `StageStarTracker.AverageFireValue` chaque frame
  - Afficher l'etoile cible en cours (doree si atteignable, grisee sinon)
  - Animation de pulse quand le joueur monte/descend de palier
- **Fichier**: `KitchenHudUI.cs` → ajouter StarProgressUI
- **Effort**: 4-6h
- **KPI**: Retry rate +20%, near-miss emotion

#### 1.3 Accelerer les animations [Flow]
- **Action**: Modifier `GameConstants.cs`:
  - `MATCH_DISAPPEAR_DURATION`: 0.15s → 0.10s
  - `CASCADE_DELAY`: 0.15s → 0.08s
  - PlaySwapSquashStretch duration: 0.45s → 0.25s (dans TileView.cs)
  - `GRAVITY_BOUNCE_DURATION`: 0.1s → 0.07s
- **Fichier**: `GameConstants.cs`, `TileView.cs`
- **Effort**: 1h
- **KPI**: Perceived speed +30%, flow state

#### 1.4 Durcir la phase 1 du feu [Flow]
- **Action**: Augmenter le decay phase 1 de 0.6x → 0.8x dans `FireGaugeManager.cs`
- **Effort**: 30min
- **KPI**: Engagement immediat, tension des les premieres secondes

#### 1.5 Feedback visuel du feu dans la grille [P10]
- **Action**: Ajouter un vignette/bordure coloree autour de la grille
  - Hot (66+): bordure doree/flamboyante (pulsante)
  - OK (33-66): pas de bordure
  - Cold (<20): bordure rouge clignotante + grille qui s'assombrit legerement
- **Fichier**: Nouveau composant `FireGridOverlay.cs` (image UI par-dessus la grille)
- **Effort**: 4-6h
- **KPI**: Awareness du feu sans quitter la grille des yeux

### Phase 2: Profondeur Strategique (Sprint 21 — 2 semaines)
> Ajouter de la variete et de la replayability.

#### 2.1 Leviers de difficulte kitchen [P7]
- **Action**: Etendre SO_LevelConfig avec:
  - `int ingredientCount` (2, 3, ou 4 ingredients par recette)
  - `float ingredientRarity` (override de KITCHEN_INGREDIENT_RARITY par niveau)
  - `TileType[] activeFillers` (liste des fillers actifs)
  - `Vector2Int kitchenGridSize` (override de KITCHEN_COLS/ROWS)
- **Impact**: Chaque niveau peut avoir un profil unique
- **Effort**: 6-8h (SO_LevelConfig + KitchenGameManager + KitchenGridGenerator)

#### 2.2 Niveaux breather [P8]
- **Action**: Configurer les niveaux 5, 11, 17, 23, 30, 37, 44 comme "faciles"
  - +5 moves market, -1 target dish, decay 0.8x, pas de caisses
- **Fichier**: ScriptableObjects Level_005, Level_011, etc.
- **Effort**: 2-3h

#### 2.3 Highlight des paires proches [P1 complementaire]
- **Action**: Quand 2 ingredients de la recette sont adjacents, afficher un subtil glow
  - Scan la grille toutes les 2 secondes
  - Highlight discret (alpha pulse 0.3→0.5) sur les paires proches
  - Desactiver en Zone 4-5 pour maintenir la difficulte
- **Fichier**: Nouveau composant `RecipeHintOverlay.cs`, appele par KitchenGameManager
- **Effort**: 6-8h
- **KPI**: Accessibilite, onboarding naturel

#### 2.4 Deadlock ameliore [P4]
- **Action**:
  - Ajouter 1 shuffle gratuit ("Coup de Main de Mamie") avant de compter les 3 shuffles payants
  - Au 2e shuffle, proposer un power-up Melangeur payant (cauris) au lieu de shuffle automatique
  - Dernier shuffle = animation speciale Mamie + dialogue encourageant
- **Fichier**: `DeadlockResolver.cs`, `KitchenGameManager.cs`
- **Effort**: 4-6h

#### 2.5 Slow-motion dernier plat + celebration 3 etoiles [Juice]
- **Action**:
  - Quand le dernier plat est produit (DishTracker.IsComplete): TimeScale 0.3 pendant 0.5s, zoom camera, confetti
  - Sur ecran Victory avec 3★: animation speciale etoiles avec particules dorees
- **Fichier**: `KitchenGameManager.cs` (EndKitchen), VictoryScreenUI
- **Effort**: 4-6h

### Phase 3: Meta-Game & Retention Long Terme (Sprint 22 — 2 semaines)
> Raisons de revenir demain.

#### 3.1 Daily Challenge [P6]
- **Action**: Un niveau special par jour avec:
  - Contrainte unique (ex: "Sans feu: que des cascades", "Charbon party: 80% charbon")
  - Reward bonus (50 cauris + power-up aleatoire)
  - Classement amical (score du jour)
- **Architecture**: `DailyChallengeManager.cs` + `SO_DailyChallengeConfig.cs`
- **Effort**: 12-16h
- **KPI**: D7 retention +15%, DAU stability

#### 3.2 Rescue emotionnel optimise [P5]
- **Action**: Sur defaite (feu eteint), afficher:
  - Nombre de plats produits / cible ("4/5 plats!")
  - % de completion ("Tu y etais presque a 80%!")
  - Le feu moyen ("Zone Bon la plupart du temps!")
  - Bouton "Derniere Chance" avec animation urgente
- **Fichier**: `DefeatScreenUI.cs`, `KitchenGameManager.cs` (passer les stats)
- **Effort**: 4-6h
- **KPI**: Conversion rescue +30%, monetisation

#### 3.3 Evenements hebdomadaires
- **Action**: Systeme d'events rotatifs:
  - "Semaine Charbon": Charbon donne x3 feu pendant 7 jours
  - "Festival des Cascades": bonus cascade x2
  - "Mamie Genereuse": cauris reward +50%
- **Architecture**: `WeeklyEventManager.cs` + Firebase Remote Config
- **Effort**: 10-14h
- **KPI**: D30 retention, weekly active users

#### 3.4 Remplacer Beverage par un bonus stage leger
- **Action**: Au lieu du systeme Beverage complet (supprime), ajouter un "Bonus Round" optionnel apres 3★ en cuisine:
  - Grille 5x5 pendant 15 secondes
  - Uniquement des fillers
  - Chaque match = cauris bonus
  - Pas de condition d'echec (pure gratification)
- **Effort**: 8-10h
- **KPI**: Reward pour les bons joueurs, motivation 3★

---

## PARTIE 4 — CALENDRIER DE DEPLOIEMENT

```
Sprint 20 (Semaines 39-40) — QUICK WINS
├── S39: Items 1.1 (fillers par zone) + 1.3 (animations) + 1.4 (decay phase 1)
├── S40: Items 1.2 (etoiles temps reel) + 1.5 (feedback feu grille)
└── Test: Playtests internes, A/B test animations

Sprint 21 (Semaines 41-42) — PROFONDEUR
├── S41: Items 2.1 (leviers difficulte) + 2.2 (breather levels) + 2.4 (deadlock)
├── S42: Items 2.3 (highlight paires) + 2.5 (slow-motion + celebration)
└── Test: Balance pass sur 50 niveaux, playtests externes

Sprint 22 (Semaines 43-44) — META-GAME
├── S43: Items 3.1 (daily challenge) + 3.2 (rescue emotionnel)
├── S44: Items 3.3 (events hebdo) + 3.4 (bonus stage)
└── Test: Soft launch metrics, retention funnel
```

---

## PARTIE 5 — METRIQUES DE SUCCES

| Metrique | Valeur actuelle (estimee) | Cible post-deploiement |
|----------|--------------------------|----------------------|
| Session length | 5-8 min | 10-15 min |
| D1 retention | ~35% | 45%+ |
| D7 retention | ~15% | 25%+ |
| D30 retention | ~5% | 12%+ |
| Retry rate | ~20% | 40%+ |
| 3-star chase rate | ~10% | 30%+ |
| Rescue conversion | ~5% | 15%+ |
| Avg levels/session | 2-3 | 4-6 |

---

## PARTIE 6 — RISQUES ET MITIGATIONS

| Risque | Probabilite | Impact | Mitigation |
|--------|-------------|--------|------------|
| Animations trop rapides → perte de lisibilite | Moyen | Moyen | A/B test vitesses, toggle dans settings |
| Highlight paires = trop facile | Moyen | Eleve | Desactiver en Zone 4-5, cooldown 3s |
| Daily challenge = scope creep | Eleve | Moyen | MVP: recycle niveaux existants avec contrainte |
| Suppression Beverage mal recue | Faible | Faible | Le bonus stage leger compense |
| Performance sur budget phones | Moyen | Eleve | VFX_BUDGET_PARTICLE_FACTOR=0.5 actif, profiler |

---

## CONCLUSION

Le gameplay cuisine de Mamie Cuisine repose sur un **concept unique et fort** (recipe match + fire gauge + fillers strategiques) dans un cadre culturel authentique. La suppression du Beverage simplifie le flow mais cree un risque de monotonie.

Les 3 priorites absolues sont:
1. **Reduire la surcharge cognitive** (fillers par zone + highlight)
2. **Creer l'emotion du near-miss** (etoiles temps reel + rescue emotionnel)
3. **Ajouter des raisons de revenir** (daily challenge + events)

Ces 10 actions transformeraient le gameplay d'un prototype fonctionnel en une experience addictive et culturellement unique pour le marche ouest-africain.
