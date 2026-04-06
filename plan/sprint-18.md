# Sprint 18 - 50+ Niveaux, Balancing & Systeme d'Evenements

**Phase :** Beta
**Duree :** 2 semaines (Semaines 35-36)
**Agents leads :** Specialiste Data & Economie, QA & Outillage

> **Note :** Le stage boss Mamie a ete supprime. Le jeu n'a plus que 2 phases : Marche + Cuisine.

---

## Objectifs

- Creer et equilibrer 50+ niveaux (Zones 1-5)
- Systeme d'evenements saisonniers
- Outil de level design dans l'editeur Unity
- Balancing global de l'economie et de la difficulte
- **MILESTONE : Beta feature-complete**

---

## Taches detaillees

### 18.1 Level Editor Unity (QA & Outillage)

| # | Tache | Critere d'acceptation | Status |
|---|-------|----------------------|--------|
| 18.1.1 | Fenetre editeur custom | Window > Mamie Cuisine > Level Editor | DONE |
| 18.1.2 | Grille interactive | Clic pour cycler les tuiles sur grille 6x7, legende, randomize/clear | DONE |
| 18.1.3 | Configuration plat | Dropdown SO_DishData, couleurs auto | DONE |
| 18.1.4 | Sliders parametres | Budget marche, objectif plats, vitesse feu, fire decay | DONE |
| 18.1.5 | ~~Configuration Mamie~~ | ~~Supprime~~ - Plus de stage boss Mamie | N/A |
| 18.1.6 | Bouton "Play Test" | Passe en Play Mode avec le niveau selectionne (PlayTestLevel static) | DONE |
| 18.1.7 | Simulation auto (100 runs) | 3 strategies IA (Random, Greedy, RecipeFocused), distribution etoiles | DONE |
| 18.1.8 | Export JSON | JsonUtility.ToJson avec file picker | DONE |
| 18.1.9 | Import depuis JSON | Charger un niveau depuis un fichier JSON, creer asset | DONE |
| 18.1.10 | Batch generation | Generer N niveaux avec budget/decay progressifs | DONE |

**Fichiers :** `Assets/Editor/LevelEditorWindow.cs`, `Assets/Editor/LevelSimulator.cs`

### 18.2 Creation de 50+ niveaux (Specialiste Data & Economie)

**Zone 3 - Centre-Ouest (niveaux 16-25) :**

| Niv | Plat | Ville | Budget | Objectif |
|-----|------|-------|--------|----------|
| 16-25 | 10 plats regionaux | San-Pedro, Gagnoa, Divo, Soubre, etc. | 250c | 5-7 plats |

**Zone 4 - Nord & Est (niveaux 26-35) :**

| Niv | Plat | Ville | Budget | Objectif |
|-----|------|-------|--------|----------|
| 26-35 | 10 plats regionaux | Odienne, Boundiali, Ferkessedougou, etc. | 300c | 6-8 plats |

**Zone 5+ - Niveaux avances (niveaux 36-50) :**

| Niv | Plat | Ville | Budget | Objectif |
|-----|------|-------|--------|----------|
| 36-50 | 15 plats speciaux | Mix de toutes les villes | 300c | 7-10 plats |

| # | Tache | Critere d'acceptation | Status |
|---|-------|----------------------|--------|
| 18.2.1 | Configurer niveaux 16-25 (Zone 3) | 10 SO_LevelConfig complets | DONE |
| 18.2.2 | Configurer niveaux 26-35 (Zone 4) | 10 SO_LevelConfig complets | DONE |
| 18.2.3 | Configurer niveaux 36-50 (Zone 5+) | 15 SO_LevelConfig complets | DONE |
| 18.2.4 | 35 nouveaux plats avec ingredients | 56 SO_DishData (depasse objectif) | DONE |
| 18.2.5 | ~~50 grilles Mamie pregenerees~~ | Grilles generees au runtime via GridGenerator | N/A |
| 18.2.6 | Sprites ingredients (24 ingredients x 2 etats) | 47 sprites (Raw + Cooked) | DONE |
| 18.2.7 | Courbe de difficulte validee | Validation via "Validate Difficulty Curve" dans Level Editor + export CSV | DONE |

**Fichiers :** `Assets/_Project/ScriptableObjects/Levels/`, `Assets/_Project/ScriptableObjects/Dishes/`

