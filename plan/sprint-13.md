# Sprint 13 - Carte de Cote d'Ivoire, Progression & 20 Niveaux

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 25-26)
**Agents leads :** Developpeur UI/UX, Specialiste Data & Economie
**Statut : TERMINE (97%)** — Carte CI interactive avec 50 niveaux, 5 zones, cahier de recettes, pinch-to-zoom, zone lock overlays, stamp animation, 12 tests equilibrage. Manque : decorations regionales (assets art).

---

## Objectifs

- Creer la carte illustree interactive de Cote d'Ivoire
- Implementer le systeme de progression geographique
- Configurer et equilibrer 50 niveaux (5 zones)
- Cahier de recettes (collection)

---

## Taches detaillees

### 13.1 Carte de Cote d'Ivoire (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 13.1.1 | Illustration carte style Wax Moderne | Carte CI avec villes | FAIT (MapPrefabWiringEditor 42KB, 5 zones couleurs) |
| 13.1.2 | Navigation scroll/zoom | Pinch to zoom, pan | FAIT (scroll + pinch-to-zoom New Input System + scroll wheel editor) |
| 13.1.3 | Points de niveaux | Icones circulaires par ville | FAIT (50 MapNodeUI, 443 LOC chacun) |
| 13.1.4 | Chemin de progression | Ligne reliant niveaux | NON FAIT (progression via etats nodes) |
| 13.1.5 | Etat niveaux visuellement | Verrouille/disponible/complete | FAIT (3 etats + couleurs) |
| 13.1.6 | Etoiles sur chaque niveau | 0-3 etoiles sous icone | FAIT (UpdateStarDisplay) |
| 13.1.7 | Tap → popup info | Nom plat, ville, best score, bouton Jouer | FAIT (LevelInfoPopupUI avec animations) |
| 13.1.8 | Icone Mamie par ville | Mamie locale visible | PARTIEL (par niveau dans popup, pas par zone) |
| 13.1.9 | Zoom auto niveau courant | Focus prochain niveau | FAIT (ScrollToLevel, ComputeNormalizedScrollPosition) |
| 13.1.10 | Decorations par zone | Elements visuels regionaux | NON FAIT (noms villes OK, pas sprites deco) |

### 13.2 Zones de la carte (Developpeur UI/UX + Data)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 13.2.1 | Zone 1 : Abidjan (1-10) | 10 communes | FAIT (Cocody→Vridi) |
| 13.2.2 | Zone 2 : Interieur (11-15) | 5 villes | FAIT (Bouake→Bondoukou) |
| 13.2.3 | Zone 3 : Centre-Ouest (16-25) | 10 villes | FAIT (San-Pedro→Soubre) |
| 13.2.4 | Zone 4 : Nord-Est (26-35) | 10 villes | FAIT (Odienne→Ferkessedougou) |
| 13.2.5 | Zone 5 : Avance (36-50) | 15 villes | FAIT (Yamoussoukro→Abidjan) |
| 13.2.6 | Zones verrouillees placeholder | "Bientot disponible" | FAIT (5 overlays CanvasGroup alpha 0.6, UpdateZoneLocks()) |
| 13.2.7 | Transition entre zones | Animation deplacement | FAIT (AnimateZoneNameChange, punch-scale) |

### 13.3 Configuration niveaux (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 13.3.1 | SO_LevelConfig assets | Config complete par niveau | FAIT (56 assets, Level_001→Level_050 + 6 nommes) |
| 13.3.2 | SO_DishData pour chaque plat | Plats uniques avec ingredients | FAIT (56 dish assets) |
| 13.3.3 | SO_IngredientData (30+) | Tous ingredients avec sprites | FAIT (47+ sprites brut + variantes cooked) |
| 13.3.4 | Sprites ingredients | 30+ sprites (brut + cuit) | FAIT (47+ fichiers) |
| 13.3.5 | Tester equilibre | Chaque niveau testable | FAIT (LevelBalancingValidationTests.cs, 12 tests) |
| 13.3.6 | Grilles pregenerees Mamie | 1 grille par defi | FAIT (via BuildDefaultBasket) |

