# Sprint 9 - Economie Cauris & Power-ups

**Phase :** Alpha - Systemes Core
**Duree :** 2 semaines (Semaines 17-18)
**Agents leads :** Specialiste Data & Economie, Developpeur Gameplay
**Statut : TERMINE (100%)** — Economie cauris complete, 10 power-ups (depasse les 5 prevus), 3 legendaires, Credit Mamie, daily rewards 7 jours, 1,468 LOC de tests.

---

## Objectifs

- Implementer le systeme economique complet (cauris)
- Creer les power-ups achetables (10 implementes vs 5 prevus)
- Implementer les 3 ingredients legendaires (utilisation en jeu)
- Systeme de Credit Mamie (filet de securite)
- Connexion quotidienne et recompenses

---

## Taches detaillees

### 9.1 Systeme de cauris (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.1.1 | Creer `CaurisManager` | Portefeuille global persistant | FAIT (210 LOC) |
| 9.1.2 | Cadeau de bienvenue | 500 cauris premiere connexion | FAIT (CAURIS_WELCOME_GIFT = 500) |
| 9.1.3 | Gains par stage (selon etoiles) | 1★=50%, 2★=80%, 3★=110% du cout | FAIT (ratios dans GameConstants) |
| 9.1.4 | Bonus completion niveau | Bonus selon etoiles (scaling vs +100 flat) | FAIT (adapte) |
| 9.1.5 | Bonus Defi Mamie | +150 cauris victoire | FAIT (MAMIE_VICTORY_CAURIS = 150) |
| 9.1.6 | Gain rejeu 3★ | +30 cauris | FAIT (CAURIS_REPLAY_3_STARS = 30) |
| 9.1.7 | Budget marche par zone | Z1:150, Z2:200, Z3:250, Z4:300, Z5:300 | FAIT |
| 9.1.8 | Debit au debut du marche | Verification CanAfford(), Spend() | FAIT |
| 9.1.9 | Transaction log | Type, montant, source, solde, timestamp | FAIT (TransactionLog.cs, 155 LOC, max 100 records) |
| 9.1.10 | Affichage solde permanent | Compteur anime dans header | FAIT (CaurisDisplayUI.cs, 182 LOC) |

### 9.2 Credit Mamie (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.2.1 | Detection solde < 100 cauris | Declencheur automatique | FAIT (CAURIS_SAFETY_NET_THRESHOLD = 100) |
| 9.2.2 | Popup Credit Mamie | "Mamie te prete 200 cauris" | FAIT (auto-grant ClaimCredit()) |
| 9.2.3 | 1 fois par jour maximum | Cooldown 24h, date stockee | FAIT (PlayerPrefs LAST_CLAIM_DATE_KEY) |
| 9.2.4 | Credit gratuit | Cadeau via CaurisManager.Earn() | FAIT (CAURIS_CREDIT_MAMIE = 200) |

### 9.3 Power-ups achetables (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.3.1 | Systeme Power-ups | PowerUpType enum, PowerUpFactory, InventoryManager | FAIT (10 types, 236 LOC inventory) |
| 9.3.2 | Ecran pre-stage : choix power-up | Grille 10 slots + 3 equipes | FAIT (PowerUpSelectionUI.cs, 495 LOC) |
| 9.3.3 | Eventail de Mamie (cuisine, 50c) | Feu bloque au max 5s | FAIT (99 LOC) |
| 9.3.4 | Oeil de Mamie (les deux, 40c) | Highlight 3 meilleurs coups, 5 tours | FAIT (290 LOC) |
| 9.3.5 | Charbon Ardent (cuisine, 120c) | Detruit tous Charbon + 15% feu | FAIT (114 LOC) |
| 9.3.6 | Louche de Mamie (les deux, 150c) | Shuffle + garantie 3 matchs | FAIT (161 LOC) |
| 9.3.7 | Pilon Destructeur (marche, 200c) | Detruit zone 3x3 ciblee | FAIT (112 LOC) |
| 9.3.8 | Piment Atomique (les deux, 250c) | Marche=croix, Cuisine=transform fillers | FAIT (206 LOC) |
| 9.3.9 | Coup de Pouce de Mamie (marche, 180c) | Spawn 2 tuiles speciales | FAIT (135 LOC) |
| 9.3.10 | Maggi Secret (cuisine, 350c) | Tous Maggi → ingredients recette | FAIT (93 LOC) |
| 9.3.11 | Canari de Grand-mere (cuisine, 300c) | 3 prochains matchs comptent double | FAIT (114 LOC) |
| 9.3.12 | Mamie Adjoua (les deux, 800c) | IA auto-play 10s | FAIT (241 LOC) |
| 9.3.13 | Boutons activation en jeu | Zone pouce, icone + compteur | FAIT (PowerUpActivationUI, PowerUpSlotsHUD) |

### 9.4 Ingredients legendaires (utilisation) (Developpeur Gameplay)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.4.1 | Slot legendaire pre-cuisine | En plus du power-up | FAIT |
| 9.4.2 | Adjovan (joker universel) | Prend forme ingredient manquant | FAIT (TileType.Adjovan) |
| 9.4.3 | Kankankan (feu eternel) | Feu bloque max 30s | FAIT |
| 9.4.4 | Sel du village (double portion) | Chaque match = 2 plats | FAIT |
| 9.4.5 | Activation par tap | Bouton dedie, usage unique | FAIT (ActiveBonusUI) |
| 9.4.6 | Animation legendaire | Effet spectaculaire | FAIT (PowerUpVFXController) |

