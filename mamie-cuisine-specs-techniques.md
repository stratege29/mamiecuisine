# 🍲 MAMIE CUISINE — Spécifications Techniques Complètes

## Architecture, Stack Technologique et Infrastructure de Production

**Version 1.0** — Benchmarks : Royal Match (Dream Games), Candy Crush Saga (King), Homescapes (Playrix)

---

## TABLE DES MATIÈRES

1. Moteur de jeu et langages
2. Architecture client (mobile)
3. Architecture serveur (backend)
4. Base de données
5. Système multijoueur et social
6. Authentification et gestion des joueurs
7. Économie in-game et paiements
8. Analytics et données
9. Système de notifications
10. CDN et distribution d'assets
11. Level design et outils internes
12. Audio
13. Anti-triche et sécurité
14. Performance et optimisation mobile
15. CI/CD et déploiement
16. Infrastructure cloud
17. Localisation et internationalisation
18. Accessibilité
19. Équipe et budget estimé
20. Planning de développement

---

## 1. MOTEUR DE JEU ET LANGAGES

### 1.1 Moteur : Unity (2022 LTS ou plus récent)

**Pourquoi Unity :** C'est le standard de l'industrie pour les match-3 mobiles. Royal Match, Homescapes, Gardenscapes, Fishdom, et la majorité des top 50 puzzle mobiles utilisent Unity. L'écosystème est mature, le talent est disponible, et les outils de level design sont excellents.

| Paramètre | Choix | Justification |
|---|---|---|
| Moteur | **Unity 2022 LTS** (ou 6 LTS quand stable) | Stabilité LTS, support long terme, compatibilité mobile |
| Pipeline de rendu | **URP (Universal Render Pipeline)** | Optimisé mobile, shader graph, post-processing léger |
| Scripting | **C#** (.NET Standard 2.1) | Langage natif Unity, performant, pool de développeurs large |
| IDE recommandé | **Rider** (JetBrains) ou Visual Studio | Refactoring puissant, intégration Unity native |

### 1.2 Alternatives écartées

| Moteur | Pourquoi écarté |
|---|---|
| Unreal Engine | Surdimensionné pour un match-3 2D, poids APK trop lourd, C++ plus complexe |
| Godot | Communauté plus petite, moins d'outils match-3 existants, moins de talent disponible |
| Cocos Creator | Viable (utilisé en Chine), mais écosystème plus petit en Afrique/Europe |
| Flutter/React Native | Pas conçus pour le game dev, performances insuffisantes pour les animations |

### 1.3 Langages utilisés dans le projet

| Couche | Langage | Usage |
|---|---|---|
| Client (gameplay) | **C#** | Toute la logique de jeu, UI, animations |
| Shaders | **HLSL / Shader Graph** | Effets visuels tuiles, particules |
| Backend API | **Node.js (TypeScript)** ou **Go** | Serveurs d'API REST/WebSocket |
| Cloud Functions | **TypeScript** | Logique serverless (événements, récompenses) |
| Scripts DevOps | **Python / Bash** | CI/CD, builds, automation |
| Level Editor | **C# (Unity Editor)** | Outils personnalisés dans l'éditeur Unity |
| Analytics queries | **SQL** | Requêtes BigQuery/Redshift |

---

## 2. ARCHITECTURE CLIENT (MOBILE)

### 2.1 Architecture logicielle

Le client suit une architecture **MVC (Model-View-Controller)** adaptée au game dev, souvent appelée **MVVM** ou **Service Locator Pattern** dans Unity :

```
┌─────────────────────────────────────────────┐
│                  CLIENT UNITY                │
│                                             │
│  ┌─────────┐  ┌───────────┐  ┌──────────┐  │
│  │  MODÈLE │  │    VUE    │  │CONTRÔLEUR│  │
│  │         │  │           │  │          │  │
│  │ GridData│  │ TileView  │  │ GameMgr  │  │
│  │ Panier  │  │ UIManager │  │ InputMgr │  │
│  │ Score   │  │ FXManager │  │ LevelMgr │  │
│  │ Profil  │  │ AudioMgr  │  │ NetworkMgr│  │
│  └─────────┘  └───────────┘  └──────────┘  │
│                                             │
│  ┌─────────────────────────────────────┐    │
│  │         SERVICES TRANSVERSAUX       │    │
│  │ SaveManager | PoolManager | Config  │    │
│  │ EventBus | AdManager | IAPManager   │    │
│  └─────────────────────────────────────┘    │
└─────────────────────────────────────────────┘
```

### 2.2 Modules principaux du client

