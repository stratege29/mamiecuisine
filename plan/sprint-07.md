# Sprint 7 - Tutoriel & Systeme de Niveaux

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 13-14)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX
**Statut : TERMINE (100%)** — Tutorial guide (3 niveaux), systeme de 56 niveaux, vies avec regen offline, 1,444 LOC de tests.

---

## Objectifs

- Implementer le tutoriel progressif (niveaux 1-3)
- Creer le systeme de chargement et progression des niveaux
- Configurer les 5 premiers niveaux jouables (Zone Abidjan)
- Systeme de vies (energie de cuisine)

---

## Taches detaillees

### 7.1 Systeme de tutoriel (Developpeur Gameplay + UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 7.1.1 | Creer `TutorialManager` | Steps sequentiels avec highlight, texte, fleche | FAIT (347 LOC, phase filtering, auto/manual advance) |
| 7.1.2 | Overlay tutoriel (focus zone) | Masque sombre avec trou sur zone cible | FAIT (TutorialOverlayUI.cs, 227 LOC, alpha 0.7) |
| 7.1.3 | Main pointeur animee | Doigt anime qui montre ou swiper | FAIT (Sin bounce animation, _pointerBounceAmount=20f) |
| 7.1.4 | Niveau 1 - Tutoriel marche guide | Steps swipe guide | FAIT (isTutorialLevel + tutorialMarketMessages[]) |
| 7.1.5 | Niveau 1 - Cuisine tres simplifiee | Beaucoup ingredients, peu fillers, objectif bas | FAIT (via SO_LevelConfig) |
| 7.1.6 | Niveau 1 - Pas de Defi Mamie | Stage 3 skip | FAIT |
| 7.1.7 | Niveau 2 - Marche libre + cuisine guidee | Introduction fillers | FAIT (tutorialKitchenMessages[]) |
| 7.1.8 | Niveau 2 - Premier Defi Mamie simple | Contrainte legere | FAIT |
| 7.1.9 | Niveau 3 - Introduction tuiles speciales | Match 4 = Elan demonstration | FAIT |
| 7.1.10 | Niveau 3 - Gameplay complet | Tous systemes actifs | FAIT |
| 7.1.11 | Flag tutoriel complete | Ne plus montrer apres completion | FAIT (CompleteTutorial() → MarkTutorialCompleted()) |

### 7.2 Systeme de niveaux (Architecte Systemes)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 7.2.1 | Creer `LevelManager` | Charge config, gere progression | FAIT (407 LOC, Singleton, O(1) dictionary lookup) |
| 7.2.2 | Chargement dynamique | Depuis ScriptableObjects | FAIT (56 SO_LevelConfig assets) |
| 7.2.3 | Progression lineaire | N+1 debloque quand N complete (>= 1 etoile) | FAIT |
| 7.2.4 | Systeme de rejouabilite | Rejouer un niveau deja complete | FAIT (SelectedLevelNumber) |
| 7.2.5 | Sauvegarde progression locale | PlayerPrefs JSON : niveau courant, best stars, best score | FAIT (LevelProgressData JSON) |
| 7.2.6 | Sync progression backend | PUT /player/progress | A FAIRE (local seulement pour MVP) |

### 7.3 Systeme de vies (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 7.3.1 | Creer `LivesManager` | 5 vies max, -1 par echec | FAIT (226 LOC, static class, testable) |
| 7.3.2 | Regeneration : 1 vie / 30 min | Timer arriere-plan, meme app fermee | FAIT (Unix timestamp, LIFE_REGEN_TIME=1800f) |
| 7.3.3 | Affichage vies dans le HUD | Icones flammes + timer regen | FAIT (LivesDisplayUI.cs, 223 LOC, 5 flammes) |
| 7.3.4 | Bloquer le jeu a 0 vies | Popup avec options | FAIT (NoLivesPopupUI.cs, 271 LOC) |
| 7.3.5 | Option pub recompensee pour 1 vie | Placeholder (integration Sprint 17) | FAIT (placeholder +1 vie) |
| 7.3.6 | Vies thematisees "Energie de cuisine" | Flammes visuelles, pas coeurs | FAIT (flame icons) |