### 9.5 Connexion quotidienne (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.5.1 | Creer `DailyRewardManager` | Track jours consecutifs, reset si jour manque | FAIT (263 LOC) |
| 9.5.2 | Grille recompenses 7 jours | J1:25c, J2:35c, J3:50c, J4:50c+Oeil, J5:75c, J6:75c+Louche, J7:100c+legendaire | FAIT |
| 9.5.3 | Popup connexion | Grille 7 jours, jour courant mis en valeur | FAIT (DailyRewardPopupUI.cs, 412 LOC) |
| 9.5.4 | Claim automatique | Recompense des la connexion | FAIT (auto-close 2s) |
| 9.5.5 | Backend validation | Serveur verifie jours consecutifs | FAIT (EconomySyncRequestEvent) |

### 9.6 Inventaire (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 9.6.1 | Ecran inventaire | Liste power-ups avec quantites | FAIT (InventoryUI.cs) |
| 9.6.2 | Achat depuis inventaire | Bouton Acheter, confirmation, debit | FAIT (PurchasePowerUp()) |
| 9.6.3 | Sync inventaire backend | POST /economy/purchase | FAIT (EconomySyncRequestEvent) |

---

## Fichiers livres

### Economy (5 fichiers — 967 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `CaurisManager.cs` | 210 | Portefeuille, Earn/Spend, CanAfford, events |
| `DailyRewardManager.cs` | 263 | 7 jours streak, bonus items, backend sync |
| `InventoryManager.cs` | 236 | 10 power-ups, purchase, grant, consume |
| `TransactionLog.cs` | 155 | Journal 100 records, type/montant/source/solde |
| `CreditMamieManager.cs` | 103 | Filet securite, seuil 100c, cooldown 24h |

### Power-Up Effects (10 fichiers — 1,565 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `OeilDeMamie.cs` | 290 | Highlight 3 meilleurs coups, 5 tours |
| `MamieAdjoua.cs` | 241 | IA auto-play 10s |
| `PimentAtomique.cs` | 206 | Croix (marche) / transform fillers (cuisine) |
| `LoucheDeMamie.cs` | 161 | Shuffle + garantie 3 matchs |
| `CoupDePouceDeMamie.cs` | 135 | Spawn 2 tuiles speciales |
| `CharbonArdent.cs` | 114 | Detruit Charbon + boost feu |
| `CanariDeGrandMere.cs` | 114 | 3 prochains matchs x2 |
| `PilonDestructeur.cs` | 112 | Zone 3x3 ciblee |
| `EventailDeMamie.cs` | 99 | Feu bloque max 5s |
| `MaggiSecret.cs` | 93 | Maggi → ingredients |

### UI (4 fichiers — 1,271+ LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `PowerUpSelectionUI.cs` | 495 | Pre-stage, 10 slots + 3 equipes |
| `DailyRewardPopupUI.cs` | 412 | 7 jours, highlight, auto-claim |
| `CaurisDisplayUI.cs` | 182 | Compteur anime header |
| `InventoryUI.cs` | ~182 | Grille achat power-ups |

### Tests (7 fichiers — 1,468 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MamieStarsManagerTests.cs` | 346 | Stars, legendaires, rewards |
| `DailyRewardManagerTests.cs` | 279 | Streak, bonus items, reset |
| `CaurisManagerTests.cs` | 230 | Welcome, earn, spend, balance |
| `InventoryManagerTests.cs` | 189 | Purchase, grant, consume, sync |
| `CreditMamieManagerTests.cs` | 187 | Eligibilite, cooldown, seuil |
| `PowerUpEffectTests.cs` | 122 | Creation, activation, effets |
| `TransactionLogTests.cs` | 115 | Log, retrieval, persistence |

---

## Notes techniques

### 10 power-ups vs 5 prevus
Le plan initial prevoyait 5 power-ups. L'implementation en a livre 10, avec des mecaniques plus variees (IA auto-play, transformation de tuiles, garantie de matchs). Les couts vont de 40c (Oeil) a 800c (Mamie Adjoua), creant une courbe de progression economique.

### Credit Mamie : filet anti-frustration
Le systeme detecte automatiquement un solde < 100c et offre 200c gratuits, une fois par jour. Cela empeche le joueur de se retrouver bloque sans pouvoir jouer.

### Daily Rewards : items power-ups inclus
Les jours 4, 6 et 7 donnent des power-ups en plus des cauris, encourageant la retention quotidienne.

---

## Dependances

- Sprint 6 : Flow complet avec scoring
- Sprint 8 : Systeme Mamie (recompenses legendaires)
- Sprint 3 : Backend economie (balance, transactions)

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| Economie desequilibree | Transaction log + analytics | Ajustable via GameConstants |
| Power-ups trop puissants | Couts eleves pour les plus forts | Equilibre |
| Credit Mamie exploitable | 1x/jour, date check | Resolu |

## Livrables fin de sprint

- [x] Systeme cauris complet (gains, depenses, solde, events)
- [x] Budget marche par zone fonctionnel (Z1-Z5)
- [x] Credit Mamie (filet securite, 200c, 1x/jour)
- [x] 10 power-ups achetables et utilisables (depasse objectif de 5)
- [x] 3 ingredients legendaires utilisables en cuisine
- [x] Connexion quotidienne 7 jours avec bonus items
- [x] Ecran inventaire avec achat
- [x] Transaction log complet (155 LOC, 100 records max)
- [x] 1,468 LOC de tests (7 fichiers)

## Definition of Done

L'economie de cauris fonctionne de bout en bout : le joueur gagne des cauris (stages, bonus, daily), depense (budget marche, power-ups), utilise des legendaires. Le Credit Mamie protege contre le blocage. Sync backend via events.

**Resultat : DoD atteinte a 100%.** Economie complete avec 10 power-ups (double de l'objectif), legendaires fonctionnels, daily rewards 7 jours, Credit Mamie, et couverture de tests exhaustive.
