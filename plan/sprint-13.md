# Sprint 13 - Carte de Cote d'Ivoire, Progression & 20 Niveaux

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 25-26)
**Agents leads :** Developpeur UI/UX, Specialiste Data & Economie

---

## Objectifs

- Creer la carte illustree interactive de Cote d'Ivoire
- Implementer le systeme de progression geographique
- Configurer et equilibrer 20 niveaux (Zone 1 + debut Zone 2)
- Cahier de recettes (collection)

---

## Taches detaillees

### 13.1 Carte de Cote d'Ivoire (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 13.1.1 | Illustration de la carte (style Wax Moderne) | Carte stylee de la CI avec villes principales visibles |
| 13.1.2 | Navigation scroll/zoom | Pinch to zoom, pan pour naviguer, limites de scroll |
| 13.1.3 | Points de niveaux sur la carte | Icones circulaires sur chaque ville avec le numero de niveau |
| 13.1.4 | Chemin de progression | Ligne pointillee/chemin reliant les niveaux en sequence |
| 13.1.5 | Etat des niveaux visuellement | Verrouille (cadenas), disponible (brillant), complete (etoiles) |
| 13.1.6 | Etoiles sur chaque niveau | 0-3 etoiles affichees sous l'icone du niveau |
| 13.1.7 | Tap sur niveau -> popup info | Nom du plat, ville, best score, etoiles, bouton "Jouer" |
| 13.1.8 | Icone Mamie par ville | Petite icone de la Mamie locale a cote du premier niveau de la zone |
| 13.1.9 | Zoom automatique sur le niveau courant | A l'ouverture de la carte, focus sur le prochain niveau |
| 13.1.10 | Decorations par zone | Elements visuels regionaux (palmiers, montagnes, marches) |

### 13.2 Zones de la carte (Developpeur UI/UX + Data)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 13.2.1 | Zone 1 : Abidjan (niveaux 1-10) | Communes : Cocody, Treichville, Adjame, Yopougon, Marcory + 5 autres |
| 13.2.2 | Zone 2 : Interieur debut (niveaux 11-15) | Bouake, Korhogo, Man, Daloa + 1 autre |
| 13.2.3 | Zones 3+ : placeholder verrouille | Icones avec cadenas "Bientot disponible" |
| 13.2.4 | Transition entre zones | Animation de deplacement sur la carte |

### 13.3 Configuration 20 niveaux (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|

**Zone 1 - Abidjan (niveaux 1-10) :**

| Niv | Plat | Quartier | Ingredients | Budget | Objectif | Defi Mamie |
|-----|------|----------|-------------|--------|----------|-----------|
| 1 | Alloco | Cocody | Banane, Huile, Piment | 150 | 2 plats | Aucun (tuto) |
| 2 | Attieke Poisson | Treichville | Attieke, Poisson, Oignon | 150 | 3 plats | Vite vite (facile) |
| 3 | Garba | Adjame | Attieke, Thon, Huile | 150 | 3 plats | Sans Maggi |
| 4 | Placali sauce graine | Yopougon | Placali, Graine palme, Viande | 150 | 4 plats | Avec les restes |
| 5 | Kedjenou | Marcory | Poulet, Tomate, Aubergine | 150 | 4 plats | Commande speciale |
| 6 | Foutou igname | Abobo | Igname, Sauce graine, Viande | 150 | 4 plats | Vite vite |
| 7 | Riz gras | Port-Bouet | Riz, Tomate, Poulet | 150 | 5 plats | Sans Maggi |
| 8 | Sauce claire | Plateau | Poisson, Gombo, Aubergine | 150 | 5 plats | Gout parfait |
| 9 | Choukouya | Koumassi | Viande, Epices, Oignon | 150 | 5 plats | Avec les restes |
| 10 | Poisson braise | Vridi | Poisson, Piment, Attiéké | 150 | 6 plats | Plat VIP |

**Zone 2 - Interieur (niveaux 11-15) :**

| Niv | Plat | Ville | Ingredients | Budget | Objectif | Defi Mamie |
|-----|------|-------|-------------|--------|----------|-----------|
| 11 | Kabato | Bouake | Farine mais, Eau, Sucre | 200 | 4 plats | Vite vite |
| 12 | To sauce dah | Korhogo | Farine mil, Gombo, Poisson fume | 200 | 5 plats | Sans Maggi |
| 13 | Riz sauce graine | Man | Riz, Graine palme, Crabe | 200 | 5 plats | Commande speciale |
| 14 | Foutou banane | Daloa | Banane, Igname, Sauce | 200 | 5 plats | Gout parfait |
| 15 | Sauce arachide | Bondoukou | Arachide, Poulet, Tomate | 200 | 6 plats | Plat VIP |

| 13.3.1 | Creer les 20 SO_LevelConfig | Chaque niveau avec config complete |
| 13.3.2 | Creer les SO_DishData pour chaque plat | 15 plats uniques avec ingredients |
| 13.3.3 | Creer les SO_IngredientData (30+ ingredients) | Tous les ingredients avec sprites brut/cuit |
| 13.3.4 | Sprites ingredients placeholder | 30+ sprites (brut + cuit = 60 sprites) |
| 13.3.5 | Tester l'equilibre des 20 niveaux | Chaque niveau testable, pas de blocage |
| 13.3.6 | Grilles pregenerees Mamie (20 grilles) | 1 grille par defi Mamie, equilibrees |

### 13.4 Cahier de recettes (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 13.4.1 | Ecran cahier (liste scrollable) | Pages de recettes debloques vs verrouillees |
| 13.4.2 | Page de recette | Illustration du plat, ingredients, recette simplifiee |
| 13.4.3 | Commentaires Mamie manuscrits | Texte style handwriting avec conseil de Mamie |
| 13.4.4 | Score record et etoiles | Best score et etoiles du joueur sur ce niveau |
| 13.4.5 | Bouton "Rejouer" | Acces direct au niveau depuis le cahier |
| 13.4.6 | Compteur de collection | "12/50 recettes debloquees" |
| 13.4.7 | Animation deblocage recette | Effet "tampon" ou "ecriture" quand une nouvelle recette est gagnee |

---

## Dependances

- Sprint 7 : Systeme de niveaux et progression
- Sprint 11 : UI menus, transitions, popups

## Risques

| Risque | Mitigation |
|--------|-----------|
| 20 niveaux = beaucoup de contenu a creer | Utiliser des templates, varier les parametres |
| Carte trop lourde (trop d'elements) | Charger les zones progressivement |
| Equilibrage des niveaux 11-15 (plus dur) | Budget augmente a 200, objectifs raisonnables |

## Livrables fin de sprint

- [ ] Carte interactive de CI avec scroll/zoom
- [ ] 20 niveaux configurés et jouables
- [ ] Progression visuelle sur la carte (etoiles, chemin)
- [ ] 2 zones (Abidjan + interieur debut)
- [ ] 15 plats uniques avec ingredients
- [ ] Cahier de recettes fonctionnel (20 pages)
- [ ] 30+ sprites ingredients placeholder

## Definition of Done

Le joueur peut naviguer sur la carte de CI, voir sa progression, selectionner un niveau parmi 20, le jouer, et voir la recette debloqueee dans son cahier. Les 2 zones sont visuellement distinctes.