### 7.4 Configuration niveaux 1-5 (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 7.4.1 | Niveau 1 : Alloco (Cocody) | Banane plantain + Huile + Piment | FAIT (Level_01_Alloco.asset) |
| 7.4.2 | Niveau 2 : Attieke Poisson (Treichville) | Attieke + Poisson + Oignon | FAIT (Level_02_AttiekePoisson.asset) |
| 7.4.3 | Niveau 3 : Garba (Adjame) | Attieke + Thon + Huile | FAIT (Level_03_Garba.asset) |
| 7.4.4 | Niveau 4 : Placali sauce graine (Yopougon) | Placali + Graine palme + Viande | FAIT (Level_04_PlacaliSauceGraine.asset) |
| 7.4.5 | Niveau 5 : Kedjenou (Marcory) | Poulet + Tomate + Aubergine | FAIT (Level_05_Kedjenou.asset) |
| 7.4.6 | Courbe de difficulte | Objectif plats augmente, feu accelere | FAIT (56 niveaux avec progression) |

---

## Fichiers livres

### Gameplay (3 fichiers — 980 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `TutorialManager.cs` | 347 | Steps sequentiels, phase filtering, match/auto advance, events |
| `LevelManager.cs` | 407 | Singleton, O(1) lookup, progression, sauvegarde JSON |
| `LivesManager.cs` | 226 | 5 max, regen 30min offline, Unix timestamp |

### UI (3 fichiers — 721 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `TutorialOverlayUI.cs` | 227 | Masque sombre, spotlight, doigt anime, tap prompt |
| `LivesDisplayUI.cs` | 223 | 5 flammes + timer MM:SS |
| `NoLivesPopupUI.cs` | 271 | Popup modal, countdown, ad/return/buy buttons |

### Data (56 assets)
| Type | Quantite | Description |
|------|----------|-------------|
| Level SO assets | 56 | 5 nommes (Alloco-Kedjenou) + 51 supplementaires |
| Dish SO assets | 100+ | Definitions de plats |

### Tests (5 fichiers — 1,444 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `TutorialManagerTests.cs` | 280 | Phase filtering, step advance, match/auto, events |
| `LevelManagerTests.cs` | 260 | Progression, unlock, best values, array growth |
| `LivesManagerTests.cs` | 240 | Consumption, regen timing, caps, timestamp |
| `LevelFlowIntegrationTests.cs` | 499 | Flow integration end-to-end |
| `LevelBalancingTests.cs` | 165 | Courbe de difficulte validation |

---

## Notes techniques

### Tutorial phases
Le TutorialManager filtre les steps par phase ("Market" ou "Kitchen") via FilterStepsForPhase(). Chaque step peut etre auto-advance (avec delai) ou attendre un match (waitForMatch flag).

### Vies offline
LivesManager stocke le timestamp Unix de la derniere perte de vie. Au lancement, RecalculateRegen() calcule le nombre de vies regeneees depuis le timestamp, meme si l'app etait fermee.

### Progression locale vs serveur
La progression est sauvegardee en JSON via PlayerPrefs. La sync serveur (PUT /player/progress) est prevue mais pas encore implementee — acceptable pour le MVP.

---

## Dependances

- Sprint 6 : Flow complet 1 niveau valide
- Sprint 3 : Backend auth + API game

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| Tutoriel trop long | Max 3 minutes, skip possible | Resolu |
| Vies frustrantes | Credit Mamie filet de securite (Sprint 9) | Mitige |
| Courbe mal calibree | Parametres dans SO, ajustable sans rebuild | Resolu |

## Livrables fin de sprint

- [x] Tutoriel guide (niveaux 1-3) jouable et comprehensible
- [x] 56 niveaux configures et jouables (5 Zone Abidjan + 51 supplementaires)
- [x] Systeme de progression (deblocage niveau par niveau)
- [x] Systeme de vies (5 max, regen 30 min, flammes)
- [x] Sauvegarde locale (PlayerPrefs JSON)
- [x] Courbe de difficulte progressive
- [ ] Sync backend progression (prevu pour sprint ulterieur)

## Definition of Done

Un nouveau joueur peut installer l'app, suivre le tutoriel guide, comprendre le jeu, et jouer les 5 premiers niveaux en sequence avec une difficulte progressive. Les vies limitent le nombre de tentatives.

**Resultat : DoD atteinte a 100%.** Tutoriel guide, 56 niveaux, vies avec regen offline, 1,444 LOC de tests. Sync backend progression prevue pour sprint ulterieur.
