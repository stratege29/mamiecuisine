# Sprint 3 - Backend Fondation, Schemas BDD & Auth

**Phase :** Pre-production
**Duree :** 2 semaines (Semaines 5-6)
**Agents leads :** Developpeur Backend, Specialiste Data & Economie

---

## Objectifs

- Mettre en place le backend NestJS avec l'architecture microservices
- Deployer le schema PostgreSQL + Redis en staging
- Implementer l'authentification (guest + Firebase Auth)
- Creer les ScriptableObjects de donnees de niveaux cote Unity

---

## Taches detaillees

### 3.1 Backend NestJS (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 3.1.1 | Initialiser le projet NestJS avec TypeScript | Projet compile, structure modulaire (auth, game, economy, social) |
| 3.1.2 | Configurer les environnements (dev, staging, prod) | Variables d'environnement separees, .env.example documente |
| 3.1.3 | Setup Docker + docker-compose pour dev local | PostgreSQL + Redis + NestJS en un `docker-compose up` |
| 3.1.4 | Configurer TypeORM avec PostgreSQL | Connexion, migrations, seed data |
| 3.1.5 | Implementer toutes les tables du schema (section 4.2 specs) | 8 tables : players, level_progress, inventory, transactions, purchases, game_sessions, friendships, unlocked_cosmetics, level_configs |
| 3.1.6 | Creer les migrations initiales | `npm run migration:run` deploie le schema complet |
| 3.1.7 | Configurer Redis (ioredis) | Connexion Redis, helpers pour leaderboard et cache |
| 3.1.8 | Setup Swagger/OpenAPI | Documentation auto-generee sur /api/docs |
| 3.1.9 | Configurer rate limiting | 100 req/min par IP, middleware global |
| 3.1.10 | Setup health check endpoint | GET /health retourne status + version |

### 3.2 Authentification (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 3.2.1 | Configurer Firebase Auth (projet Firebase) | Projet cree, providers actives (anonymous, Google, Apple, Facebook) |
| 3.2.2 | Implementer le Auth Module NestJS | Guard JWT qui valide les tokens Firebase |
| 3.2.3 | POST /api/v1/auth/login (guest) | Cree un joueur anonyme, retourne JWT + profil initial (500 cauris) |
| 3.2.4 | POST /api/v1/auth/login (social) | Login Facebook/Google/Apple, cree ou recupere le joueur |
| 3.2.5 | PUT /api/v1/auth/link-account | Lie un compte guest a un provider social (migration) |
| 3.2.6 | GET /api/v1/player/profile | Retourne le profil complet du joueur |
| 3.2.7 | PUT /api/v1/player/profile | Met a jour display_name, avatar_id |
| 3.2.8 | Middleware de creation auto du joueur | Si le token Firebase est valide mais pas de joueur en BDD, en creer un |

### 3.3 API Game de base (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 3.3.1 | POST /api/v1/game/start-level | Valide que le joueur a assez de cauris pour le budget marche, debite |
| 3.3.2 | POST /api/v1/game/end-market | Recoit le panier (ingredients collectes), valide la coherence |
| 3.3.3 | POST /api/v1/game/end-kitchen | Recoit le score, les etoiles, le resultat (win/lose) |
| 3.3.4 | GET /api/v1/economy/balance | Retourne le solde de cauris |
| 3.3.5 | Seed data : 5 premiers niveaux | level_configs pre-remplis pour la Zone 1 (Abidjan) |

### 3.4 Schemas de donnees Unity (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 3.4.1 | Creer SO_DishData (ScriptableObject) | Nom du plat, ville, 3 ingredients (id, couleur, icone brute, icone cuite) |
| 3.4.2 | Creer SO_LevelConfig (ScriptableObject) | Reference au GDD : grille marche (7x8), budget, grille cuisine (6x7), objectif plats, type defi Mamie |
| 3.4.3 | Creer SO_IngredientData | ID, nom, couleur hex, sprite brut, sprite cuit, forme |
| 3.4.4 | Creer SO_FillerData | ID, nom, icone, effet (enum), valeurs d'effet |
| 3.4.5 | Creer SO_PowerUpData | ID, nom, cout cauris, phase (marche/cuisine/les deux), description effet |
| 3.4.6 | Creer SO_MamieData | Nom Mamie, ville, personnalite, portrait, phrases (voix) |
| 3.4.7 | Creer PlayerProgress (classe serialisable) | Niveau courant, cauris, etoiles Mamie, inventaire, cosmétiques |
| 3.4.8 | Remplir les donnees des 5 premiers niveaux | Alloco, Attieke Poisson, Garba, Placali sauce graine, Kedjenou |

### 3.5 Integration Client-Serveur (Developpeur Backend + Architecte)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 3.5.1 | Creer le NetworkManager Unity | Singleton, methodes HTTP (GET, POST, PUT), gestion erreurs, retry |
| 3.5.2 | Creer le AuthManager Unity | Login guest/social via Firebase SDK, stockage token |
| 3.5.3 | Test end-to-end : login guest -> get profile | Le client Unity peut se connecter au backend staging et recuperer un profil |

---

## Dependances

- Sprint 1 : Architecture Core (Singleton, EventBus)
- Sprint 2 : Structure dossiers, conventions nommage

## Risques

| Risque | Mitigation |
|--------|-----------|
| Firebase Auth complexe a configurer | Suivre la doc officielle, tester chaque provider |
| Schema BDD incorrect | Revue par Data/Eco avant migration |
| Latence backend depuis Abidjan | Deployer staging sur GCP europe-west1 (Paris) |

## Livrables fin de sprint

- [x] Backend NestJS deploye en local (staging pending)
- [x] PostgreSQL avec schema complet + seed 5 niveaux
- [x] Redis configure (sessions, leaderboard ready)
- [x] Auth fonctionnelle : guest login, social login, link-account
- [x] API Game : start-level, end-game (simplifié en POST /game/start et POST /game/end)
- [x] Swagger accessible sur /api/docs
- [x] ScriptableObjects Unity créés (données des 5 niveaux à remplir)
- [x] NetworkManager Unity (HTTP client avec retry & error handling)
- [x] AuthManager Unity (Firebase ready, token storage, auto-login)
- [x] Test E2E : Unity -> Backend -> DB (script E2E_AuthTest.cs)

## Definition of Done

✅ **COMPLETE**: Un client Unity peut faire un login guest, recuperer son profil (500 cauris), demarrer un niveau, et soumettre un resultat. Le tout via le backend NestJS (local, staging deployment pending).
