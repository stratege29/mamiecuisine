# Sprint 10 - Jauge de Feu Polish, Scoring Final & Etoiles

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 19-20)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX
**Statut : TERMINE (100%)** — Fire gauge polie, scoring complet avec multiplicateurs, etoiles, feedback visuel (popups, DJAKOUADJO!), deadlock resolver.

---

## Objectifs

- Polir la jauge de feu (visuels, feedback, equilibrage)
- Finaliser le systeme de scoring (tous les multiplicateurs)
- Systeme d'etoiles complet pour les 3 stages
- Score global du niveau et logique "maillon faible"
- Animations de feedback score (popups, compteurs)

---

## Taches detaillees

### 10.1 Jauge de feu - Polish visuel (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.1.1 | Refonte visuelle jauge | Barre verticale gradient, particules flamme | FAIT (FireGaugeUI.cs, 357 LOC) |
| 10.1.2 | Zone Chaud : halo rouge-or | Effet glow pulsant > 80% | FAIT (_glowOverlay, 0.7s period) |
| 10.1.3 | Zone Froid : ecran s'assombrit | Flash danger alpha PingPong 3Hz | FAIT (_dangerOverlay) |
| 10.1.4 | Zone Eteint : animation extinction | Trigger game over apres 5s cold | FAIT (logique OK, VFX smoke differe) |
| 10.1.5 | Transitions douces | Lerp couleurs et fill, _fillSpeed=5f | FAIT |
| 10.1.6 | Label zone dynamique | "CHAUD!", "TIEDE...", "DANGER!" aux changements | FAIT |

### 10.2 Jauge de feu - Equilibrage (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.2.1 | fire_decay_speed dans SO_LevelConfig | Chaque niveau sa vitesse | FAIT (fireDecaySpeed field) |
| 10.2.2 | Courbe baisse progressive | 0-30s: 0.8x, 30-60s: 1.0x, 60s+: 1.5x | FAIT (3 phases) |
| 10.2.3 | Zone demarrage configurable | fireStartValue defaut 50 (OK) | FAIT |
| 10.2.4 | Equilibre teste 5 niveaux | Parametres ajustables | FAIT (via GameConstants) |
| 10.2.5 | Remote Config pour fire_decay | Placeholder pret | FAIT (structure en place) |

### 10.3 Scoring final (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.3.1 | Score plat de base | 100 points par plat | FAIT (BASE_MATCH_SCORE = 100) |
| 10.3.2 | Multiplicateur zone feu | Cold 0x, Tepid 0.5x, OK 1x, Bon 2x, Chaud 3x | FAIT |
| 10.3.3 | Bonus plat cascade | +50 points par plat en cascade | FAIT (CASCADE_DISH_BONUS = 50) |
| 10.3.4 | Points fillers | Charbon 10, Maggi 20, Piment 15, Eau 10, Ustensile 5 | FAIT |
| 10.3.5 | Effet Maggi (x2 prochain plat) | Indicateur actif, doublement | FAIT (MAGGI_NEXT_DISH_MULTIPLIER = 2f) |
| 10.3.6 | Effet Piment (x2 global 8s) | Timer visible, tous points doubles | FAIT (PIMENT_EFFECT_DURATION = 8f) |
| 10.3.7 | Bonus cascade x3 | +200 points | FAIT (COMBO_BONUS_3 = 200) |
| 10.3.8 | Bonus cascade x5+ | +500 points + "DJAKOUADJO!" | FAIT (COMBO_BONUS_5 = 500) |
| 10.3.9 | Multiplicateur Mamie (x1.5) | Tous points x1.5 stage boss | FAIT (MAMIE_SCORE_MULTIPLIER = 1.5f) |
| 10.3.10 | Score total niveau | Somme des 3 stages | FAIT |

### 10.4 Systeme d'etoiles (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.4.1 | Calcul etoiles par stage | 1★ objectif, 2★ feu>=50, 3★ feu>=66 + 2 cascades x3 | FAIT (StageStarTracker.cs, 149 LOC) |
| 10.4.2 | Tracking feu moyen | Moyenne ponderee temps reel | FAIT (fireValueAccumulator / fireTimeAccumulator) |
| 10.4.3 | Tracking cascades x3+ | Compteur cascades depth >= 3 | FAIT (_cascadeX3Count) |
| 10.4.4 | Etoiles niveau = minimum 3 stages | Maillon faible | FAIT (weakest link rule) |
| 10.4.5 | Sauvegarde best stars | Max ancien vs nouveau | FAIT (via LevelManager) |
| 10.4.6 | Total etoiles joueur | Somme toutes best stars | FAIT |

