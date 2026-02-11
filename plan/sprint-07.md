# Sprint 7 - Tutoriel & Systeme de Niveaux

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 13-14)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX

---

## Objectifs

- Implementer le tutoriel progressif (niveaux 1-3)
- Creer le systeme de chargement et progression des niveaux
- Configurer les 5 premiers niveaux jouables (Zone Abidjan)
- Systeme de vies (energie de cuisine)

---

## Taches detaillees

### 7.1 Systeme de tutoriel (Developpeur Gameplay + UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 7.1.1 | Creer `TutorialManager` | Systeme de steps sequentiels avec highlight, texte, fleche |
| 7.1.2 | Overlay tutoriel (focus sur une zone) | Masque sombre avec trou sur la zone cible, texte explicatif |
| 7.1.3 | Main pointeur animee | Fleche/doigt anime qui montre ou swiper |
| 7.1.4 | Niveau 1 - Tutoriel marche guide | Steps : "Swipe ici pour echanger" -> "Bravo ! Tu as collecte un ingredient" -> "Remplis ton panier" |
| 7.1.5 | Niveau 1 - Cuisine tres simplifiee | Beaucoup d'ingredients (20+), peu de fillers, objectif bas (2 plats), feu tres lent |
| 7.1.6 | Niveau 1 - Pas de Defi Mamie | Stage 3 skip pour le premier niveau |
| 7.1.7 | Niveau 2 - Marche libre + cuisine guidee | Introduction des fillers : "Ces cubes Maggi donnent un bonus !" |
| 7.1.8 | Niveau 2 - Premier Defi Mamie simple | Contrainte legere, grille favorable |
| 7.1.9 | Niveau 3 - Introduction tuiles speciales | "Match 4 tuiles pour creer un Elan !" + demonstration |
| 7.1.10 | Niveau 3 - Gameplay complet | Le joueur est autonome, tous les systemes actifs |
| 7.1.11 | Flag tutoriel complete | Enregistre que le joueur a fini le tuto, ne plus le montrer |

### 7.2 Systeme de niveaux (Architecte Systemes)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 7.2.1 | Creer `LevelManager` | Charge la config du niveau (SO_LevelConfig), gere la progression |
| 7.2.2 | Chargement dynamique des niveaux | Depuis les ScriptableObjects ou Remote Config |
| 7.2.3 | Progression lineaire | Niveau N+1 debloque quand niveau N complete (minimum 1 etoile) |
| 7.2.4 | Systeme de rejouabilite | Possibilite de rejouer un niveau deja complete |
| 7.2.5 | Sauvegarde progression locale | PlayerPrefs chiffre : niveau courant, best stars par niveau, best score |
| 7.2.6 | Sync progression avec backend | PUT /player/progress apres chaque niveau complete |

### 7.3 Systeme de vies (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 7.3.1 | Creer `LivesManager` | 5 vies max, -1 par echec de stage |
| 7.3.2 | Regeneration : 1 vie / 30 minutes | Timer en arriere-plan, calcul correct meme app fermee |
| 7.3.3 | Affichage vies dans le HUD | Icones flammes + timer de regeneration |
| 7.3.4 | Bloquer le jeu a 0 vies | Popup : "Plus d'energie ! Attends 30 min ou regarde une pub" |
| 7.3.5 | Option pub recompensee pour 1 vie | Placeholder (integration reelle au sprint 17) |
| 7.3.6 | Vies thematisees "Energie de cuisine" | Flammes visuelles, pas des coeurs generiques |

### 7.4 Configuration niveaux 1-5 (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 7.4.1 | Niveau 1 : Alloco (Cocody) | Banane plantain + Huile + Piment, budget 150, objectif 2 plats |
| 7.4.2 | Niveau 2 : Attieke Poisson (Treichville) | Attieke + Poisson + Oignon, budget 150, objectif 3 plats |
| 7.4.3 | Niveau 3 : Garba (Adjame) | Attieke + Thon + Huile, budget 150, objectif 3 plats |
| 7.4.4 | Niveau 4 : Placali sauce graine (Yopougon) | Placali + Graine palme + Viande, budget 150, objectif 4 plats |
| 7.4.5 | Niveau 5 : Kedjenou (Marcory) | Poulet + Tomate + Aubergine, budget 150, objectif 4 plats |
| 7.4.6 | Courbe de difficulte | Objectif plats augmente, feu accelere legerement, budget constant |

---

## Dependances

- Sprint 6 : Flow complet 1 niveau valide
- Sprint 3 : Backend auth + API game

## Risques

| Risque | Mitigation |
|--------|-----------|
| Tutoriel trop long/ennuyeux | Max 3 minutes, skip possible apres premier message |
| Vies frustrantes pour les joueurs | Credit Mamie comme filet de securite (sprint 9) |
| Courbe de difficulte mal calibree | Parametres dans SO, ajustable sans rebuild |

## Livrables fin de sprint

- [ ] Tutoriel guide (niveaux 1-3) jouable et comprehensible
- [ ] 5 niveaux configures et jouables (Zone Abidjan)
- [ ] Systeme de progression (deblocage niveau par niveau)
- [ ] Systeme de vies (5 max, regen 30 min)
- [ ] Sauvegarde locale + sync backend
- [ ] Courbe de difficulte progressive

## Definition of Done

Un nouveau joueur peut installer l'app, suivre le tutoriel guide, comprendre le jeu, et jouer les 5 premiers niveaux en sequence avec une difficulte progressive. Les vies limitent le nombre de tentatives.
