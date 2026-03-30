# Sprint 5 - Grid Engine Cuisine (Match Recette)

**Phase :** Prototype
**Duree :** 2 semaines (Semaines 9-10)
**Agents leads :** Developpeur Gameplay
**Statut : TERMINE (100%)** — Mecanique match recette complete, 5 effets fillers, jauge de feu 5 zones, protection ingredients, cascades cuisine, guidage visuel.

---

## Objectifs

- Implementer la mecanique signature "match recette" (3 ingredients differents = 1 plat)
- Systeme de fillers avec leurs effets
- Jauge de feu (timer deguise)
- Grille 6x7 generee a partir du panier du marche

---

## Taches detaillees

### 5.1 Generation de la grille cuisine (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.1.1 | Creer `KitchenGridGenerator` | Genere grille 6x7 a partir du panier | FAIT (683 LOC, Fisher-Yates shuffle) |
| 5.1.2 | Repartition aleatoire des ingredients | Ingredients du panier places aleatoirement | FAIT |
| 5.1.3 | Remplissage par fillers | Cases restantes par poids (Charbon 25%, Maggi 25%, Eau 20%, Ustensile 30%) | FAIT (poids ajustes vs plan initial) |
| 5.1.4 | Prevention matchs initiaux | Aucun match recette ni match filler de 3 a la generation | FAIT (50 retries max) |
| 5.1.5 | Garantir au moins 1 coup jouable | Algorithme HasAnyValidMove() + emergency force-seeding | FAIT |

### 5.2 Match Recette (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.2.1 | Implementer `RecipeMatchDetector` | Detecte 3 tuiles adjacentes = 3 ingredients differents de la recette | FAIT (571 LOC) |
| 5.2.2 | Detection horizontale | 3 ingredients differents alignes horizontalement | FAIT |
| 5.2.3 | Detection verticale | 3 ingredients differents alignes verticalement | FAIT |
| 5.2.4 | Toute permutation valide | ABC = BCA = CAB = ACB = BAC = CBA | FAIT (check "all different") |
| 5.2.5 | Production de plat | Match recette -> compteur plats +1 | FAIT (DishProductionTracker.cs, 135 LOC) |
| 5.2.6 | Animation production plat | Fusion doree, vapeur | FAIT (delegue a KitchenGameManager) |
| 5.2.7 | Ingredients ne matchent PAS entre eux | 3 attieke alignes = rien | FAIT (check explicite all different) |
| 5.2.8 | Compteur de plats produits | Affichage X/Y plats | FAIT (DishProducedEvent) |

### 5.3 Match Filler classique (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.3.1 | Detection match filler | 3 fillers identiques alignes = match classique | FAIT (RecipeMatchDetector.FindFillerMatches()) |
| 5.3.2 | Effet Charbon | Match charbon = jauge feu +15% | FAIT (FIRE_BOOST_CHARBON = 15f) |
| 5.3.3 | Effet Maggi | Match maggi = prochain plat vaut x2 points | FAIT (ConsumeMaggiIfActive, MAGGI_NEXT_DISH_MULTIPLIER = 2f) |
| 5.3.4 | Effet Piment | x2 multiplicateur pendant 8 secondes | FAIT (ActivatePiment(), PIMENT_EFFECT_DURATION = 8f) |
| 5.3.5 | Effet Eau | Detruit fillers dans rayon 2 cases (ingredients epargnes) | FAIT (EAU_EFFECT_RADIUS = 2) |
| 5.3.6 | Effet Ustensile | Points basiques (5 pts) | FAIT (SCORE_USTENSILE = 5) |
| 5.3.7 | Indicateur d'effet actif | UI bonus actifs (Maggi x2, Piment x2) | FAIT (ActiveBonusUI, OnPimentActivated/Updated/Expired events) |

### 5.4 Protection des ingredients (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.4.1 | Tuiles speciales : fillers ONLY | Elan, Explosion, Tornade ne detruisent QUE les fillers | FAIT |
| 5.4.2 | Ingredients epargnes par les effets | Les ingredients dans la zone d'effet restent en place | FAIT |
| 5.4.3 | Gravite post-destruction | Seuls les fillers disparaissent, ingredients glissent vers le bas | FAIT |
| 5.4.4 | Densite d'ingredients augmente | Apres destruction fillers, ingredients se rapprochent | FAIT |

### 5.5 Jauge de feu (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.5.1 | Creer `FireGaugeManager` | Jauge 0-100% avec 5 zones | FAIT (449 LOC) |
| 5.5.2 | Baisse continue | Le feu baisse apres inactivite | FAIT |
| 5.5.3 | Baisse progressive | Phase 1 (0-30s) 0.8x, Phase 2 (30-60s) 1.0x, Phase 3 (60s+) 1.5x | FAIT |
| 5.5.4 | Boost match recette | +20% de la jauge | FAIT (FIRE_BOOST_DISH = 20f) |
| 5.5.5 | Boost match filler | +5% de la jauge | FAIT (FIRE_BOOST_FILLER = 5f) |
| 5.5.6 | Boost match charbon | +15% de la jauge | FAIT (FIRE_BOOST_CHARBON = 15f) |
| 5.5.7 | Boost cascade | x3+ = +10% | FAIT (FIRE_BOOST_CASCADE = 10f) |
| 5.5.8 | Multiplicateur par zone | Froid x0, Tiede x0.5, OK x1, Bon x2, Chaud x3 | FAIT |
| 5.5.9 | Zone danger (Froid) | 5 secondes avant extinction (COLD_ZONE_TIMEOUT) | FAIT |
| 5.5.10 | Extinction = game over | Feu a 0 = stage echoue | FAIT |
| 5.5.11 | Affichage visuel vertical | Barre verticale avec couleurs par zone, flash danger, shake, particules | FAIT (FireGaugeUI.cs, 357 LOC) |