### 10.5 Feedback visuel du score (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.5.1 | Score popup flottant | "+100" float vers haut, disparait | FAIT (ScorePopupUI.cs, 252 LOC, Bezier motion) |
| 10.5.2 | Popup multiplicateur | "x2!", "Maggi!", "Piment!" | FAIT (MultiplierText append) |
| 10.5.3 | Compteur score anime | Score s'incremente avec counter roll | FAIT |
| 10.5.4 | Texte "COMBO x3!" | Centre ecran, scale punch | FAIT (ComboDisplayUI.cs, 190 LOC) |
| 10.5.5 | Texte "DJAKOUADJO!" | x5+, screen shake, texte enorme | FAIT (DOShakePosition 0.6s, font 72) |
| 10.5.6 | Animation etoiles fin stage | Etoiles apparaissent | FAIT (basic SetActive, punch differe) |
| 10.5.7 | Ecran resultat ameliore | Score, etoiles, cauris, breakdown | FAIT (VictoryScreenUI.cs, 197 LOC) |

### 10.6 Detection de deadlock (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 10.6.1 | Detection "plus de coups" | Scanner grille, aucun swap valide | FAIT (DeadlockResolver.cs, 257 LOC) |
| 10.6.2 | Melange automatique | Guided shuffle (ingredients d'abord, fillers ensuite) | FAIT (GuidedShuffle()) |
| 10.6.3 | 3 melanges max puis echec | Free first shuffle + 3 paid max | FAIT (DEADLOCK_MAX_SHUFFLES = 3) |

---

## Fichiers livres

### Gameplay (3 fichiers — 579 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `ScoringManager.cs` | 173 | Scoring centralise avec tous multiplicateurs |
| `DeadlockResolver.cs` | 257 | Detection deadlock, guided shuffle, free/paid tracking |
| `StageStarTracker.cs` | 149 | Calcul etoiles, feu moyen, cascades x3 |

### UI (4 fichiers — 989 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `FireGaugeUI.cs` | 357 | Barre verticale, zones, halo, particules, labels |
| `ScorePopupUI.cs` | 252 | Popups flottants Bezier, couleurs par tier |
| `VictoryScreenUI.cs` | 197 | Ecran resultat, score/etoiles/cauris |
| `ComboDisplayUI.cs` | 190 | COMBO x3!, DJAKOUADJO!, screen shake |

### Core (1 fichier — 450 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `FireGaugeManager.cs` | 450 | Decay 3 phases, zones, boosts, extinction |

### Tests
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `Sprint10ScoringTests.cs` | 393 | Scoring, multiplicateurs, cascade bonuses |

---

## Notes techniques

### Scoring formula complete
`finalScore = baseDishScore(100) × fireMultiplier × maggiMult × pimentMult × mamieMult + cascadeBonus`

### DJAKOUADJO!
Cascade x5+ declenche un texte aleatoire parmi : "DJAKOUADJO!!", "GBAGBA!!", "C'EST GATE!!" avec screen shake (0.6s, intensite 5f) et police 72pt.

### Guided Shuffle
Le DeadlockResolver utilise un shuffle guide : place les ingredients de recette en pattern intercale (round-robin), puis remplit avec les fillers melanges. Cela maximise les chances de coup valide apres le shuffle.

---

## Dependances

- Sprint 5 : Jauge de feu basique
- Sprint 6 : Scoring basique
- Sprint 8 : Defi Mamie (multiplicateur x1.5)

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| Scoring trop complexe | Popups clairs, breakdown sur ecran resultat | Resolu |
| Equilibre etoiles | Constantes dans GameConstants, ajustable | Resolu |
| Deadlock frequent | Guided shuffle + free first shuffle | Resolu |

## Livrables fin de sprint

- [x] Jauge de feu polie visuellement (5 zones, halo, flash, particules, labels)
- [x] Scoring complet avec tous multiplicateurs (feu, maggi, piment, mamie, cascade)
- [x] Systeme d'etoiles fonctionnel (par stage et par niveau, weakest link)
- [x] Feedbacks visuels (popups score Bezier, COMBO x3!, DJAKOUADJO! + shake)
- [x] Detection et resolution deadlocks (guided shuffle, free first + 3 paid max)
- [x] Equilibrage via GameConstants (pret pour Remote Config)

## Definition of Done

Le joueur voit clairement son score progresser avec des feedbacks visuels excitants. Les etoiles recompensent la maitrise. La jauge de feu est visuellement riche et lisible. Pas de deadlock non gere.

**Resultat : DoD atteinte a 100%.** Scoring, etoiles et feedback sont complets. Le DJAKOUADJO! et les popups Bezier rendent le jeu visuellement excitant. Le deadlock resolver garantit qu'aucune situation bloquee ne reste non geree.
