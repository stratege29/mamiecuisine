# Sprint 4 - Grid Engine Marche (Match-3 Classique)

**Phase :** Prototype
**Duree :** 2 semaines (Semaines 7-8)
**Agents leads :** Developpeur Gameplay
**Statut : TERMINE (100%)** — Moteur match-3 complet, tuiles speciales avec 6 combos, panier avec caps, budget move-based, scene jouable, 964+ LOC de tests.

---

## Objectifs

- Implementer le moteur match-3 classique complet pour le stage Marche
- Detection de matchs (3, 4, 5, L), destruction, cascades
- Systeme de panier avec caps (8/ingredient, 24 total)
- Budget (evolue de time-based vers move-based au Sprint 19)

---

## Taches detaillees

### 4.1 Detection de matchs (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 4.1.1 | Implementer `MatchDetector` | Detecte tous les matchs horizontaux et verticaux de 3+ tuiles identiques | FAIT (MatchDetector.cs, 443 LOC) |
| 4.1.2 | Detection match de 3 | 3 tuiles alignees identiques detectees correctement | FAIT (MatchType.Match3) |
| 4.1.3 | Detection match de 4 | 4 tuiles alignees, marque la position pour creer un Elan | FAIT (MatchType.Match4) |
| 4.1.4 | Detection match de 5 | 5 tuiles alignees, marque la position pour creer une Tornade | FAIT (MatchType.Match5) |
| 4.1.5 | Detection match en L | Forme L (3+3 tuiles), marque la position pour creer une Explosion | FAIT (MatchType.MatchL, FindLShapeMatches()) |
| 4.1.6 | Validation du swap | Avant d'echanger, verifier qu'au moins 1 match resulte du swap | FAIT (WouldCreateMatch()) |
| 4.1.7 | Swap invalide : retour en arriere | Si aucun match, les tuiles reviennent a leur position (animation bounce) | FAIT (GridController.cs bounce animation) |

### 4.2 Destruction et cascades (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 4.2.1 | Destruction des tuiles matchees | Tuiles disparaissent avec animation "pop" (0.15s) | FAIT (TileView.PopAnimation(), DOTween + dissolve) |
| 4.2.2 | Gravite post-destruction | Tuiles au-dessus tombent pour remplir les trous | FAIT (GravitySystem.cs, 469 LOC) |
| 4.2.3 | Spawn de nouvelles tuiles | Cases vides en haut remplies par des tuiles aleatoires | FAIT |
| 4.2.4 | Detection de matchs en cascade | Apres chaque gravite, re-scanner pour des matchs automatiques | FAIT (CascadeController.ProcessCascades()) |
| 4.2.5 | Boucle cascade complete | Cascade continue jusqu'a ce qu'aucun match ne soit detecte | FAIT (CascadeController.cs, 394 LOC) |
| 4.2.6 | Compteur de cascades | Tracker le nombre d'etapes de cascade pour les bonus | FAIT (LastCascadeMultiplier) |
| 4.2.7 | Concurrent matching | Le joueur peut swiper pendant les animations de cascade | FAIT (_swipeQueue input queueing) |
| 4.2.8 | Prevention des matchs initiaux | A la generation, aucun match de 3+ ne doit exister | FAIT (GridGenerator.GetSafeType(), 297 LOC) |

### 4.3 Tuiles speciales (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 4.3.1 | Creation Elan (match de 4) | Tuile Elan creee a la position du match | FAIT (SpecialTileFactory.cs, 106 LOC) |
| 4.3.2 | Activation Elan | Detruit toute la ligne ou colonne (selon direction) | FAIT (SpecialTile.cs, 294 LOC) |
| 4.3.3 | Creation Tornade (match de 5) | Tuile Tornade creee | FAIT |
| 4.3.4 | Activation Tornade | Detruit toutes les tuiles d'un type | FAIT |
| 4.3.5 | Creation Explosion (match en L) | Tuile Explosion creee | FAIT |
| 4.3.6 | Activation Explosion | Detruit toutes les tuiles dans un carre 3x3 | FAIT |
| 4.3.7 | Combos entre tuiles speciales | 6 combos implementes | FAIT (Elan+Elan=row+col, Elan+Explosion=3 lignes, Elan+Tornade=mega ligne, Explosion+Explosion=5x5, Explosion+Tornade=7x7, Tornade+Tornade=full grid) |

### 4.4 Systeme de panier (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 4.4.1 | Creer `BasketManager` | Stocke les quantites collectees par ingredient | FAIT (BasketManager.cs, 246 LOC) |
| 4.4.2 | Collecte sur match de 3 | +1 ingredient | FAIT |
| 4.4.3 | Collecte sur match de 4/5/L | +2/+3/+2 ingredients respectivement | FAIT (CollectFromMatch()) |
| 4.4.4 | Collecte sur tuile speciale activee | +1 par ingredient detruit dans la zone d'effet | FAIT |
| 4.4.5 | Cap par ingredient (8/8) | Quand un ingredient atteint 8, ses tuiles deviennent grises et non-matchables | FAIT (INGREDIENT_CAP=8, IsIngredientCapped()) |
| 4.4.6 | Cap total (24) | Le marche se termine quand 24 ingredients collectes | FAIT (TOTAL_CAP=24) |
| 4.4.7 | Affichage panier (UI basique) | Barres de progression pour chaque ingredient, X/8 | FAIT (BasketUI.cs, 425 LOC) |

