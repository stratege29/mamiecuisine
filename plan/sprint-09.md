# Sprint 9 - Economie Cauris & Power-ups

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 17-18)
**Agents leads :** Specialiste Data & Economie, Developpeur Gameplay

---

## Objectifs

- Implementer le systeme economique complet (cauris)
- Creer les 5 power-ups achetables
- Implementer les 3 ingredients legendaires (utilisation en jeu)
- Systeme de Credit Mamie (filet de securite)
- Connexion quotidienne et recompenses

---

## Taches detaillees

### 9.1 Systeme de cauris (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.1.1 | Creer `CaurisManager` | Portefeuille global persistant, autorite serveur |
| 9.1.2 | Cadeau de bienvenue | 500 cauris a la premiere connexion |
| 9.1.3 | Gains par stage (selon etoiles) | 1 etoile: 20c, 2 etoiles: 35c, 3 etoiles: 50c |
| 9.1.4 | Bonus completion niveau | +100 cauris quand les 3 stages sont complete |
| 9.1.5 | Bonus Defi Mamie | +150 cauris a la victoire |
| 9.1.6 | Gain rejeu (ancien niveau avec 3 etoiles) | +30 cauris |
| 9.1.7 | Budget marche par zone | Z1: 150c, Z2: 200c, Z3: 250c, Z4+: 300c |
| 9.1.8 | Debit au debut du marche | Verification solde suffisant, sinon bloquer |
| 9.1.9 | Transaction log | Chaque mouvement de cauris enregistre (type, montant, source, solde apres) |
| 9.1.10 | Affichage solde permanent | Compteur de cauris dans le header de chaque ecran |

### 9.2 Credit Mamie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.2.1 | Detection solde < 100 cauris | Declencheur automatique |
| 9.2.2 | Popup Credit Mamie | "Mamie te prete 200 cauris, rembourse quand tu peux" |
| 9.2.3 | 1 fois par jour maximum | Cooldown 24h, timer stocke |
| 9.2.4 | Credit gratuit (pas de remboursement reel) | C'est un cadeau, pas un pret |

### 9.3 Power-ups achetables (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.3.1 | Creer `PowerUpManager` | Gestion achat, equipement (1 max par stage), activation |
| 9.3.2 | Ecran pre-stage : choix power-up | Avant chaque stage, option d'equiper 1 power-up |
| 9.3.3 | Pousse-pousse (marche, 30c) | Budget demarre avec +5 secondes |
| 9.3.4 | Allume-feu (cuisine, 30c) | Jauge de feu demarre en zone verte au lieu d'orange |
| 9.3.5 | Melangeur (cuisine, 40c) | Bouton activable 1 fois : redistribue aleatoirement toutes les tuiles |
| 9.3.6 | Oeil de Mamie (les deux, 25c) | Surbrillance du meilleur coup pendant 3s, 2 utilisations par stage |
| 9.3.7 | Panier d'avance (marche, 50c) | Demarre avec 3 ingredients deja dans le panier (1 de chaque) |
| 9.3.8 | Boutons d'activation en jeu | Zone pouce, icone power-up avec compteur d'utilisations restantes |

### 9.4 Ingredients legendaires (utilisation) (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.4.1 | Slot legendaire pre-cuisine | En plus du power-up, option d'equiper 1 ingredient legendaire |
| 9.4.2 | Adjovan (joker universel) | Place sur la grille, prend la forme de l'ingredient manquant pour completer un match recette |
| 9.4.3 | Kankankan (feu eternel) | Jauge de feu bloquee au max pendant 20 secondes, plats x3 |
| 9.4.4 | Sel du village (double portion) | Pendant 15s, chaque match recette produit 2 plats |
| 9.4.5 | Activation par tap | Bouton dedie, consomme l'ingredient (usage unique) |
| 9.4.6 | Animation d'activation legendaire | Effet spectaculaire (doré, particules) pour marquer le moment |

### 9.5 Connexion quotidienne (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.5.1 | Creer `DailyRewardManager` | Track des jours consecutifs, reset si jour manque |
| 9.5.2 | Grille de recompenses 7 jours | J1:25c, J2:35c, J3:50c, J4:50c+Oeil, J5:75c, J6:75c+Melangeur, J7:100c+legendaire |
| 9.5.3 | Popup a la connexion | Affiche la grille avec le jour courant mis en valeur |
| 9.5.4 | Claim automatique | Recompense attribuee des la connexion |
| 9.5.5 | Backend : validation cote serveur | Le serveur verifie les jours consecutifs (pas de triche horloge) |

### 9.6 Inventaire (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 9.6.1 | Ecran inventaire | Liste des power-ups possedes avec quantites |
| 9.6.2 | Achat depuis l'inventaire | Bouton "Acheter" avec confirmation et debit cauris |
| 9.6.3 | Sync inventaire avec backend | POST /economy/purchase pour chaque achat |

---

## Dependances

- Sprint 6 : Flow complet avec scoring
- Sprint 8 : Systeme Mamie (recompenses legendaires)
- Sprint 3 : Backend economie (balance, transactions)

## Risques

| Risque | Mitigation |
|--------|-----------|
| Economie desequilibree (trop/pas assez de cauris) | Tracker les flux dans les analytics, ajuster via Remote Config |
| Power-ups trop puissants ou inutiles | Playtests intensifs ce sprint |
| Credit Mamie exploitable | 1 fois par jour, verifie cote serveur |

## Livrables fin de sprint

- [ ] Systeme de cauris complet (gains, depenses, solde serveur)
- [ ] Budget marche par zone fonctionnel
- [ ] Credit Mamie (filet de securite)
- [ ] 5 power-ups achetables et utilisables en jeu
- [ ] 3 ingredients legendaires utilisables en cuisine
- [ ] Connexion quotidienne avec 7 jours de recompenses
- [ ] Ecran inventaire
- [ ] Transaction log complet

## Definition of Done

L'economie de cauris fonctionne de bout en bout : le joueur gagne des cauris (stages, bonus, daily), depense (budget marche, power-ups), utilise des legendaires. Le Credit Mamie protege contre le blocage. Tout est valide cote serveur.
