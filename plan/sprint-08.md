# Sprint 8 - Systeme Mamie (Boss) & Contraintes

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 15-16)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX

---

## Objectifs

- Implementer le Stage 3 "Defi Mamie" avec grille pregeneree
- Creer les 6 types de contraintes de defi
- Systeme de personnages Mamie (portraits, dialogues, personnalites)
- Recompenses boss (Etoiles Mamie, ingredients legendaires)

---

## Taches detaillees

### 8.1 Systeme de defi Mamie (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.1.1 | Creer `MamieChallengeManager` | Orchestre le stage 3 : intro Mamie -> contrainte -> grille -> resultat |
| 8.1.2 | Grille pregeneree (pas liee au marche) | Grille 6x7 chargee depuis SO_LevelConfig.mamie.grid_preset |
| 8.1.3 | Systeme de contraintes modulaire | Interface `IMamieConstraint` avec Apply() et Validate() |
| 8.1.4 | Multiplicateur global x1.5 sur les points | Score Mamie = score cuisine * 1.5 |
| 8.1.5 | Gratuite de rejeu | Echec Mamie = rejeu gratuit (pas de cout en cauris, pas de vie perdue) |

### 8.2 Les 6 types de defis (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.2.1 | "Sans Maggi !" | Cubes Maggi = obstacles (bloquent cases, detruits par Explosion/Tornade) |
| 8.2.2 | "Vite vite !" | Jauge de feu baisse 2x plus vite |
| 8.2.3 | "Avec les restes" | Tres peu d'ingredients, beaucoup de fillers sur la grille |
| 8.2.4 | "Plat VIP" | Recette demande 4 ingredients (aligner 4 differents) |
| 8.2.5 | "Commande speciale" | Nombre limite de moves (ex: 3 plats en 15 moves), pas de jauge de feu |
| 8.2.6 | "Gout parfait" | Jauge de feu doit rester en zone verte 80% du temps, compteur qualite |

### 8.3 Obstacles "Sans Maggi" (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.3.1 | Creer `ObstacleTile` | Tuile qui occupe une case mais ne peut pas etre swipee ni matchee |
| 8.3.2 | Visuel obstacle | Aspect distinct (cadenas, X rouge, ou Maggi barre) |
| 8.3.3 | Destruction par tuile speciale adjacente | Explosion/Tornade a cote detruit l'obstacle |
| 8.3.4 | Libération de la case | Case redevient vide, gravite s'applique |

### 8.4 Mode "Commande speciale" - Moves limites (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.4.1 | Compteur de moves | Chaque swap = -1 move, affichage compteur |
| 8.4.2 | Pas de jauge de feu | En mode moves, le feu est desactive |
| 8.4.3 | Fin quand moves = 0 | Si objectif pas atteint et moves = 0 : echec |

### 8.5 Personnages Mamie (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.5.1 | Creer le systeme de dialogues Mamie | Bulle de texte + portrait, texte defilant, tap pour continuer |
| 8.5.2 | Dialogue d'introduction Mamie | "Ah petit(e), tu crois tu sais cuisiner la ?" + annonce contrainte |
| 8.5.3 | Dialogue de victoire | Reaction selon etoiles (moue, sourire, danse) |
| 8.5.4 | Dialogue d'echec | "C'est pas grave, recommence !" |
| 8.5.5 | Bandeau Mamie pendant le defi | 15% haut ecran, visage + bulle contrainte, disparait apres 3s |
| 8.5.6 | Portraits placeholder pour 6 Mamies | Adjoua, Affoue, Lou, Awa, Therese, Kadi |
| 8.5.7 | Creer SO_MamieData pour chaque Mamie | Nom, ville, personnalite, phrases intro/victoire/echec |

### 8.6 Recompenses Mamie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 8.6.1 | Creer `MamieStarsManager` | Monnaie rare, accumulation au fil des victoires boss |
| 8.6.2 | Recompense victoire (1-2 etoiles) | 150 cauris + 1 Etoile Mamie |
| 8.6.3 | Recompense parfaite (3 etoiles) | 150 cauris + 1 Etoile Mamie + 1 Ingredient Legendaire aleatoire |
| 8.6.4 | Creer les 3 ingredients legendaires (data) | Adjovan (joker), Kankankan (feu eternel), Sel du village (double portion) |
| 8.6.5 | Stockage inventaire legendaires | Table inventory backend, affichage cote client |

---

## Dependances

- Sprint 5 : Grid Engine cuisine (match recette, jauge de feu)
- Sprint 6 : Flow de niveau complet
- Sprint 7 : Systeme de niveaux

## Risques

| Risque | Mitigation |
|--------|-----------|
| "Plat VIP" (4 ingredients) trop difficile | Grille pregeneree tres favorable, tester |
| "Commande speciale" frustrant | Nombre de moves genereux, tester l'equilibre |
| Trop de systemes de contraintes a tester | Prioriser 3 contraintes d'abord (Sans Maggi, Vite, Restes) |

## Livrables fin de sprint

- [ ] Stage 3 Defi Mamie jouable avec grille pregeneree
- [ ] 6 types de contraintes implementes
- [ ] Systeme d'obstacles (Sans Maggi)
- [ ] Mode moves limites (Commande speciale)
- [ ] Dialogues Mamie (intro, victoire, echec)
- [ ] Bandeau Mamie pendant le defi
- [ ] Recompenses : cauris, Etoiles Mamie, ingredients legendaires
- [ ] 6 portraits Mamie placeholder

## Definition of Done

Le joueur peut terminer un niveau complet (marche + cuisine + defi Mamie) avec une contrainte active. La Mamie locale apparait avec ses dialogues. Les recompenses sont attribuees selon la performance.