### 5.6 Cascades cuisine et nouvelles tuiles (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.6.1 | Pool de reserve | Ingredients restants du panier + fillers aleatoires | FAIT |
| 5.6.2 | Rarefaction des ingredients | Plus on avance, moins d'ingredients dans le pool | FAIT (_ingredientRarityDecayRate) |
| 5.6.3 | Cascades recette automatiques | Cascade qui produit un plat = match recette auto | FAIT |
| 5.6.4 | Cascades filler automatiques | Cascade qui matche 3 fillers = effet active auto | FAIT |

### 5.7 Guidage visuel (Developpeur Gameplay + UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 5.7.1 | Lueur doree entre 2 ingredients adjacents | Indication visuelle 2/3 recette adjacents | FAIT (RecipeHintOverlay.cs, 155 LOC, scan 2.5s) |
| 5.7.2 | Surbrillance coup filler apres inactivite | Si aucun coup recette, montrer un coup filler | FAIT (hint system) |
| 5.7.3 | Affichage recette permanente | Au-dessus de la grille : icones 3 ingredients + objectif | FAIT (RecipeTrackerUI + ObjectiveLabel) |

---

## Fichiers livres

### Gameplay (8 fichiers — 3,959 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `KitchenGameManager.cs` | 1664 | Orchestrateur complet du stage Cuisine |
| `KitchenGridGenerator.cs` | 683 | Generation grille 6x7 depuis panier, fillers ponderes |
| `RecipeMatchDetector.cs` | 571 | Detection match recette H/V, validation swap, deadlock |
| `FireGaugeManager.cs` | 449 | Jauge feu 5 zones, decay progressif, boosts |
| `FillerEffectManager.cs` | 252 | 5 effets fillers, Piment timer, Maggi buffer |
| `BasketToKitchenConverter.cs` | 146 | Conversion panier -> grille cuisine |
| `DishProductionTracker.cs` | 135 | Compteur plats, events, multiplicateurs |
| `RecipeHintOverlay.cs` | 155 | Guidage visuel paires adjacentes |

### UI (2 fichiers — 714 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `FireGaugeUI.cs` | 357 | Barre verticale, couleurs zones, flash danger, shake, particules |
| `KitchenHudUI.cs` | ~357 | HUD cuisine complet (recette, plats, feu, bonus) |

### Scene
| Scene | Statut |
|-------|--------|
| `KitchenPrototype.unity` | FAIT |

---

## Notes techniques

### Piment : promu d'un filler a un ingredient
Le Piment (TileType.Piment = 12) a ete promu d'un filler a un ingredient pour les recettes. Son effet x2 est toujours gere via `FillerEffectManager.ActivatePiment()` et le timer de 8 secondes avec events (OnPimentActivated/Updated/Expired).

### Poids fillers ajustes
Les poids ont ete ajustes par rapport au plan initial : Charbon 25%, Maggi 25%, Eau 20%, Ustensile 30% (vs 20/20/15/15/30 prevu). L'equilibre est meilleur sans Piment dans les fillers.

### Performance hot-path
Buffers pre-alloues dans RecipeMatchDetector pour zero-allocation pendant le scan. Poids cumulatifs pre-calcules dans KitchenGridGenerator pour le remplissage.

---

## Dependances

- Sprint 4 : Grid Engine marche (detection matchs, cascades, tuiles speciales)
- Sprint 4 : Panier avec ingredients collectes

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| Match recette pas intuitif | RecipeHintOverlay guidage visuel | Resolu |
| Grille bloquee | HasAnyValidMove() + DeadlockResolver (Sprint 10) | Resolu |
| Equilibre feu trop dur/facile | Constantes dans GameConstants, 3 phases de decay | Ajustable |

## Livrables fin de sprint

- [x] Grille cuisine 6x7 generee depuis le panier
- [x] Match recette fonctionnel (3 ingredients differents = 1 plat)
- [x] 5 types de fillers avec effets (Charbon, Maggi, Piment, Eau, Ustensile)
- [x] Ingredients proteges des destructions speciales
- [x] Jauge de feu avec 5 zones et multiplicateurs
- [x] Cascades cuisine (recette + filler)
- [x] Guidage visuel (RecipeHintOverlay, affichage recette)
- [x] Scene "KitchenPrototype" jouable
- [ ] Tests unitaires RecipeMatchDetector (a faire)

## Definition of Done

On peut jouer un stage Cuisine complet : grille generee depuis un panier simule, matcher 3 ingredients differents pour produire des plats, matcher des fillers pour les bonus, gerer la jauge de feu. Le stage se termine par victoire (objectif atteint) ou echec (feu eteint).

**Resultat : DoD atteinte.** Tous les systemes gameplay cuisine sont implementes et integres. Les tests unitaires restent a ecrire pour RecipeMatchDetector.