| Module | Responsabilité | Librairies clés |
|---|---|---|
| **GridEngine** | Logique match-3, détection de matchs, gravité, cascades, match recette | Custom (C#) |
| **InputManager** | Gestion swipe, tap, concurrent matching, zone morte | Unity Input System |
| **TilePoolManager** | Object pooling des tuiles (jamais Instantiate/Destroy en jeu) | Custom pool |
| **AnimationController** | Séquençage animations (swap, disparition, chute, production plat) | DOTween Pro |
| **VFXManager** | Particules, shaders d'effets (explosion, tornade, fusion dorée) | Unity VFX Graph ou Particle System |
| **AudioManager** | Musique, SFX, voix Mamie, mixage dynamique | FMOD ou Wwise (ou Unity Audio natif) |
| **HapticManager** | Vibrations iOS (Core Haptics) et Android (VibrationEffect) | Nice Vibrations (plugin) |
| **UIManager** | Menus, HUD, transitions, popups | Unity UI Toolkit ou UGUI |
| **NetworkManager** | Communication serveur, sync données, retry/offline | UnityWebRequest + custom |
| **SaveManager** | Sauvegarde locale chiffrée + sync cloud | PlayerPrefs chiffré + backend |
| **AdManager** | Pubs récompensées et interstitielles | AdMob, ironSource, ou AppLovin MAX |
| **IAPManager** | Achats in-app | Unity IAP |
| **LocalizationManager** | Textes multilingues | Unity Localization Package |

### 2.3 Librairies et plugins Unity essentiels

| Plugin | Usage | Licence |
|---|---|---|
| **DOTween Pro** | Animations procédurales (swap, bounce, scale) | Payant (~15$) |
| **Nice Vibrations** | Haptic feedback iOS/Android | Payant (~40$) |
| **Unity IAP** | Achats in-app multiplateforme | Gratuit (Unity) |
| **AdMob / AppLovin MAX** | Mediation publicitaire | Gratuit (rev share) |
| **Firebase Unity SDK** | Auth, Crashlytics, Remote Config, Analytics | Gratuit |
| **Addressables** | Chargement dynamique d'assets, DLC | Gratuit (Unity) |
| **TextMeshPro** | Rendu texte haute qualité | Gratuit (Unity) |
| **Spine** ou **Lottie** | Animations 2D des personnages Mamie | Spine payant / Lottie gratuit |

### 2.4 Taille de l'APK et optimisation

| Cible | Valeur | Justification |
|---|---|---|
| Taille APK initial | **< 80 Mo** | Critique pour le marché africain (données mobiles coûteuses) |
| Taille après premier lancement | < 150 Mo (téléchargement assets on-demand) |
| Assets téléchargés progressivement | Zones 2+ via Addressables | Seule la Zone 1 (Abidjan) est incluse dans l'APK |
| Format textures | **ASTC** (Android) / **PVRTC** (iOS) | Compression optimale mobile |
| Format audio | **OGG Vorbis** (musique) / **WAV** (SFX courts) | Bon ratio taille/qualité |
| Atlas de sprites | **2048×2048 max** | Compatible tous GPU mobiles |

---

## 3. ARCHITECTURE SERVEUR (BACKEND)

### 3.1 Architecture globale

```
┌───────────┐    ┌──────────────┐    ┌─────────────────┐
│  CLIENT   │───▷│  API GATEWAY │───▷│  MICROSERVICES   │
│  (Unity)  │    │  (Kong/AWS)  │    │                  │
└───────────┘    └──────────────┘    │  ┌────────────┐  │
                                     │  │ Auth Svc   │  │
┌───────────┐    ┌──────────────┐    │  │ Game Svc   │  │
│  ADMIN    │───▷│  ADMIN API   │───▷│  │ Social Svc │  │
│  PANEL    │    │              │    │  │ Economy Svc│  │
└───────────┘    └──────────────┘    │  │ Event Svc  │  │
                                     │  │ Leaderboard│  │
                                     │  └────────────┘  │
                                     └────────┬─────────┘
                                              │
                          ┌───────────────────┼───────────────────┐
                          │                   │                   │
                    ┌─────▽─────┐    ┌───────▽──────┐    ┌──────▽──────┐
                    │ PostgreSQL│    │    Redis     │    │  Firebase   │
                    │ (données) │    │   (cache)    │    │ (realtime)  │
                    └───────────┘    └──────────────┘    └─────────────┘
```

### 3.2 Choix du backend

**Option recommandée : Hybride Firebase + Backend custom**

| Composant | Technologie | Justification |
|---|---|---|
| **API principale** | **Node.js + TypeScript** (NestJS framework) | Écosystème riche, performances suffisantes pour un match-3, facile à recruter |
| **Framework** | **NestJS** | Architecture modulaire, injection de dépendances, TypeScript natif |
| **Temps réel** | **Firebase Realtime Database** ou **WebSocket** | Classements live, envoi de vies, notifications |
| **Serverless** | **Firebase Cloud Functions** ou **AWS Lambda** | Événements saisonniers, récompenses quotidiennes, tâches cron |
| **Game Backend Service** | **PlayFab** (Microsoft) en alternative | Si l'équipe préfère un BaaS spécialisé jeu (leaderboards, economy, etc.) |

**Alternative tout-en-un pour équipe petite : PlayFab**

PlayFab (Microsoft Azure) offre un backend complet spécialisé jeux : authentification, économie, leaderboards, matchmaking, analytics. Avantage : moins de code backend custom. Inconvénient : moins de contrôle, coûts qui montent avec les MAU.

### 3.3 API Design

| Paramètre | Choix |
|---|---|
| Protocole | **REST** (HTTPS) pour les opérations CRUD, **WebSocket** pour le temps réel |
| Format | **JSON** |
| Authentification | **JWT** (JSON Web Tokens) avec refresh tokens |
| Versioning | **/api/v1/**, **/api/v2/** |
| Rate limiting | 100 requêtes/minute par utilisateur |
| Documentation | **OpenAPI 3.0** (Swagger) |

### 3.4 Endpoints principaux

```
POST   /api/v1/auth/login          # Connexion (social ou guest)
POST   /api/v1/auth/register       # Inscription
GET    /api/v1/player/profile      # Profil joueur
PUT    /api/v1/player/profile      # Mise à jour profil

POST   /api/v1/game/start-level    # Démarrer un niveau (valide budget cauris)
POST   /api/v1/game/end-market     # Soumettre résultat marché
POST   /api/v1/game/end-kitchen    # Soumettre résultat cuisine
POST   /api/v1/game/end-mamie      # Soumettre résultat défi Mamie

GET    /api/v1/economy/balance     # Solde cauris
POST   /api/v1/economy/purchase    # Achat power-up / IAP
POST   /api/v1/economy/reward-ad   # Récompense pub visionnée

GET    /api/v1/social/friends      # Liste amis
POST   /api/v1/social/send-life    # Envoyer une vie
GET    /api/v1/social/leaderboard  # Classement

GET    /api/v1/events/active       # Événements en cours
POST   /api/v1/events/claim        # Réclamer récompense événement

GET    /api/v1/config/remote       # Configuration distante (balancing, événements)
```

---

## 4. BASE DE DONNÉES

### 4.1 Architecture multi-base

Un seul type de base ne suffit pas. Les jeux mobiles performants utilisent une combinaison :

| Base | Type | Usage | Justification |
|---|---|---|---|
| **PostgreSQL** | Relationnelle | Données joueur, progression, économie, achats | ACID, intégrité transactionnelle pour l'économie (cauris), requêtes complexes |
| **Redis** | In-memory / Cache | Sessions, classements, état temporaire, rate limiting | Ultra-rapide (< 1ms), leaderboards triés, TTL natif |
| **Firebase Realtime DB** ou **Firestore** | NoSQL Document | Données sociales temps réel, chat, statut amis | Sync temps réel natif, SDK Unity intégré |
| **S3 / Cloud Storage** | Object Storage | Assets, images recettes, profils Mamie, backups | Stockage illimité, CDN intégré |

### 4.2 Schéma PostgreSQL (tables principales)

```sql
-- Joueurs
CREATE TABLE players (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    display_name    VARCHAR(50) NOT NULL,
    avatar_id       INTEGER DEFAULT 1,
    cauris_balance  INTEGER DEFAULT 500,
    mamie_stars     INTEGER DEFAULT 0,
    current_level   INTEGER DEFAULT 1,
    total_stars     INTEGER DEFAULT 0,
    vip_expires_at  TIMESTAMP,
    lives_count     INTEGER DEFAULT 5,
    lives_refill_at TIMESTAMP,
    created_at      TIMESTAMP DEFAULT NOW(),
    last_login_at   TIMESTAMP DEFAULT NOW(),
    consecutive_days INTEGER DEFAULT 0,
    country_code    VARCHAR(2),
    device_type     VARCHAR(50),
    os_version      VARCHAR(20)
);

-- Progression par niveau
CREATE TABLE level_progress (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    level_number    INTEGER NOT NULL,
    best_stars      INTEGER DEFAULT 0,
    best_score      INTEGER DEFAULT 0,
    attempts        INTEGER DEFAULT 0,
    completed_at    TIMESTAMP,
    UNIQUE(player_id, level_number)
);

-- Inventaire (power-ups et légendaires)
CREATE TABLE inventory (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    item_type       VARCHAR(50) NOT NULL, -- 'pousse_pousse', 'allume_feu', 'adjovan', etc.
    quantity        INTEGER DEFAULT 0,
    UNIQUE(player_id, item_type)
);

-- Transactions économiques (audit trail)
CREATE TABLE transactions (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    type            VARCHAR(30) NOT NULL, -- 'earn', 'spend', 'purchase', 'credit_mamie'
    amount          INTEGER NOT NULL,
    balance_after   INTEGER NOT NULL,
    source          VARCHAR(50), -- 'level_complete', 'ad_reward', 'iap', 'daily_login'
    metadata        JSONB,
    created_at      TIMESTAMP DEFAULT NOW()
);

-- Achats in-app
CREATE TABLE purchases (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    store           VARCHAR(10) NOT NULL, -- 'apple', 'google', 'mobile_money'
    product_id      VARCHAR(100) NOT NULL,
    receipt         TEXT NOT NULL,
    amount_usd      DECIMAL(10,2),
    currency        VARCHAR(3),
    verified        BOOLEAN DEFAULT FALSE,
    created_at      TIMESTAMP DEFAULT NOW()
);

-- Sessions de jeu (analytics)
CREATE TABLE game_sessions (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    level_number    INTEGER,
    stage           VARCHAR(20), -- 'market', 'kitchen', 'mamie'
    result          VARCHAR(10), -- 'win', 'lose', 'abandon'
    score           INTEGER,
    stars           INTEGER,
    duration_sec    INTEGER,
    cauris_spent    INTEGER,
    ingredients     JSONB, -- panier détaillé
    powerups_used   JSONB,
    created_at      TIMESTAMP DEFAULT NOW()
);

-- Liens sociaux
CREATE TABLE friendships (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    friend_id       UUID REFERENCES players(id),
    status          VARCHAR(10) DEFAULT 'pending', -- 'pending', 'accepted'
    created_at      TIMESTAMP DEFAULT NOW(),
    UNIQUE(player_id, friend_id)
);

-- Cosmétiques débloqués
CREATE TABLE unlocked_cosmetics (
    id              SERIAL PRIMARY KEY,
    player_id       UUID REFERENCES players(id),
    cosmetic_id     VARCHAR(50) NOT NULL,
    cosmetic_type   VARCHAR(30), -- 'apron', 'kitchen_bg', 'avatar', 'frame'
    unlocked_at     TIMESTAMP DEFAULT NOW(),
    UNIQUE(player_id, cosmetic_id)
);

-- Configuration des niveaux
CREATE TABLE level_configs (
    level_number    INTEGER PRIMARY KEY,
    city            VARCHAR(50),
    dish_name       VARCHAR(100),
    ingredients     JSONB, -- [{name, color, icon_brut, icon_cooked}]
    market_budget   INTEGER,
    kitchen_target  INTEGER, -- nombre de plats à produire
    mamie_type      VARCHAR(30), -- 'sans_maggi', 'vite_vite', etc.
    mamie_name      VARCHAR(50),
    difficulty      INTEGER DEFAULT 1, -- 1-10
    created_at      TIMESTAMP DEFAULT NOW()
);
```

### 4.3 Structure Redis

```
# Sessions actives
session:{player_id} → JWT token (TTL: 24h)

# Leaderboard global (Sorted Set)
leaderboard:global → {player_id: score}
leaderboard:weekly → {player_id: score} (TTL: 7 jours)
leaderboard:friends:{player_id} → {friend_id: score}

# Vies en attente
lives:pending:{player_id} → [sender_id, sender_id, ...] (List)

# Rate limiting
ratelimit:{player_id} → counter (TTL: 60s)

# Remote config cache
config:remote → {JSON config} (TTL: 5min)

# Événements actifs
events:active → {JSON events list} (TTL: 1h)
```

---

## 5. SYSTÈME MULTIJOUEUR ET SOCIAL

### 5.1 Type de multijoueur

Mamie Cuisine est un jeu **asynchrone** — pas de multijoueur temps réel. Cela simplifie considérablement l'architecture. Les interactions sociales sont :

| Fonctionnalité | Type | Technologie |
|---|---|---|
| Classements amis | Asynchrone | Redis Sorted Sets + API REST |
| Envoi de vies | Asynchrone | Firebase Cloud Messaging + Backend |
| Envoi de plats (cosmétique) | Asynchrone | Push notification |
| Défis entre amis | Asynchrone | Même niveau, scores comparés post-hoc |
| Classement hebdomadaire global | Asynchrone | Redis + cron job reset |

### 5.2 Intégration sociale

| Plateforme | SDK | Usage |
|---|---|---|
| **Facebook** | Facebook SDK for Unity | Login, liste amis, partage |
| **Google Play Games** | Google Play Games Plugin | Login Android, achievements |
| **Apple Game Center** | Unity Social API | Login iOS, leaderboards |
| **WhatsApp** | Deep linking | Invitations, partage de plats (très important en Afrique de l'Ouest) |

**WhatsApp est critique pour le marché cible.** En Côte d'Ivoire, WhatsApp est l'app de messagerie dominante. Le partage de plats, d'invitations et de défis doit passer prioritairement par WhatsApp (deep links + images de preview).

### 5.3 Notifications push

| Service | Usage |
|---|---|
| **Firebase Cloud Messaging (FCM)** | Notifications Android et iOS |
| **OneSignal** (alternative) | Si besoin de segmentation avancée |

Types de notifications :

| Notification | Trigger | Délai |
|---|---|---|
| "Tes vies sont rechargées !" | 5 vies pleines | 2h30 après la dernière perte |
| "Mamie Adjoua te demande : tu reviens cuisiner ?" | Inactivité | 24h sans connexion |
| "Ton ami X t'a envoyé une vie" | Envoi par un ami | Immédiat |
| "Nouveau plat de la semaine !" | Événement hebdomadaire | Lundi 10h |
| "Ton classement est menacé par X" | Ami dépasse le score | Temps réel |

---

## 6. AUTHENTIFICATION ET GESTION DES JOUEURS

### 6.1 Méthodes d'authentification

| Méthode | Priorité | Justification |
|---|---|---|
| **Guest login** (device ID) | P0 — Obligatoire | Aucune friction à l'entrée. Le joueur joue immédiatement. Critique pour la rétention jour 1. |
| **Facebook Login** | P0 — Obligatoire | Social features, liste amis, partage |
| **Google Sign-In** | P0 — Obligatoire | Android dominant en Afrique |
| **Apple Sign-In** | P0 — Obligatoire | Requis par Apple pour tout jeu avec login social |
| **Phone number (OTP)** | P1 — Recommandé | Beaucoup de joueurs cibles n'ont pas de compte Google/Facebook actif. Le numéro de téléphone est universel en Afrique. |
| **Email/Password** | P2 — Optionnel | Pour les joueurs qui préfèrent |

### 6.2 Migration de compte

Un joueur qui commence en guest doit pouvoir **lier son compte** plus tard à Facebook/Google/téléphone sans perdre sa progression. C'est critique — la perte de progression est la première cause de désinstallation.

### 6.3 Sauvegarde cloud

| Donnée | Sauvegarde locale | Sauvegarde cloud | Fréquence sync |
|---|---|---|---|
| Progression (niveaux, étoiles) | ✅ | ✅ | À chaque fin de niveau |
| Économie (cauris, inventaire) | ❌ (autorité serveur) | ✅ | Temps réel |
| Cosmétiques débloqués | ✅ | ✅ | À chaque changement |
| Paramètres (son, langue) | ✅ | ✅ | À chaque changement |

**L'économie est autoritaire côté serveur.** Le client ne décide jamais combien de cauris il a — seul le serveur fait loi. Cela empêche la triche.

---

## 7. ÉCONOMIE IN-GAME ET PAIEMENTS

### 7.1 Achats in-app (IAP)

| Store | SDK | Marchés |
|---|---|---|
| **Google Play Billing** | Unity IAP | Android mondial |
| **Apple StoreKit** | Unity IAP | iOS mondial |

**Validation des reçus côté serveur** (obligatoire pour empêcher la fraude) :
- Google : API Google Play Developer (vérification server-to-server)
- Apple : App Store Server API v2

### 7.2 Mobile Money — Critique pour l'Afrique

Les stores Google/Apple ne suffisent pas. En Côte d'Ivoire, **la pénétration des cartes bancaires est faible** mais **Orange Money et MTN MoMo** sont omniprésents. Pour monétiser efficacement :

| Solution | Couverture | Intégration |
|---|---|---|
| **Xsolla** | MTN MoMo, Orange Money, Airtel Money (pan-africain) | SDK Unity, gestion merchant of record |
| **Flutterwave** | MTN, Orange, Wave, cartes locales (CI, Nigeria, Ghana, etc.) | API REST |
| **Paystack** | Nigeria, Ghana, Kenya, Afrique du Sud | API REST |
| **CinetPay** | Spécialiste Afrique francophone (CI, Sénégal, Mali, Cameroun) | API REST, MTN MoMo, Orange Money, Wave |

**Recommandation : CinetPay pour le marché francophone + Xsolla pour l'international.**

CinetPay est basé à Abidjan, connaît parfaitement le marché ivoirien, supporte Orange Money CI, MTN MoMo CI, Wave, et les cartes Visa/Mastercard locales. Pour l'international et les achats hors-store, Xsolla gère le merchant of record (taxes, conformité).

### 7.3 Flow d'achat via Mobile Money

```
1. Joueur tape "Acheter 500 cauris"
2. Client → Backend : POST /economy/purchase {product: "cauris_500", method: "orange_money"}
3. Backend → CinetPay API : Initier paiement
4. CinetPay → Joueur : USSD prompt sur son téléphone
5. Joueur confirme avec son code PIN Orange Money
6. CinetPay → Backend : Webhook confirmation paiement
7. Backend : Crédite 500 cauris, met à jour PostgreSQL
8. Backend → Client : Confirmation + nouveau solde
```

### 7.4 Tarification adaptée

Les prix doivent être adaptés au pouvoir d'achat local :

| Pack | Prix US/Europe | Prix Côte d'Ivoire (CFA) | Équivalent USD |
|---|---|---|---|
| 500 cauris | $1.99 | 500 FCFA (~$0.80) | $0.80 |
| 1500 cauris | $4.99 | 1500 FCFA (~$2.40) | $2.40 |
| 5000 cauris | $9.99 | 3000 FCFA (~$4.80) | $4.80 |
| Pass Chef VIP (mensuel) | $7.99 | 3000 FCFA (~$4.80) | $4.80 |

---

## 8. ANALYTICS ET DONNÉES

### 8.1 Stack analytics

| Outil | Usage | Justification |
|---|---|---|
| **Firebase Analytics** | Événements in-game, funnels, rétention | Gratuit, intégré Unity, suffisant au lancement |
| **GameAnalytics** | Analytics spécialisé jeux (progression, économie, heatmaps) | Gratuit jusqu'à 100K MAU, excellent pour le game design |
| **BigQuery** | Data warehouse pour analyses profondes | Export Firebase, requêtes SQL sur données brutes |
| **Amplitude** ou **Mixpanel** | Alternative si besoin de cohortes avancées | Payant, pour post-lancement à grande échelle |

### 8.2 Événements trackés (KPIs critiques)

**Rétention :**

| KPI | Cible (benchmark match-3) |
|---|---|
| Rétention J1 | > 40% |
| Rétention J7 | > 20% |
| Rétention J30 | > 10% |
| Session length moyenne | 8-15 minutes |
| Sessions/jour | 3-5 |

**Progression et difficulté :**

| Événement | Données |
|---|---|
| level_start | level_number, cauris_balance, powerups_equipped |
| market_end | level, duration, ingredients_collected (par type), cauris_spent |
| kitchen_end | level, result (win/lose), score, stars, duration, fire_avg_zone, plats_produced, cascades |
| mamie_end | level, result, mamie_type, constraint_satisfaction |
| level_complete | level, total_score, total_stars, attempts_count |

**Économie :**

| Événement | Données |
|---|---|
| cauris_earned | source, amount, balance_after |
| cauris_spent | destination (market/powerup), amount, balance_after |
| credit_mamie_used | balance_before |
| iap_initiated | product_id, store, price |
| iap_completed | product_id, revenue, currency |
| ad_watched | type (rewarded/interstitial), placement, reward |

**Social :**

| Événement | Données |
|---|---|
| friend_added | method (facebook/link/search) |
| life_sent | recipient_id |
| dish_shared | platform (whatsapp/facebook), level |
| challenge_created | level, friend_id |

### 8.3 A/B Testing

| Outil | Usage |
|---|---|
| **Firebase Remote Config** | A/B tests sans mise à jour de l'app |
| **Firebase A/B Testing** | Tests statistiquement significatifs |

**Paramètres testables à distance :**
- Budget marché par zone
- Vitesse de baisse du feu
- Nombre de plats objectif par niveau
- Taille des récompenses quotidiennes
- Prix des power-ups
- Fréquence des pubs interstitielles
- Ratio ingrédients/fillers en cuisine

---

## 9. CDN ET DISTRIBUTION D'ASSETS

### 9.1 Stratégie d'assets

| Type d'asset | Distribution | Format |
|---|---|---|
| Assets Zone 1 (Abidjan) | Inclus dans l'APK | Sprites atlas, audio compressé |
| Assets Zones 2+ | Téléchargement on-demand via **Addressables** | Asset bundles, CDN |
| Événements saisonniers | Téléchargement dynamique | Asset bundles, CDN |
| Voix Mamie | Téléchargement par zone | OGG Vorbis, CDN |
| Images cahier de recettes | Téléchargement à la demande | WebP/PNG, CDN |

### 9.2 CDN

| Service | Usage | Points de présence Afrique |
|---|---|---|
| **Cloudflare** | CDN principal, DDoS protection | Abidjan, Lagos, Nairobi, Johannesburg, Le Cap |
| **AWS CloudFront** | Alternative si infrastructure AWS | Lagos, Le Cap, Nairobi |
| **Google Cloud CDN** | Alternative si infrastructure GCP | Johannesburg, Lagos |

**Cloudflare est recommandé** car il a un point de présence **à Abidjan même**, ce qui garantit une latence minimale pour le marché cible. C'est critique pour le téléchargement d'assets sur des connexions 3G/4G africaines.

---

## 10. LEVEL DESIGN ET OUTILS INTERNES

### 10.1 Level Editor (outil Unity custom)

Un **éditeur de niveaux intégré à Unity** est indispensable pour que le game designer puisse créer et tester des centaines de niveaux sans l'aide d'un développeur.

**Fonctionnalités de l'éditeur :**

| Fonctionnalité | Description |
|---|---|
| Grille visuelle | Placement drag-and-drop des tuiles sur la grille 7×8 (marché) ou 6×7 (cuisine/Mamie) |
| Configuration plat | Choix des 3 ingrédients, couleurs, icônes |
| Configuration Mamie | Type de défi, contraintes, difficulté |
| Budget et objectifs | Sliders pour ajuster budget marché, nombre de plats objectif, vitesse feu |
| Simulation | Bouton "Play" pour tester le niveau directement dans l'éditeur |
| Statistiques | Après X simulations automatiques : taux de réussite estimé, score moyen |
| Export JSON | Les niveaux sont exportés en JSON et uploadés sur le serveur (Remote Config) |

### 10.2 Format des données de niveau

```json
{
  "level_number": 3,
  "city": "Adjamé",
  "district": "Abidjan",
  "dish": {
    "name": "Garba",
    "ingredients": [
      {"id": "attieke", "color": "#FFD166", "icon_raw": "attieke_ball", "icon_cooked": "attieke_bowl"},
      {"id": "poisson", "color": "#1D3557", "icon_raw": "fish_whole", "icon_cooked": "fish_cut"},
      {"id": "huile", "color": "#FF8C42", "icon_raw": "oil_bottle", "icon_cooked": "oil_pan"}
    ]
  },
  "market": {
    "grid_cols": 7,
    "grid_rows": 8,
    "budget": 150,
    "cap_per_ingredient": 8,
    "cap_total": 24
  },
  "kitchen": {
    "grid_cols": 6,
    "grid_rows": 7,
    "target_dishes": 5,
    "fire_decay_speed": 1.0,
    "fire_start_zone": "ok",
    "filler_weights": {"charbon": 20, "maggi": 20, "piment": 15, "eau": 15, "ustensile": 30}
  },
  "mamie": {
    "name": "Mamie Adjoua",
    "challenge_type": "sans_maggi",
    "grid_preset": [[...]], 
    "target_dishes": 3,
    "difficulty": 4
  },
  "tutorial": false,
  "unlocks_recipe": true
}
```

### 10.3 Outil d'administration (Admin Panel)

Un **panel web** pour l'équipe opérationnelle :

| Fonctionnalité | Technologie |
|---|---|
| Gestion des joueurs | React/Next.js + API backend |
| Économie et balancing | Remote Config Firebase |
| Événements saisonniers | CRUD événements + scheduling |
| Analytics dashboard | Grafana ou Metabase connecté à BigQuery |
| Modération | Gestion reports, ban joueurs |
| Push notifications | Interface d'envoi ciblé |

---

## 11. AUDIO

### 11.1 Stack audio

| Option | Avantages | Inconvénients | Recommandation |
|---|---|---|---|
| **Unity Audio natif** | Gratuit, simple | Limité en mixage dynamique, crossfade | MVP / budget serré |
| **FMOD** | Mixage dynamique, transitions musique, événements audio | Licence payante (gratuit < $200K rev) | Recommandé |
| **Wwise** | Industrie standard AAA, très puissant | Complexe, lourd | Surdimensionné |

### 11.2 Spécifications audio

| Élément | Format | Qualité | Taille estimée |
|---|---|---|---|
| Musique (par zone) | OGG Vorbis | 128 kbps stereo | ~3-5 Mo par track |
| SFX (match, explosion, etc.) | WAV | 44.1 kHz 16-bit mono | ~50-200 Ko chacun |
| Voix Mamie (par ville) | OGG Vorbis | 64 kbps mono | ~1-2 Mo par Mamie |
| Ambiance marché | OGG Vorbis | 96 kbps stereo | ~2-3 Mo |

### 11.3 Musique adaptative

La musique en cuisine doit réagir à la jauge de feu :
- Feu "OK" → Tempo normal, instruments basiques
- Feu "Bon" → Ajout de percussions, tempo légèrement plus rapide
- Feu "Chaud" → Intensité max, tous instruments, énergie
- Feu "Froid" → Musique ralentit, instruments disparaissent, tension

FMOD gère nativement ces transitions via des paramètres liés au gameplay.

---

## 12. ANTI-TRICHE ET SÉCURITÉ

### 12.1 Principes

| Menace | Protection |
|---|---|
| Modification de l'APK | **Obfuscation** (IL2CPP + ProGuard), détection root/jailbreak |
| Memory hacking (Cheat Engine) | **Autorité serveur** sur l'économie, chiffrement RAM local |
| Replay d'achats | **Validation server-side** des reçus IAP |
| Score falsifié | **Validation serveur** : le client envoie les moves, le serveur recalcule |
| Man-in-the-middle | **Certificate pinning** + HTTPS obligatoire |
| Bot / automation | Rate limiting + heuristiques de détection |

### 12.2 Validation de gameplay

Pour chaque session soumise, le serveur vérifie :
- Le budget cauris correspond à ce qui a été prélevé
- Le score est physiquement atteignable (pas de score négatif, pas de cascade de 50)
- La durée de session est réaliste (pas de level en 0.5 seconde)
- Le nombre de plats produits est cohérent avec les ingrédients du panier

### 12.3 Build settings

| Paramètre | Valeur |
|---|---|
| Scripting backend | **IL2CPP** (pas Mono — IL2CPP compile en C++ natif, plus difficile à reverse) |
| Code stripping | **Activé** (réduit la taille et cache le code inutilisé) |
| Debug builds | **Jamais en production** |
| Logs en production | Désactivés (sauf crashlytics) |

---

## 13. PERFORMANCE ET OPTIMISATION MOBILE

### 13.1 Cibles de performance

| Paramètre | Cible budget phone | Cible flagship |
|---|---|---|
| FPS | **30 FPS stable** | **60 FPS** |
| RAM | < 300 Mo | < 500 Mo |
| CPU per frame | < 16ms (30fps) | < 8ms (60fps) |
| Batterie | < 5% par session de 15min | < 3% |
| Temps de chargement | < 5s (premier lancement), < 2s (niveaux suivants) | < 3s / < 1s |
| Taille APK | < 80 Mo | < 80 Mo |

### 13.2 Techniques d'optimisation

| Technique | Impact | Implémentation |
|---|---|---|
| **Object pooling** | Élimine GC spikes | Pool toutes les tuiles, particules, UI elements |
| **Sprite atlasing** | Réduit draw calls | 1 atlas par phase (marché, cuisine) |
| **IL2CPP** | +30% performance vs Mono | Build settings |
| **LOD simplifié** | Moins de détails sur vieux phones | Détection GPU, réduction particules |
| **Async loading** | Pas de freeze entre phases | Addressables + écran de transition Mamie |
| **Frame budget** | Répartir le travail sur plusieurs frames | Coroutines pour les cascades |

### 13.3 Devices de test minimum

| Device | Catégorie | Raison |
|---|---|---|
| **Tecno Spark 10** | Budget africain | Téléphone le plus vendu en CI |
| **Infinix Hot 30** | Budget+ africain | Très populaire en Afrique de l'Ouest |
| **Samsung Galaxy A14** | Milieu de gamme | Référence milieu de gamme mondiale |
| **Redmi Note 12** | Milieu de gamme+ | Populaire partout |
| **iPhone SE (3rd gen)** | Budget iOS | Device iOS minimum viable |
| **iPhone 14** | Flagship iOS | Référence iOS |
| **Samsung Galaxy S23** | Flagship Android | Référence Android |

---

## 14. CI/CD ET DÉPLOIEMENT

### 14.1 Pipeline

```
┌──────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐    ┌──────────┐
│ Git  │───▷│  Build   │───▷│  Tests   │───▷│  QA      │───▷│ Release  │
│ Push │    │ (Unity)  │    │ (Auto)   │    │ (Manual) │    │ (Stores) │
└──────┘    └──────────┘    └──────────┘    └──────────┘    └──────────┘
```

### 14.2 Outils

| Outil | Usage |
|---|---|
| **Git** (GitHub/GitLab) | Versioning du code |
| **Git LFS** | Fichiers volumineux (sprites, audio, scenes) |
| **Unity Cloud Build** ou **GameCI** (GitHub Actions) | Build automatique iOS/Android |
| **Fastlane** | Déploiement automatique App Store / Google Play |
| **Firebase App Distribution** | Distribution bêta testeurs |
| **TestFlight** (iOS) / **Google Play Internal Testing** | Bêta publique |
| **SonarQube** | Qualité du code C# |
| **Unity Test Framework** | Tests unitaires et d'intégration |

### 14.3 Environnements

| Environnement | Usage | Backend |
|---|---|---|
| **dev** | Développement local | Serveur local / Firebase Emulator |
| **staging** | Tests QA, bêta interne | Serveur staging (copie prod) |
| **production** | Joueurs réels | Serveur production (HA, auto-scaling) |

---

## 15. INFRASTRUCTURE CLOUD

### 15.1 Choix recommandé : Google Cloud Platform (GCP)

| Raison | Détail |
|---|---|
| Intégration Firebase | Firebase est natif GCP, pas de latence entre services |
| BigQuery | Analytics puissant, intégré Firebase |
| Cloud Run | Serverless containers pour l'API (scaling automatique) |
| Prix | Compétitif, free tier généreux |

### 15.2 Alternative : AWS

| Service AWS | Équivalent GCP | Usage |
|---|---|---|
| ECS / Fargate | Cloud Run | Conteneurs API |
| RDS PostgreSQL | Cloud SQL | Base relationnelle |
| ElastiCache | Memorystore | Redis |
| S3 | Cloud Storage | Assets |
| CloudFront | Cloud CDN | CDN |
| Lambda | Cloud Functions | Serverless |
| Cognito | Firebase Auth | Authentification |

### 15.3 Estimations de coûts (au lancement, < 50K MAU)

| Service | Coût mensuel estimé |
|---|---|
| Serveurs API (Cloud Run / ECS) | $50-150 |
| PostgreSQL managé | $50-100 |
| Redis managé | $30-50 |
| Firebase (Auth, FCM, Analytics) | $0 (free tier) |
| CDN (Cloudflare) | $0-20 (free tier + Pro) |
| Stockage assets (S3/GCS) | $5-20 |
| **Total lancement** | **$135-340/mois** |

À 1M MAU, budget infrastructure : ~$2,000-5,000/mois.

---

## 16. LOCALISATION ET INTERNATIONALISATION

### 16.1 Langues

| Langue | Priorité | Marché |
|---|---|---|
| **Français** | P0 — Langue principale | Côte d'Ivoire, Sénégal, Mali, Cameroun, diaspora |
| **Français ivoirien / Nouchi** | P0 — Dialogues Mamie | Authenticité, immersion |
| **Anglais** | P1 — Lancement mondial | Nigeria, Ghana, diaspora anglophone |
| **Arabe** | P2 — Post-lancement | Afrique du Nord |
| **Portugais** | P2 — Post-lancement | Angola, Mozambique, Brésil |

### 16.2 Système de localisation

| Composant | Technologie |
|---|---|
| Textes UI | Unity Localization Package (fichiers CSV/JSON) |
| Voix Mamie | Fichiers audio par langue/dialecte (Addressables) |
| Images avec texte | Versions par langue dans les atlas |
| Dates et nombres | Formatage CultureInfo.InvariantCulture adapté |

---

## 17. ACCESSIBILITÉ

| Fonctionnalité | Implémentation |
|---|---|
| **Daltonisme** | Tuiles distinguées par Couleur + Forme + Motif (triple encoding) |
| **Taille des tuiles** | Minimum 46pt (déjà optimisé dans le GDD) |
| **Mode vibration off** | Option dans les paramètres |
| **Mode son off** | Indicateurs visuels suffisants pour jouer sans son |
| **Taille texte** | Support Dynamic Type (iOS) / Font scaling (Android) |
| **Sous-titres Mamie** | Toutes les voix ont des sous-titres affichés |
| **Contraste** | Ratio minimum 4.5:1 pour tout texte (WCAG AA) |

---

## 18. ÉQUIPE ET BUDGET ESTIMÉ

### 18.1 Équipe minimum viable (MVP → Soft Launch)

| Rôle | Nombre | Profil |
|---|---|---|
| **Game Designer / Product Owner** | 1 | Expérience match-3, connaissance culture ivoirienne |
| **Développeur Unity Senior** | 1 | 5+ ans Unity mobile, architecture, opti |
| **Développeur Unity Mid** | 1-2 | 3+ ans Unity, UI, animations |
| **Développeur Backend** | 1 | Node.js/TypeScript, PostgreSQL, Firebase |
| **Artiste 2D / UI** | 1 | Style cartoon, expérience mobile game |
| **Artiste 2D Personnages** | 1 (freelance possible) | Character design, animations Spine/Lottie |
| **Sound Designer** | 1 (freelance) | Musique africaine, SFX, voix |
| **QA Tester** | 1 | Appareils Android budget, iOS |
| **Total** | **7-9 personnes** |

### 18.2 Budget estimé (12 mois jusqu'au soft launch)

| Poste | Coût estimé (USD) |
|---|---|
| Salaires équipe (9 personnes × 12 mois) | $250,000 - $500,000 (selon localisation) |
| Outils et licences (Unity Pro, FMOD, plugins) | $5,000 - $10,000 |
| Infrastructure cloud (12 mois) | $2,000 - $5,000 |
| Acquisition utilisateurs (soft launch) | $20,000 - $50,000 |
| Devices de test | $3,000 - $5,000 |
| Musiques et sons originaux | $10,000 - $20,000 |
| Voix actrices (6 Mamies) | $5,000 - $10,000 |
| **Total estimé** | **$295,000 - $600,000** |

**Note :** Si l'équipe est basée à Abidjan ou dans un hub tech africain (Lagos, Nairobi), les salaires peuvent être significativement inférieurs. Un studio indie africain peut viser le bas de la fourchette.

---

## 19. PLANNING DE DÉVELOPPEMENT

### 19.1 Phases

| Phase | Durée | Livrables |
|---|---|---|
| **Pré-production** | 2 mois | GDD finalisé, prototypes papier/digital, art direction validée, tech stack sélectionné |
| **Prototype** | 2 mois | Core loop jouable (1 niveau complet : marché → cuisine), mécanique match recette validée |
| **Production Alpha** | 4 mois | 15-20 niveaux jouables, tutoriel, progression, économie, système Mamie, UI complète |
| **Production Bêta** | 2 mois | 50+ niveaux, social (amis, vies, classements), IAP, pubs, polish animations/son/haptics |
| **Soft Launch** | 2 mois | Lancement limité (CI + Sénégal), métriques, itération, balancing |
| **Global Launch** | — | Lancement mondial iOS + Android |
| **Total pré-production → soft launch** | **~12 mois** |

### 19.2 Métriques de go/no-go pour le global launch

| Métrique | Seuil minimum |
|---|---|
| Rétention J1 | > 40% |
| Rétention J7 | > 15% |
| Rétention J30 | > 7% |
| ARPDAU (revenu par joueur actif par jour) | > $0.05 |
| CPI (coût par installation) | < $1.50 (Afrique), < $3.00 (global) |
| Crash rate | < 1% |
| Session length | > 6 minutes |

---

## 20. RÉSUMÉ DU STACK TECHNIQUE COMPLET

```
┌─────────────────────────────────────────────────────────────┐
│                    MAMIE CUISINE — STACK                     │
├─────────────────────────────────────────────────────────────┤
│ MOTEUR         │ Unity 2022 LTS, URP, C#                    │
│ ANIMATIONS     │ DOTween Pro, Spine/Lottie (personnages)     │
│ AUDIO          │ FMOD (musique adaptative) + Unity Audio     │
│ HAPTICS        │ Nice Vibrations                             │
│ BACKEND        │ Node.js + TypeScript (NestJS)               │
│ BDD PRINCIPALE │ PostgreSQL (données, économie, progression) │
│ CACHE          │ Redis (leaderboards, sessions, rate limit)  │
│ TEMPS RÉEL     │ Firebase Realtime DB (social, vies, notifs) │
│ AUTH           │ Firebase Auth (guest, FB, Google, Apple, OTP)│
│ IAP            │ Unity IAP (Apple/Google) + CinetPay (MoMo)  │
│ PUB            │ AdMob / AppLovin MAX (mediation)            │
│ ANALYTICS      │ Firebase Analytics + GameAnalytics + BigQuery│
│ CDN            │ Cloudflare (PoP Abidjan)                    │
│ ASSETS DYNAMIQ │ Unity Addressables                          │
│ PUSH NOTIFS    │ Firebase Cloud Messaging                    │
│ REMOTE CONFIG  │ Firebase Remote Config                      │
│ A/B TESTING    │ Firebase A/B Testing                        │
│ CRASH REPORT   │ Firebase Crashlytics                        │
│ CI/CD          │ GameCI (GitHub Actions) + Fastlane          │
│ CLOUD          │ Google Cloud Platform (Cloud Run, Cloud SQL) │
│ ADMIN PANEL    │ React + Next.js                             │
│ SÉCURITÉ       │ IL2CPP, cert pinning, server authority      │
│ PAIEMENT AFRIQUE│ CinetPay (Orange Money, MTN MoMo, Wave)   │
└─────────────────────────────────────────────────────────────┘
```

---

*Spécifications techniques — Mamie Cuisine — Version 1.0*
*Stack optimisé pour le marché africain (téléphones budget, connexions 3G/4G, paiement mobile money) tout en respectant les standards des top match-3 mondiaux.*