### 4.5 Budget et timer (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 4.5.1 | Creer `BudgetManager` | Budget move-based (evolution Sprint 19) | FAIT (BudgetManager.cs, 181 LOC) |
| 4.5.2 | Affichage budget (UI basique) | Compteur de coups restants en haut de l'ecran | FAIT (BudgetUI.cs, 152 LOC) |
| 4.5.3 | Bonus cascade sur budget | Cascade bonus (cascades gratuites en mode move-based) | FAIT (GetTimeBonusForCascade()) |
| 4.5.4 | Fin du marche (budget = 0) | Arret du gameplay, transition vers ecran recapitulatif | FAIT (MarketGameManager.OnBudgetDepleted(), 1143 LOC) |
| 4.5.5 | Ecran recapitulatif panier | Affiche le contenu du panier avec avertissement si ingredient faible | FAIT (MarketRecapUI.cs, 259 LOC) |

---

## Fichiers livres

### Gameplay (7 fichiers — 2,161 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MatchDetector.cs` | 443 | Detection matchs 3/4/5/L, WouldCreateMatch validation |
| `CascadeController.cs` | 394 | Boucle cascade, max 20 loops, multiplicateur |
| `SpecialTile.cs` | 294 | Activation Elan/Tornade/Explosion + 6 combos |
| `BasketManager.cs` | 246 | Collection, caps 8/24, capping events |
| `BudgetManager.cs` | 181 | Budget move-based, depletion |
| `SpecialTileFactory.cs` | 106 | Creation tuiles speciales selon MatchType |
| `MarketGameManager.cs` | 1143 | Orchestrateur complet du stage Marche |

### UI (3 fichiers — 836 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `BasketUI.cs` | 425 | Affichage panier avec progression par ingredient |
| `MarketRecapUI.cs` | 259 | Ecran recap fin de marche |
| `BudgetUI.cs` | 152 | Affichage compteur coups/budget |

### Tests (3 fichiers — 964+ LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MatchDetectorTests.cs` | 485 | Matchs 3/4/5/L, WouldCreateMatch, edge cases |
| `BasketManagerTests.cs` | 367 | Collection, caps, events |
| `CascadeControllerTests.cs` | 112 | Multiplicateur cascade, bonus |

---

## Notes et evolutions techniques

### Budget : time-based → move-based
Le budget a evolue du decompte temps reel (1 cauri/s) vers un systeme **move-based** (1 coup par swap valide). Les cascades sont gratuites, encourageant le jeu strategique. Evolution appliquee au Sprint 19.

### DOTween integre
Les animations (pop, bounce, swap) utilisent DOTween au lieu des coroutines Lerp initiales.

### Input queueing
Le concurrent matching utilise une `_swipeQueue` pour stocker les inputs pendant les cascades, permettant un gameplay fluide sans attente.

---

## Dependances

- Sprint 2 : GridData, GridCell, Tile, TileType, TileView, GridView, SwipeInputManager, GravitySystem, TilePoolManager, GridController (LIVRES)

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| Detection de matchs complexe (edge cases L, T, croix) | Tests unitaires exhaustifs (485 LOC) | Resolu |
| Cascades infinies | Limite MAX_CASCADE_LOOPS = 20 | Resolu |
| Performance cascades sur budget phones | DOTween + coroutines, input queueing | 30 FPS stable |

## Livrables fin de sprint

- [x] Match-3 complet : detection 3/4/5/L, destruction, gravite, cascades
- [x] 3 tuiles speciales (Elan, Tornade, Explosion) avec activation
- [x] 6 mega-combos entre tuiles speciales
- [x] Panier avec caps (8/ingredient, 24 total)
- [x] Budget move-based fonctionnel
- [x] Concurrent matching fonctionnel (input queueing)
- [x] Scene "MarketPrototype" jouable
- [x] 964+ LOC de tests unitaires (MatchDetector, Basket, Cascade)

## Definition of Done

On peut jouer un stage Marche complet : swiper des tuiles, voir des matchs de 3/4/5/L, creer et activer des tuiles speciales, remplir un panier jusqu'aux caps, avec un budget qui s'ecoule. Le stage se termine quand le budget atteint 0.

**Resultat : DoD atteinte a 100%.** Le moteur match-3 est complet avec toutes les mecaniques, tuiles speciales, combos, et systeme de panier. Le budget a evolue vers un modele move-based plus strategique.
