# Sprint 5 - Grid Engine Cuisine (Match Recette)

**Phase :** Prototype
**Duree :** 2 semaines (Semaines 9-10)
**Agents leads :** Developpeur Gameplay

---

## Objectifs

- Implementer la mecanique signature "match recette" (3 ingredients differents = 1 plat)
- Systeme de fillers avec leurs effets
- Jauge de feu (timer deguise)
- Grille 6x7 generee a partir du panier du marche

---

## Taches detaillees

### 5.1 Generation de la grille cuisine (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.1.1 | Creer `KitchenGridGenerator` | Genere grille 6x7 a partir du panier (ingredients + fillers) |
| 5.1.2 | Repartition aleatoire des ingredients | Ingredients du panier places aleatoirement sur la grille |
| 5.1.3 | Remplissage par fillers | Cases restantes remplies selon les poids (charbon 20%, maggi 20%, piment 15%, eau 15%, ustensile 30%) |
| 5.1.4 | Prevention matchs initiaux (recette et filler) | Aucun match recette ni match filler de 3 a la generation |
| 5.1.5 | Garantir au moins 1 coup jouable | Algorithme de validation post-generation |

### 5.2 Match Recette (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.2.1 | Implementer `RecipeMatchDetector` | Detecte 3 tuiles adjacentes en ligne qui sont les 3 ingredients differents de la recette |
| 5.2.2 | Detection horizontale | 3 ingredients differents alignes horizontalement |
| 5.2.3 | Detection verticale | 3 ingredients differents alignes verticalement |
| 5.2.4 | Toute permutation valide | ABC = BCA = CAB = ACB = BAC = CBA |
| 5.2.5 | Production de plat | Match recette detecte -> animation fusion doree -> compteur plats +1 |
| 5.2.6 | Animation production plat | Fusion doree (1.0s), vapeur, gresillement, moment star |
| 5.2.7 | Ingredients ne matchent PAS entre eux | 3 attieke alignes = rien (pas de match classique pour ingredients) |
| 5.2.8 | Compteur de plats produits | Affichage X/Y plats (ex: 3/5 Garbas) |

### 5.3 Match Filler classique (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.3.1 | Detection match filler | 3 fillers identiques alignes = match classique |
| 5.3.2 | Effet Charbon | Match charbon = jauge feu +15% |
| 5.3.3 | Effet Maggi | Match maggi = prochain plat vaut x2 points |
| 5.3.4 | Effet Piment | Match piment = multiplicateur x2 pendant 8 secondes |
| 5.3.5 | Effet Eau | Match eau = detruit tous les fillers dans un rayon de 2 cases (ingredients epargnes) |
| 5.3.6 | Effet Ustensile | Match ustensile = points basiques (5 pts) |
| 5.3.7 | Indicateur d'effet actif | UI montrant les bonus actifs (Maggi x2, Piment x2) |

### 5.4 Protection des ingredients (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.4.1 | Tuiles speciales en cuisine : fillers ONLY | Elan, Explosion, Tornade ne detruisent QUE les fillers |
| 5.4.2 | Ingredients epargnés par les effets | Les ingredients dans la zone d'effet restent en place |
| 5.4.3 | Gravite post-destruction | Seuls les fillers disparaissent, ingredients glissent vers le bas |
| 5.4.4 | Densite d'ingredients augmente | Apres destruction fillers, ingredients se rapprochent naturellement |

### 5.5 Jauge de feu (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.5.1 | Creer `FireGauge` | Jauge 0-100% avec 5 zones (Froid, Tiede, OK, Bon, Chaud) |
| 5.5.2 | Baisse continue | Le feu baisse quand le joueur ne matche pas (2s d'inactivite) |
| 5.5.3 | Baisse progressive | 30 premieres secondes = baisse lente, puis acceleration |
| 5.5.4 | Boost match recette | +20% de la jauge |
| 5.5.5 | Boost match filler | +5% de la jauge |
| 5.5.6 | Boost match charbon | +15% de la jauge |
| 5.5.7 | Boost cascade | Cascade maintient le feu, x3+ = +10% |
| 5.5.8 | Multiplicateur par zone | Froid x0, Tiede x0.5, OK x1, Bon x2, Chaud x3 |
| 5.5.9 | Zone danger (Froid) | 5 secondes pour matcher avant extinction |
| 5.5.10 | Extinction = game over | Feu a 0 = stage echoue |
| 5.5.11 | Affichage visuel vertical | Barre verticale a gauche avec couleurs par zone |

### 5.6 Cascades cuisine et nouvelles tuiles (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.6.1 | Pool de reserve | Contient ingredients restants du panier + fillers aleatoires |
| 5.6.2 | Rarefaction des ingredients | Plus on avance, moins d'ingredients dans le pool |
| 5.6.3 | Cascades recette automatiques | Cascade qui produit un plat = match recette automatique |
| 5.6.4 | Cascades filler automatiques | Cascade qui matche 3 fillers = effet active automatiquement |

### 5.7 Guidage visuel (Developpeur Gameplay + UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 5.7.1 | Lueur doree entre 2 ingredients adjacents differents | Indication visuelle quand 2/3 de la recette sont adjacents |
| 5.7.2 | Surbrillance coup filler apres inactivite | Si aucun coup recette, montrer un coup filler apres 5s |
| 5.7.3 | Affichage recette permanente | Au-dessus de la grille : icones des 3 ingredients + objectif |

---

## Dependances

- Sprint 4 : Grid Engine marche (detection matchs, cascades, tuiles speciales)
- Sprint 4 : Panier avec ingredients collectes

## Risques

| Risque | Mitigation |
|--------|-----------|
| Match recette pas intuitif | Tests utilisateurs des ce sprint, ajuster le guidage visuel |
| Grille bloquee (aucun coup possible) | Detection deadlock + option melanger grille |
| Equilibre feu trop dur/facile | Parametres dans ScriptableObject, ajustable facilement |

## Livrables fin de sprint

- [ ] Grille cuisine 6x7 generee depuis le panier
- [ ] Match recette fonctionnel (3 ingredients differents = 1 plat)
- [ ] 5 types de fillers avec effets
- [ ] Ingredients proteges des destructions speciales
- [ ] Jauge de feu avec 5 zones et multiplicateurs
- [ ] Cascades cuisine (recette + filler)
- [ ] Guidage visuel (lueur doree, surbrillance)
- [ ] Scene "KitchenPrototype" jouable
- [ ] 15+ tests unitaires pour RecipeMatchDetector

## Definition of Done

On peut jouer un stage Cuisine complet : grille generee depuis un panier simule, matcher 3 ingredients differents pour produire des plats, matcher des fillers pour les bonus, gerer la jauge de feu. Le stage se termine par victoire (objectif atteint) ou echec (feu eteint).
