# Sprint 4 - Grid Engine Marche (Match-3 Classique)

**Phase :** Prototype
**Duree :** 2 semaines (Semaines 7-8)
**Agents leads :** Developpeur Gameplay

---

## Objectifs

- Implementer le moteur match-3 classique complet pour le stage Marche
- Detection de matchs (3, 4, 5, L), destruction, cascades
- Systeme de panier avec caps (8/ingredient, 24 total)
- Budget en cauris qui s'ecoule en temps reel

---

## Taches detaillees

### 4.1 Detection de matchs (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 4.1.1 | Implementer `MatchDetector` | Detecte tous les matchs horizontaux et verticaux de 3+ tuiles identiques |
| 4.1.2 | Detection match de 3 | 3 tuiles alignees identiques detectees correctement |
| 4.1.3 | Detection match de 4 | 4 tuiles alignees, marque la position pour creer un Elan |
| 4.1.4 | Detection match de 5 | 5 tuiles alignees, marque la position pour creer une Tornade |
| 4.1.5 | Detection match en L | Forme L (3+3 tuiles), marque la position pour creer une Explosion |
| 4.1.6 | Validation du swap | Avant d'echanger, verifier qu'au moins 1 match resulte du swap |
| 4.1.7 | Swap invalide : retour en arriere | Si aucun match, les tuiles reviennent a leur position (animation bounce) |

### 4.2 Destruction et cascades (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 4.2.1 | Destruction des tuiles matchees | Tuiles disparaissent avec animation "pop" (0.15s) |
| 4.2.2 | Gravite post-destruction | Tuiles au-dessus tombent pour remplir les trous |
| 4.2.3 | Spawn de nouvelles tuiles | Cases vides en haut remplies par des tuiles aleatoires (3 types) |
| 4.2.4 | Detection de matchs en cascade | Apres chaque gravite, re-scanner pour des matchs automatiques |
| 4.2.5 | Boucle cascade complete | Cascade continue jusqu'a ce qu'aucun match ne soit detecte |
| 4.2.6 | Compteur de cascades | Tracker le nombre d'etapes de cascade pour les bonus |
| 4.2.7 | Concurrent matching | Le joueur peut swiper pendant les animations de cascade |
| 4.2.8 | Prevention des matchs initiaux | A la generation, aucun match de 3+ ne doit exister |

### 4.3 Tuiles speciales (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 4.3.1 | Creation Elan (match de 4) | Tuile Elan creee a la position du match, visuel fleches |
| 4.3.2 | Activation Elan | Detruit toute la ligne ou colonne (selon direction), collecte tout |
| 4.3.3 | Creation Tornade (match de 5) | Tuile Tornade creee, visuel arc-en-ciel |
| 4.3.4 | Activation Tornade | Tap -> selection type -> detruit toutes les tuiles de ce type |
| 4.3.5 | Creation Explosion (match en L) | Tuile Explosion creee, visuel pulsation |
| 4.3.6 | Activation Explosion | Detruit toutes les tuiles dans un carre 3x3 |
| 4.3.7 | Combos entre tuiles speciales | Elan+Elan, Elan+Explosion, Explosion+Explosion, etc. (6 combos) |

### 4.4 Systeme de panier (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 4.4.1 | Creer `BasketManager` | Stocke les quantites collectees par ingredient |
| 4.4.2 | Collecte sur match de 3 | +1 ingredient |
| 4.4.3 | Collecte sur match de 4/5/L | +2/+3/+2 ingredients respectivement |
| 4.4.4 | Collecte sur tuile speciale activee | +1 par ingredient detruit dans la zone d'effet |
| 4.4.5 | Cap par ingredient (8/8) | Quand un ingredient atteint 8, ses tuiles deviennent grises et non-matchables |
| 4.4.6 | Cap total (24) | Le marche se termine quand 24 ingredients collectes |
| 4.4.7 | Affichage panier (UI basique) | Barres de progression pour chaque ingredient, X/8 |

### 4.5 Budget et timer (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 4.5.1 | Creer `BudgetManager` | Decompte du budget a 1 cauri/seconde |
| 4.5.2 | Affichage budget (UI basique) | Compteur de cauris restants en haut de l'ecran |
| 4.5.3 | Bonus cascade sur budget | Cascade x2: +2s, x3: +4s, x5+: +8s |
| 4.5.4 | Fin du marche (budget = 0) | Arret du gameplay, transition vers ecran recapitulatif |
| 4.5.5 | Ecran recapitulatif panier | Affiche le contenu du panier avec avertissement si ingredient faible |

---

## Dependances

- Sprint 2 : GridData, GridCell, Tile, TileType, TileView, GridView, SwipeInputManager, GravitySystem, TilePoolManager, GridController (LIVRES)

### Pre-requis techniques a traiter en debut de sprint

| Element | Etat actuel (Sprint 2) | Action necessaire |
|---------|------------------------|-------------------|
| `GridGenerator` sans prevention matchs | Genere aleatoirement | Ajouter verification/reroll (tache 4.2.8) |
| Animations | Coroutine + Lerp (pas DOTween) | Continuer en coroutine OU installer DOTween |
| Sprites | Carre blanc colore programmatiquement | Suffisant pour le prototype |
| `GridController.PerformSwap` | Accepte tous les swaps | Modifier pour validation match (tache 4.1.6) |
| New Input System | SwipeInputManager compatible | Aucune action |
| `Tile` implemente `IMatchable` | `CanMatch()`, `TileType` (string), `IsMatched` | Utiliser pour `MatchDetector` |

## Risques

| Risque | Mitigation |
|--------|-----------|
| Detection de matchs complexe (edge cases L, T, croix) | Tests unitaires exhaustifs pour chaque pattern |
| Cascades infinies | Limite de securite (max 20 cascades) |
| Performance cascades sur budget phones | Profiling, coroutines pour repartir le calcul |

## Livrables fin de sprint

- [ ] Match-3 complet : detection 3/4/5/L, destruction, gravite, cascades
- [ ] 3 tuiles speciales (Elan, Tornade, Explosion) avec activation
- [ ] 6 mega-combos entre tuiles speciales
- [ ] Panier avec caps (8/ingredient, 24 total)
- [ ] Budget decompte en temps reel
- [ ] Concurrent matching fonctionnel
- [ ] Scene "MarketPrototype" jouable
- [ ] 20+ tests unitaires pour MatchDetector

## Definition of Done

On peut jouer un stage Marche complet : swiper des tuiles, voir des matchs de 3/4/5/L, creer et activer des tuiles speciales, remplir un panier jusqu'aux caps, avec un budget qui s'ecoule. Le stage se termine quand le budget atteint 0.
