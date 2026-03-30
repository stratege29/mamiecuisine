# Sprint 8 - Systeme Mamie (Boss) & Contraintes

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 15-16)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX
**Statut : 70% — BLOQUE** — Composants Mamie implementes (contraintes, dialogues, recompenses) mais Stage 3 NON INTEGRE dans le flow de niveau. PlatVIP non fonctionnel (detector hardcode 3 ingredients).

---

## Objectifs

- Implementer le Stage 3 "Defi Mamie" avec grille pregeneree
- Creer les 6 types de contraintes de defi
- Systeme de personnages Mamie (portraits, dialogues, personnalites)
- Recompenses boss (Etoiles Mamie, ingredients legendaires)

---

## Statut reel apres verification

### DECISION : Stage 3 Mamie RETIRE du flow

Le jeu fonctionne avec **2 stages** (Marche + Cuisine). Le Stage 3 Mamie est implemente en standalone mais **n'est PAS connecte** au LevelFlowManager. `skipMamieChallenge = true` par defaut dans SO_LevelConfig.

Les composants Mamie (dialogues, contraintes, recompenses) restent dans le code pour integration future si necessaire.

---

## Taches detaillees

### 8.1 Systeme de defi Mamie (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.1.1 | Creer `MamieChallengeManager` | Orchestre stage 3 | FAIT (973 LOC, standalone) |
| 8.1.2 | Grille pregeneree | Pas liee au marche | FAIT (BuildDefaultBasket()) |
| 8.1.3 | Systeme contraintes modulaire | Interface IMamieConstraint | FAIT (44 LOC) |
| 8.1.4 | Multiplicateur global x1.5 | FinalScore = score * 1.5 | FAIT |
| 8.1.5 | Gratuite de rejeu | Pas de cout cauris/vie | FAIT |
| 8.1.6 | **Integration dans LevelFlowManager** | **Market → Kitchen → Mamie → Result** | **NON FAIT** — flow = Market → Kitchen → Result seulement |

### 8.2 Les 6 types de defis (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.2.1 | "Sans Maggi !" | Obstacles, detruits par Explosion/Tornade | FAIT (104 LOC) |
| 8.2.2 | "Vite vite !" | Feu baisse 2x plus vite | FAIT (52 LOC) |
| 8.2.3 | "Avec les restes" | 15% ingredients, beaucoup fillers | FAIT (133 LOC) |
| 8.2.4 | "Plat VIP" | Recette 4 ingredients | **CASSE** — RecipeMatchDetector hardcode pour 3 (triplets) |
| 8.2.5 | "Commande speciale" | 15 moves limites, pas de feu | FAIT (89 LOC) |
| 8.2.6 | "Gout parfait" | 80% temps en zone Good/Hot | FAIT (94 LOC) |

### 8.3 Obstacles "Sans Maggi" (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.3.1 | ObstacleTile | Case non-swipable | FAIT (TileType.Obstacle) |
| 8.3.2 | Visuel obstacle | Aspect distinct | PARTIEL (gris placeholder, pas de sprite dedie) |
| 8.3.3 | Destruction par speciale | Explosion/Tornade detruit | FAIT |
| 8.3.4 | Liberation case | Gravite s'applique | FAIT |

### 8.4 Mode "Commande speciale" (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.4.1 | Compteur moves | Chaque swap = -1 | FAIT |
| 8.4.2 | Pas de feu | StopFire() | FAIT |
| 8.4.3 | Fin quand moves = 0 | Echec si objectif pas atteint | FAIT |

### 8.5 Personnages Mamie (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.5.1 | Systeme dialogues | Bulle texte, typing effect, tap continuer | FAIT (MamieDialogueUI.cs, 414 LOC) |
| 8.5.2 | Dialogue introduction | Annonce contrainte | FAIT |
| 8.5.3 | Dialogue victoire | Reaction selon etoiles | FAIT |
| 8.5.4 | Dialogue echec | Message encourageant | FAIT |
| 8.5.5 | Bandeau Mamie | Slide-in, auto-hide 3s | FAIT (355 LOC, pas auto-wire dans Editor) |
| 8.5.6 | Portraits 6 Mamies | Sprites placeholder | **NON FAIT** — assets SO ont portrait: {fileID: 0} vide |
| 8.5.7 | SO_MamieData | Nom, ville, personnalite, phrases | FAIT (184 LOC, dialogues multi-couches) |

