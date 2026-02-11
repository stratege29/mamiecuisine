# Sprint 15 - Backend Complet, Save Cloud & Anti-triche

**Phase :** Beta
**Duree :** 2 semaines (Semaines 29-30)
**Agents leads :** Developpeur Backend, QA & Outillage

---

## Objectifs

- Finaliser toutes les API backend (economie, social, events)
- Sauvegarde cloud complete avec sync offline
- Anti-triche et validation cote serveur
- Migration de comptes (guest -> social)
- Infrastructure production-ready

---

## Taches detaillees

### 15.1 API Backend completes (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 15.1.1 | POST /economy/purchase (power-ups) | Debit cauris, ajout inventaire, validation stock |
| 15.1.2 | POST /economy/reward-ad | Credit 50 cauris apres pub recompensee (avec token anti-replay) |
| 15.1.3 | POST /economy/credit-mamie | Credit 200 cauris, verifie cooldown 24h |
| 15.1.4 | GET /economy/daily-reward | Retourne le jour courant et la recompense, claim |
| 15.1.5 | GET /config/remote | Configuration distante (parametres de jeu, balancing) |
| 15.1.6 | GET /events/active | Evenements saisonniers en cours |
| 15.1.7 | POST /events/claim | Reclamer une recompense d'evenement |
| 15.1.8 | Endpoint Mamie challenge | POST /game/end-mamie avec validation et recompenses |

### 15.2 Sauvegarde cloud (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 15.2.1 | Sync progression a chaque fin de niveau | Client -> serveur : etoiles, score, niveau debloque |
| 15.2.2 | Sync economie en temps reel | Autorite serveur, client ne stocke jamais le solde localement |
| 15.2.3 | Mode offline robuste | File d'attente des actions offline, sync au retour en ligne |
| 15.2.4 | Resolution de conflits | Strategie "serveur gagne" pour l'economie, "max" pour les etoiles |
| 15.2.5 | Restauration de compte | Login social -> recuperation complete du profil |
| 15.2.6 | Migration guest -> social | POST /auth/link-account sans perte de donnees |
| 15.2.7 | Popup encouragement liaison | Apres niveau 5, suggerer de lier un compte |

### 15.3 Anti-triche (Developpeur Backend + QA)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 15.3.1 | Validation score serveur | Score max calculable a partir des donnees de session |
| 15.3.2 | Validation duree de session | Pas de level en < 10 secondes |
| 15.3.3 | Validation coherence panier | Nombre d'ingredients <= cap (24), chaque type <= 8 |
| 15.3.4 | Validation coherence plats/ingredients | Plats produits <= ingredients disponibles / 3 |
| 15.3.5 | Rate limiting renforce | Pas plus de 5 fins de niveau par minute |
| 15.3.6 | Detection de patterns suspects | Alert si un joueur complete 50 niveaux en 1 heure |
| 15.3.7 | Certificate pinning | HTTPS obligatoire, pin des certificats serveur |
| 15.3.8 | Chiffrement sauvegarde locale | AES-256 pour le PlayerPrefs |

### 15.4 Infrastructure production (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 15.4.1 | Deployer sur GCP Cloud Run (prod) | Auto-scaling, health checks, monitoring |
| 15.4.2 | PostgreSQL manage (Cloud SQL) | Backups quotidiens, replicas read |
| 15.4.3 | Redis manage (Memorystore) | Cluster mode, persistence |
| 15.4.4 | Cloudflare CDN configure | Assets statiques, DDoS protection, PoP Abidjan |
| 15.4.5 | Monitoring et alerting | Grafana/Cloud Monitoring, alertes CPU/memoire/erreurs |
| 15.4.6 | Logging centralise | Cloud Logging / ELK, retention 30 jours |
| 15.4.7 | Variables d'environnement securisees | Secrets Manager, pas de credentials en dur |

### 15.5 Tests Backend (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 15.5.1 | Tests unitaires NestJS | 50+ tests couvrant tous les services |
| 15.5.2 | Tests d'integration API | Chaque endpoint teste avec cas nominaux et erreurs |
| 15.5.3 | Tests de charge | Simuler 1000 joueurs simultanes, latence < 200ms |
| 15.5.4 | Tests de validation anti-triche | Soumettre des donnees invalides, verifier le rejet |

---

## Dependances

- Sprint 3 : Backend NestJS de base, auth
- Sprint 9 : Economie cauris complete
- Sprint 14 : Alpha jouable complete

## Livrables fin de sprint

- [ ] Toutes les API backend fonctionnelles
- [ ] Sauvegarde cloud + mode offline
- [ ] Migration guest -> social sans perte
- [ ] Anti-triche : 7 validations cote serveur
- [ ] Infrastructure prod deployee (GCP)
- [ ] CDN Cloudflare configure
- [ ] 50+ tests backend
- [ ] Test de charge reussi (1000 joueurs)

## Definition of Done

Le backend est production-ready : toutes les API fonctionnent, les donnees sont securisees, l'anti-triche valide les soumissions, l'infrastructure auto-scale. Le joueur peut jouer offline et synchroniser plus tard.
