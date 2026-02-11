# Sprint 10 - Jauge de Feu Polish, Scoring Final & Etoiles

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 19-20)
**Agents leads :** Developpeur Gameplay, Developpeur UI/UX

---

## Objectifs

- Polir la jauge de feu (visuels, feedback, equilibrage)
- Finaliser le systeme de scoring (tous les multiplicateurs)
- Systeme d'etoiles complet pour les 3 stages
- Score global du niveau et logique "maillon faible"
- Animations de feedback score (popups, compteurs)

---

## Taches detaillees

### 10.1 Jauge de feu - Polish visuel (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.1.1 | Refonte visuelle de la jauge | Barre verticale avec gradient de couleur par zone, particules de flamme |
| 10.1.2 | Zone Chaud : halo rouge-or autour de la grille | Effet visuel quand la jauge est en zone max |
| 10.1.3 | Zone Froid : ecran s'assombrit, givre aux bords | Sensation de danger imminente |
| 10.1.4 | Zone Eteint : animation d'extinction | Flamme s'eteint, fumee, ecran gris |
| 10.1.5 | Transitions douces entre zones | Lerp des couleurs et effets, pas de coupure brutale |
| 10.1.6 | Label de zone dynamique | Texte "CHAUD!", "TIEDE...", "DANGER!" qui apparait aux changements |

### 10.2 Jauge de feu - Equilibrage (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.2.1 | Parametrer fire_decay_speed dans SO_LevelConfig | Chaque niveau peut avoir sa propre vitesse de baisse |
| 10.2.2 | Courbe de baisse progressive | 0-30s: lente, 30-60s: normale, 60s+: rapide |
| 10.2.3 | Zone de demarrage configurable | OK par defaut, Vert avec Allume-feu |
| 10.2.4 | Tester l'equilibre sur 5 niveaux | Victoire en 1 etoile atteignable par 80% des joueurs, 3 etoiles par 10% |
| 10.2.5 | Remote Config pour fire_decay | Ajustable sans mise a jour app |

### 10.3 Scoring final (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.3.1 | Score plat de base | 100 points par plat produit |
| 10.3.2 | Multiplicateur zone feu | Tiede x0.5, OK x1, Bon x2, Chaud x3 |
| 10.3.3 | Bonus plat par cascade automatique | +50 points par plat produit en cascade |
| 10.3.4 | Points fillers | Charbon 10, Maggi 20, Piment 15, Eau 10, Ustensile 5 |
| 10.3.5 | Effet Maggi (x2 prochain plat) | Indicateur actif, doublement du score du prochain plat |
| 10.3.6 | Effet Piment (x2 global 8s) | Timer visible, tous les points doubles pendant la duree |
| 10.3.7 | Bonus cascade x3 | +200 points |
| 10.3.8 | Bonus cascade x5+ | +500 points + animation "DJAKOUADJO!" |
| 10.3.9 | Multiplicateur Defi Mamie (x1.5) | Tous les points x1.5 pendant le stage boss |
| 10.3.10 | Score total du niveau | Somme des scores des 3 stages |

### 10.4 Systeme d'etoiles (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.4.1 | Calcul etoiles par stage | 1: objectif atteint, 2: feu moyen >= Bon, 3: feu >= Chaud + 2 cascades x3 |
| 10.4.2 | Tracking feu moyen | Moyenne ponderee de la zone de feu pendant tout le stage |
| 10.4.3 | Tracking cascades x3+ | Compteur de cascades de 3+ etapes |
| 10.4.4 | Etoiles du niveau = minimum des 3 stages | Maillon faible determine la note globale |
| 10.4.5 | Sauvegarde best stars par niveau | Max entre ancien et nouveau score |
| 10.4.6 | Total d'etoiles du joueur | Somme de toutes les best stars |

### 10.5 Feedback visuel du score (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.5.1 | Score popup flottant | "+100" qui flotte vers le haut et disparait a chaque match |
| 10.5.2 | Popup multiplicateur | "x2!", "x3!" en couleur vive quand multiplicateur actif |
| 10.5.3 | Compteur score anime | Score total en haut qui s'incremente avec effet "counter roll" |
| 10.5.4 | Texte "COMBO x3!" | Apparait au centre avec effet de flammes |
| 10.5.5 | Texte "DJAKOUADJO!" | Cascade x5+, ecran tremble, texte enorme, animation de folie |
| 10.5.6 | Animation etoiles fin de stage | Etoiles apparaissent une par une avec son et eclat |
| 10.5.7 | Ecran resultat ameliore | Score final, etoiles animees, cauris gagnes, comparaison best score |

### 10.6 Detection de deadlock (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 10.6.1 | Detection "plus de coups possibles" | Scanner la grille : si aucun swap ne produit un match (recette ou filler) |
| 10.6.2 | Melange automatique | Si deadlock, redistribuer aleatoirement les tuiles avec animation |
| 10.6.3 | Si deadlock persiste apres 3 melanges | Echec du stage avec message explicatif |

---

## Dependances

- Sprint 5 : Jauge de feu basique
- Sprint 6 : Scoring basique
- Sprint 8 : Defi Mamie (multiplicateur x1.5)

## Risques

| Risque | Mitigation |
|--------|-----------|
| Scoring trop complexe (joueur ne comprend pas) | Affichage simplifie, popups clairs |
| Equilibre etoiles (trop facile/dur pour 3 etoiles) | Playtests, parametres dans Remote Config |
| Deadlock frequent en cuisine | Garantir au moins 1 coup possible a la generation |

## Livrables fin de sprint

- [ ] Jauge de feu polie visuellement (5 zones, effets, transitions)
- [ ] Scoring complet avec tous les multiplicateurs
- [ ] Systeme d'etoiles fonctionnel (par stage et par niveau)
- [ ] Feedbacks visuels (popups score, combos, DJAKOUADJO!)
- [ ] Detection et resolution des deadlocks
- [ ] Equilibrage teste sur 5 niveaux
- [ ] Remote Config pour ajuster feu et scoring

## Definition of Done

Le joueur voit clairement son score progresser avec des feedbacks visuels excitants. Les etoiles recompensent la maitrise. La jauge de feu est visuellement riche et lisible. Pas de deadlock non gere.