### 8.6 Recompenses Mamie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 8.6.1 | MamieStarsManager | Monnaie rare | FAIT (315 LOC) |
| 8.6.2 | Recompense victoire | 150 cauris + 1 Etoile Mamie | FAIT |
| 8.6.3 | Recompense parfaite 3★ | + Ingredient Legendaire | FAIT |
| 8.6.4 | 3 legendaires | Adjovan, Kankankan, Sel du Village | FAIT |
| 8.6.5 | Stockage inventaire | PlayerPrefs comma-separated | FAIT |

---

## Problemes critiques identifies

### 1. Stage 3 NON INTEGRE dans le flow (CRITIQUE)
- `LevelFlowManager` n'a pas de `StartMamiePhase()`
- Le flow va directement Market → Kitchen → Victory/Defeat
- `SO_LevelConfig.skipMamieChallenge = true` par defaut
- **Decision** : Le jeu fonctionne avec 2 stages. Le Stage 3 est retire du flow.

### 2. PlatVIP non fonctionnel (CRITIQUE)
- `RecipeMatchDetector` est hardcode pour des triplets (3 ingredients)
- `_tripletBuffer = new TileType[3]`, `_tileBuffer = new IMatchable[3]`
- Le constraint PlatVIP configure 4 ingredients mais le detector ne les trouvera jamais
- **Impact** : La contrainte "Plat VIP" est inutilisable en l'etat

### 3. Portraits Mamie vides (MOYEN)
- Les 6 assets SO_MamieData ont `portrait: {fileID: 0}`
- Aucun sprite portrait trouve dans le projet
- Le systeme utilise le fallback faceParts (Live2D) pour l'affichage

### 4. Obstacle sprite manquant (MINEUR)
- TileType.Obstacle existe mais pas de sprite dedie
- Rendu en gris placeholder (Color 0.3, 0.3, 0.3)

### 5. MamieBannerUI pas auto-wiree (MINEUR)
- Le composant existe mais HudPrefabWiringEditor ne le connecte pas automatiquement

---

## Fichiers livres (code existant, non integre dans flow)

### Gameplay (9 fichiers — 2,267 LOC)
| Fichier | Lignes | Description | Integre ? |
|---------|--------|-------------|-----------|
| `MamieChallengeManager.cs` | 973 | Orchestrateur Stage 3 | Non (standalone) |
| `MamieStarsManager.cs` | 315 | Etoiles Mamie, legendaires | Oui (recompenses) |
| `PlatVIPConstraint.cs` | 134 | Recette 4 ingredients | Non (detector incompatible) |
| `AvecLesRestesConstraint.cs` | 133 | 15% ingredients | Oui (standalone) |
| `SansMaggiConstraint.cs` | 104 | Obstacles sur grille | Oui (standalone) |
| `GoutParfaitConstraint.cs` | 94 | 80% temps zone Good/Hot | Oui (standalone) |
| `CommandeSpecialeConstraint.cs` | 89 | Moves limites | Oui (standalone) |
| `ViteViteConstraint.cs` | 52 | Fire decay 2x | Oui (standalone) |
| `IMamieConstraint.cs` | 44 | Interface contrainte | Oui |

### UI (3 fichiers — 1,004 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MamieDialogueUI.cs` | 414 | Dialogues typing effect |
| `MamieBannerUI.cs` | 355 | Bandeau annonce contrainte |
| `MoveCounterUI.cs` | 235 | Compteur moves |

### Tests (1 fichier — 469 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MamieChallengeConstraintTests.cs` | 469 | 6 contraintes testees |

---

## Dependances

- Sprint 5 : Grid Engine cuisine
- Sprint 6 : Flow de niveau complet
- Sprint 7 : Systeme de niveaux

## Livrables fin de sprint

- [ ] ~~Stage 3 Defi Mamie dans le flow~~ (RETIRE — jeu a 2 stages)
- [x] 5/6 types de contraintes implementes (PlatVIP casse)
- [x] Systeme d'obstacles (Sans Maggi)
- [x] Mode moves limites (Commande speciale)
- [x] Dialogues Mamie (intro, victoire, echec)
- [x] Bandeau Mamie (pas auto-wire)
- [x] Recompenses : cauris, Etoiles Mamie, legendaires
- [ ] ~~6 portraits Mamie~~ (assets vides, fallback faceParts utilise)

## Definition of Done

~~Le joueur peut terminer un niveau complet (marche + cuisine + defi Mamie).~~

**Statut reel** : Le jeu fonctionne avec 2 stages (Marche + Cuisine). Les composants Mamie sont implementes en standalone mais pas integres dans le flow principal. Le systeme de recompenses Mamie (etoiles, legendaires) fonctionne via d'autres mecaniques (VoiceManager, dialogues gameplay).