### 18.3 Balancing economie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Status |
|---|-------|----------------------|--------|
| 18.3.1 | Simuler 50 niveaux de progression | EconomyBalanceValidator simule avec LevelSimulator, flux cauris reel | DONE |
| 18.3.2 | Verifier equilibre gains/depenses | Sliding window 10 niveaux : avgEarn > avgSpend partout | DONE |
| 18.3.3 | Tester le filet Credit Mamie | "Simulate Struggling Player" (AI Random) - safety net valide | DONE |
| 18.3.4 | Parametrer via Remote Config | RemoteConfigService backend pret | DONE |
| 18.3.5 | Document d'equilibre | Export CSV + Summary Report depuis EconomyBalanceValidator | DONE |

**Fichiers :** `Assets/Editor/EconomyBalanceValidator.cs` (Window > Mamie Cuisine > Economy Balance Validator)

### 18.4 Systeme d'evenements saisonniers (Developpeur Backend + Data)

| # | Tache | Critere d'acceptation | Status |
|---|-------|----------------------|--------|
| 18.4.1 | Creer `EventManager` | Client + Backend, auto-refresh 5min, pub/sub events | DONE |
| 18.4.2 | CRUD evenements (admin panel) | GET/POST/PATCH/DELETE endpoints complets | DONE |
| 18.4.3 | Evenement "Plat de la semaine" | EventSchedulerService cron lundi 00:00 UTC, rotation 8 plats | DONE |
| 18.4.4 | Structure evenement type | EventConfig entity, date debut/fin, rewards[], is_active | DONE |
| 18.4.5 | Notification push evenement | FCM + PushNotificationManager integration | DONE |
| 18.4.6 | Banniere evenement dans le menu | EventBannerUI avec countdown, progress bar, claim button | DONE |
| 18.4.7 | Recompenses exclusives evenement | Power-ups + cosmetiques (skin_noel, avatar_frame_gold, etc.) documentes | DONE |
| 18.4.8 | Templates pour evenements saisonniers | 5 templates : plat_de_la_semaine, noel, tabaski, fete_des_meres, independence | DONE |

**Fichiers :**
- Backend : `backend/src/modules/events/` (events.service.ts, events.controller.ts, event-templates.ts, event-scheduler.service.ts)
- Unity : `Assets/_Project/Scripts/Gameplay/EventManager.cs`, `Assets/_Project/Scripts/UI/EventBannerUI.cs`

### 18.5 QA & Regression (QA & Outillage)

| # | Tache | Critere d'acceptation | Status |
|---|-------|----------------------|--------|
| 18.5.1 | Test automatise des 50 niveaux | Sprint18_LevelBotTests : 5 tests (Greedy, Random, deadlock, stars, progression) | DONE |
| 18.5.2 | Regression complete du jeu | Sprint18_RegressionTests : 6 tests (dish, fire, ingredients, constants, events, no-mamie) | DONE |
| 18.5.3 | Test memoire et stabilite | Sprint18_MemoryProfileTests : 3 tests (memory leak, consistency, convergence) | DONE |
| 18.5.4 | Validation des transitions entre zones | Sprint18_ZoneTransitionTests : 4 tests (budgets, contiguity, boundaries, counts) | DONE |
| 18.5.5 | Test offline -> online | Sprint18_OfflineSyncTests : 5 tests (queue events, cloud save, transactions, cap, sync) | DONE |

**Fichiers :** `Assets/Tests/EditMode/Sprint18_*.cs` (5 fichiers, 23 tests au total)

---

## Dependances

- Sprint 13 : 20 premiers niveaux
- Sprint 15 : Backend complet
- Sprint 17 : Monetisation

## Livrables fin de sprint

- [x] Level Editor Unity fonctionnel (grille interactive, Play Test, simulation, export)
- [x] 50+ niveaux configures et testes (50 SO_LevelConfig, 56 SO_DishData)
- [x] 5 zones sur la carte de CI
- [x] 35+ plats uniques (56 plats)
- [x] Economie equilibree sur 50 niveaux (EconomyBalanceValidator avec simulation reelle)
- [x] Systeme d'evenements avec "Plat de la semaine" (auto-scheduling cron)
- [x] Templates evenements saisonniers (5 templates)
- [x] Bot de test automatise (23 tests EditMode)
- [x] **MILESTONE : Beta feature-complete**

## Definition of Done

Le jeu a 50+ niveaux jouables et equilibres (Marche + Cuisine uniquement, pas de stage Mamie), l'economie fonctionne sans blocage (valide par simulation AI), les evenements peuvent etre crees et programmes automatiquement. C'est une beta complete prete pour l'optimisation et le lancement.