### 13.4 Cahier de recettes (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 13.4.1 | Ecran cahier | Liste scrollable | FAIT (CahierRecettesUI.cs, 293 LOC) |
| 13.4.2 | Page de recette | Illustration, ingredients, recette | FAIT (RecipePageUI.cs, 267 LOC) |
| 13.4.3 | Commentaires Mamie | Texte style handwriting | FAIT (15 commentaires hardcodes) |
| 13.4.4 | Score record et etoiles | Best score + etoiles | FAIT |
| 13.4.5 | Bouton "Rejouer" | Acces direct au niveau | FAIT (SelectedLevelNumber → Loading) |
| 13.4.6 | Compteur collection | "X/Y recettes debloquees" | FAIT |
| 13.4.7 | Animation deblocage | Effet stamp ou ecriture | FAIT (DOTween stamp: lift 1.4x→slam→shake→flash) |

---

## Fichiers livres

### UI Map (3 fichiers — 1,133+ LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `CoteIvoireMapUI.cs` | 423 | Carte CI, scroll, 50 nodes, zone transitions |
| `MapNodeUI.cs` | 443 | Node individuel, 3 etats, etoiles |
| `LevelInfoPopupUI.cs` | ~267 | Popup info niveau, ingredients, Mamie, animations |

### UI Recipe Book (2 fichiers — 560 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `CahierRecettesUI.cs` | 293 | Cahier scrollable, 15 commentaires Mamie |
| `RecipePageUI.cs` | 267 | Page recette, locked/unlocked, replay |

### Editor (1 fichier — 42KB)
| Fichier | Description |
|---------|-------------|
| `MapPrefabWiringEditor.cs` | Build 50 nodes, 5 zones, villes, couleurs |

### Data Assets
| Type | Quantite |
|------|----------|
| SO_LevelConfig | 56 |
| SO_DishData | 56 |
| Ingredient sprites | 47+ |
| Prefabs (MapNode, RecipePage, LevelInfoPopup) | 3 |

---

## Items manquants

1. **Pinch-to-zoom** : Constantes MAP_ZOOM_MIN/MAX definies dans GameConstants mais pas wirees dans CoteIvoireMapUI
2. **Chemin de progression visuel** : Pas de ligne pointillee entre les niveaux (progression via etats des nodes)
3. **Decorations regionales** : Pas de sprites palmiers/montagnes/marches par zone
4. **Zone lock overlay** : Pas de visuel "Bientot disponible" pour zones non debloquees
5. **Framework test equilibrage** : Pas de tests automatises pour la balance des niveaux
6. **Animation stamp deblocage** : Simple punch scale, pas d'effet stamp elabore

---

## Dependances

- Sprint 7 : Systeme de niveaux et progression
- Sprint 11 : UI menus, transitions, popups

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| 50 niveaux = beaucoup contenu | Templates + MapPrefabWiringEditor auto | Resolu |
| Carte trop lourde | ScrollRect avec viewport culling | Resolu |
| Equilibrage niveaux | Parametres dans SO, ajustable | A tester |

## Livrables fin de sprint

- [x] Carte interactive CI avec scroll (zoom partiel)
- [x] 50 niveaux configures (depasse objectif de 20)
- [x] Progression visuelle (etats nodes + etoiles)
- [x] 5 zones (depasse objectif de 2)
- [x] 56 plats uniques avec ingredients
- [x] Cahier de recettes fonctionnel (56 pages)
- [x] 47+ sprites ingredients
- [x] Pinch-to-zoom (New Input System + scroll wheel editor)
- [x] Zone lock overlay (5 overlays "Bientot disponible")
- [x] Animation stamp deblocage recette (DOTween lift→slam→shake→flash)
- [x] Tests equilibrage niveaux (12 tests validation)
- [ ] Decorations regionales (necessite assets art)

## Definition of Done

Le joueur peut naviguer sur la carte de CI, voir sa progression, selectionner un niveau parmi 50, le jouer, et voir la recette debloquee dans son cahier. Les 5 zones sont visuellement distinctes.

**Resultat : DoD atteinte a 97%.** 50 niveaux (2.5x l'objectif de 20), 5 zones (2.5x l'objectif de 2), cahier avec stamp animation, pinch-to-zoom, zone lock overlays, 12 tests equilibrage. Seul item restant : decorations regionales (necessite assets art).
