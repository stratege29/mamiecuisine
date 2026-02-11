# Mamie Cuisine - Backend API

Backend NestJS pour le jeu mobile Mamie Cuisine (match-3 sur la cuisine ivoirienne).

## 🚀 Quick Start

### Prérequis

- Node.js 18+ 
- npm ou yarn
- Docker & Docker Compose
- PostgreSQL 15+ (via Docker)
- Redis 7+ (via Docker)

### Installation

```bash
# 1. Installer les dépendances
npm install

# 2. Copier le fichier d'environnement
cp .env.example .env

# 3. Démarrer PostgreSQL + Redis avec Docker
docker-compose up -d

# 4. Vérifier que les containers sont démarrés
docker ps

# 5. Démarrer le serveur en mode développement
npm run start:dev
```

Le serveur démarre sur `http://localhost:3000`

### Accès

- **API**: http://localhost:3000/api/v1
- **Documentation Swagger**: http://localhost:3000/api/docs
- **Health Check**: http://localhost:3000/api/v1/health

## 📁 Structure du Projet

```
backend/
├── src/
│   ├── modules/           # Modules fonctionnels
│   │   ├── auth/          # Authentification (guest, social)
│   │   ├── player/        # Profil joueur
│   │   ├── game/          # Sessions de jeu
│   │   ├── economy/       # Cauris & transactions
│   │   └── health/        # Health check
│   ├── database/
│   │   ├── entities/      # Entités TypeORM
│   │   ├── migrations/    # Migrations BDD
│   │   └── seeds/         # Données de seed
│   ├── common/            # Guards, interceptors, filters
│   ├── config/            # Configuration (TypeORM, Redis)
│   └── main.ts            # Point d'entrée
├── docker-compose.yml     # PostgreSQL + Redis
└── package.json
```

## 🗄️ Base de Données

### Migrations

```bash
# Générer une migration
npm run migration:generate -- src/database/migrations/InitialSchema

# Exécuter les migrations
npm run migration:run

# Annuler la dernière migration
npm run migration:revert
```

### Seed Data

```bash
# Insérer les 5 premiers niveaux
npm run seed
```

## 🔑 Endpoints Principaux

### Authentification

- `POST /api/v1/auth/login/guest` - Connexion anonyme
- `POST /api/v1/auth/login/social` - Connexion sociale (Google/Facebook/Apple)

### Player

- `GET /api/v1/player/profile` - Récupérer le profil
- `PUT /api/v1/player/profile` - Mettre à jour le profil

### Game

- `POST /api/v1/game/start-level` - Démarrer un niveau
- `POST /api/v1/game/end-market` - Terminer la phase marché
- `POST /api/v1/game/end-kitchen` - Terminer la phase cuisine

### Economy

- `GET /api/v1/economy/balance` - Solde de cauris
- `GET /api/v1/economy/transactions` - Historique des transactions

## 🧪 Tests

```bash
# Tests unitaires
npm run test

# Tests E2E
npm run test:e2e

# Coverage
npm run test:cov
```

## 🐳 Docker

### Démarrer les services

```bash
docker-compose up -d
```

### Arrêter les services

```bash
docker-compose down
```

### Réinitialiser la base de données

```bash
docker-compose down -v  # Supprime les volumes
docker-compose up -d
npm run migration:run
npm run seed
```

## 📊 Monitoring

### Logs

```bash
# Logs PostgreSQL
docker logs mamie-cuisine-db --follow

# Logs Redis
docker logs mamie-cuisine-redis --follow
```

### Connexion directe à PostgreSQL

```bash
docker exec -it mamie-cuisine-db psql -U mamie_user -d mamie_cuisine_dev
```

### Connexion directe à Redis

```bash
docker exec -it mamie-cuisine-redis redis-cli
```

## 🔐 Variables d'Environnement

Voir `.env.example` pour la liste complète des variables requises.

## 🚢 Déploiement

TODO: Instructions pour GCP/AWS/Render

## 📝 License

Propriétaire - Ultimes Griots
