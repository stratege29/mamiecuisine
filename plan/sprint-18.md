# Sprint 18 - 50+ Niveaux, Balancing & Systeme d'Evenements

**Phase :** Beta
**Duree :** 2 semaines (Semaines 35-36)
**Agents leads :** Specialiste Data & Economie, QA & Outillage

---

## Objectifs

- Creer et equilibrer 50+ niveaux (Zones 1-4)
- Systeme d'evenements saisonniers
- Outil de level design dans l'editeur Unity
- Balancing global de l'economie et de la difficulte
- **MILESTONE : Beta feature-complete**

---

## Taches detaillees

### 18.1 Level Editor Unity (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 18.1.1 | Fenetre editeur custom | Window > Mamie Cuisine > Level Editor |
| 18.1.2 | Grille visuelle drag-and-drop | Placer/retirer des tuiles sur grille 7x8 ou 6x7 |
| 18.1.3 | Configuration plat | Dropdown 3 ingredients, couleurs auto |
| 18.1.4 | Sliders parametres | Budget marche, objectif plats, vitesse feu |
| 18.1.5 | Configuration Mamie | Type defi, nom Mamie, difficulte |
| 18.1.6 | Bouton "Play Test" | Lancer le niveau directement dans l'editeur |
| 18.1.7 | Simulation auto (100 runs) | Taux de reussite estime, score moyen, distribution etoiles |
| 18.1.8 | Export JSON | Genere le JSON du niveau pour Remote Config |
| 18.1.9 | Import depuis JSON | Charger un niveau depuis un fichier JSON |
| 18.1.10 | Batch generation | Generer N niveaux avec difficulte croissante |

### 18.2 Creation de 50+ niveaux (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|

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

| 18.2.1 | Configurer niveaux 16-25 (Zone 3) | 10 SO_LevelConfig complets |
| 18.2.2 | Configurer niveaux 26-35 (Zone 4) | 10 SO_LevelConfig complets |
| 18.2.3 | Configurer niveaux 36-50 (Zone 5+) | 15 SO_LevelConfig complets |
| 18.2.4 | 35 nouveaux plats avec ingredients | SO_DishData + SO_IngredientData |
| 18.2.5 | 50 grilles Mamie pregenerees | Equilibrees et testees |
| 18.2.6 | Sprites ingredients (35 plats x 3 x 2 = 210 sprites) | Placeholder puis remplacement art final |
| 18.2.7 | Courbe de difficulte validee | Simulation auto : taux reussite 1er essai : 70% (debut) -> 40% (fin) |

### 18.3 Balancing economie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 18.3.1 | Simuler 50 niveaux de progression | Flux cauris : le joueur ne doit jamais etre bloque si il joue bien |
| 18.3.2 | Verifier equilibre gains/depenses | Budget marche + power-ups < gains moyens par niveau |
| 18.3.3 | Tester le filet Credit Mamie | Scenario : joueur qui echoue beaucoup, jamais completement bloque |
| 18.3.4 | Parametrer via Remote Config | Tous les parametres economiques modifiables a distance |
| 18.3.5 | Document d'equilibre | Spreadsheet avec flux cauris sur 50 niveaux |

### 18.4 Systeme d'evenements saisonniers (Developpeur Backend + Data)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 18.4.1 | Creer `EventManager` | Charge les evenements actifs depuis le backend |
| 18.4.2 | CRUD evenements (admin panel) | Creer, modifier, programmer, activer des evenements |
| 18.4.3 | Evenement "Plat de la semaine" | 1 niveau temporaire avec recompenses exclusives |
| 18.4.4 | Structure evenement type | Date debut/fin, niveau(x) special(aux), recompenses, conditions |
| 18.4.5 | Notification push evenement | "Nouveau plat de la semaine : Sauce claire !" |
| 18.4.6 | Banniere evenement dans le menu | Banniere animee avec countdown |
| 18.4.7 | Recompenses exclusives evenement | Cauris bonus, cosmetiques temporaires |
| 18.4.8 | Templates pour evenements saisonniers | Noel, Tabaski, Fete des Meres, Independence (pre-configures) |

### 18.5 QA & Regression (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 18.5.1 | Test automatise des 50 niveaux | Bot qui joue chaque niveau, detecte les blocages |
| 18.5.2 | Regression complete du jeu | Tous les systemes testes ensemble |
| 18.5.3 | Test de la boucle complete sur 3h | Session longue sans crash ni memory leak |
| 18.5.4 | Validation des transitions entre zones | Changement de zone fluide, assets charges |
| 18.5.5 | Test offline -> online | Jouer offline, reconnecter, tout synchronise |

---

## Dependances

- Sprint 13 : 20 premiers niveaux
- Sprint 15 : Backend complet
- Sprint 17 : Monetisation

## Livrables fin de sprint

- [ ] Level Editor Unity fonctionnel
- [ ] 50+ niveaux configures et testes
- [ ] 5 zones sur la carte de CI
- [ ] 35+ plats uniques
- [ ] Economie equilibree sur 50 niveaux
- [ ] Systeme d'evenements avec "Plat de la semaine"
- [ ] Templates evenements saisonniers
- [ ] Bot de test automatise
- [ ] **MILESTONE : Beta feature-complete**

## Definition of Done

Le jeu a 50+ niveaux jouables et equilibres, l'economie fonctionne sans blocage, les evenements peuvent etre crees et programmes. C'est une beta complete prete pour l'optimisation et le lancement.
