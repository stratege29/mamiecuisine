# MAMIE CUISINE - Plan de Realisation General

## Vue d'ensemble du projet

**Mamie Cuisine** est un jeu mobile match-3 centre sur la cuisine ivoirienne, construit avec Unity (C#) et un backend Node.js/TypeScript. Le projet couvre 22 sprints de 2 semaines (environ 11 mois) de la pre-production au soft launch.

---

## 0. ETAT D'AVANCEMENT

**Dernier sprint termine : Sprint 3** (Pre-production)
**Prochain sprint : Sprint 4** (Prototype - Grid Engine Marche)

### Progression par sprint

| Sprint | Phase | Statut | Completude | Notes |
|--------|-------|--------|------------|-------|
| **1** | Pre-prod | TERMINE | **100%** | Core architecture + CI/CD complets. TextMeshPro, Addressables, DOTween Free, Firebase SDK (Auth/Analytics/Crashlytics) integres. HapticsManager natif cree. 219 tests passing. |
| **2** | Pre-prod | TERMINE | **100%** (code) | Grid prototype complet avec match prevention (21 fichiers, 2697 lignes : 1835 prod + 862 tests). 219 tests passing. GameEvents exception handling ameliore. Art assets necessitent artiste 2D. |
| **3** | Pre-prod | TERMINE | **92%** | Backend NestJS complet (12 endpoints, 5 tables, JWT auth). Unity NetworkManager + AuthManager. E2E test validé. ScriptableObjects créés (7 types). 3 tables déférées (inventory, purchases, friendships). [Audit complet](sprint-03-final-audit.md) |
| **4** | Prototype | EN COURS | 0% | Grid Engine Marche (match-3 classique) |
| **5-22** | — | NON COMMENCE | 0% | — |

### Deviations techniques par rapport au plan initial

| Element prevu | Realite | Impact |
|---------------|---------|--------|
| Unity 2022 LTS | **Unity 6** (6000.2.3f1) + URP 17 | Aucun impact negatif, API plus recente |
| Old Input (UnityEngine.Input) | **New Input System** 1.14.2 (exclusif) | SwipeInputManager reecrit, asmdefs mis a jour |
| DOTween Pro pour animations | **Coroutines + Vector3.Lerp** (ease-out) | Fonctionnel mais moins flexible. DOTween a installer avant Alpha UI |
| Sprites placeholder 11 types | **Couleurs programmatiques** (sprite blanc 32x32) | Suffisant pour prototype, vrais sprites necessaires Sprint 4+ |
| Addressables installe | **Script editor pret**, package non installe | AddressablesGroupSetup.cs utilise reflection, a activer quand le package sera ajoute |

### Dette technique accumulee

1. **Plugins manquants** : DOTween, TextMeshPro, Firebase SDK, Addressables, Nice Vibrations, Localization — necessitent installation manuelle via Unity Editor ou Package Manager
2. **Assets manquants** : Sprites placeholder (11 types), sprite atlases, fonds marche/cuisine, guide style visuel — necessitent artiste 2D
3. ~~**Prevention matchs initiaux**~~ : **RESOLU** — `GridGenerator.FillGrid()` implemente avec verification anti-match (85+ tests)
4. ~~**Tests Sprint 2**~~ : **RESOLU** — 4 fichiers tests EditMode ajoutés (GridDataTests, GridGeneratorTests, TileTypeTests, TileAndGridCellTests) = 85+ tests, 862 lignes
5. **Documentation** : Workflow artiste -> Unity non documente
6. **Readability test 320pt** : Test visuel sur device physique budget non effectue

### Fichiers existants (post Sprint 3)

```
Assets/_Project/Scripts/
├── Core/           Singleton, GameEvents, GameManager, GameState, SceneLoader, Interfaces (Sprint 1)
├── Utils/          GameConstants, ObjectPool, Extensions (Sprint 1)
├── Gameplay/       TileType, Tile, GridCell, GridData, GridGenerator, TileView,
│                   TilePoolManager, GridView, SwipeInputManager, GravitySystem, GridController (Sprint 2)
├── Data/           SO_ColorPalette, SO_TileSpriteConfig (Sprint 2)
│                   SO_IngredientData, SO_FillerData, SO_DishData, SO_LevelConfig,
│                   SO_PowerUpData, SO_MamieData, PlayerProgress (Sprint 3)
├── UI/             DebugOverlay, DebugPanel (Sprint 2)
├── Audio/          (vide)
├── Economy/        (vide)
├── Network/        NetworkManager (Sprint 3)
├── Auth/           AuthManager (Sprint 3)
├── Tests/          E2E_AuthTest (Sprint 3)
└── Social/         (vide)

Assets/Editor/      SpriteImportProcessor, AddressablesGroupSetup (Sprint 2)
Assets/Tests/       EditMode (7 fichiers: Core 4 + Gameplay 4), PlayMode (asmdef uniquement) (Sprint 1-2)

backend/            NestJS backend (Sprint 3)
├── src/
│   ├── config/     TypeORM, Redis config
│   ├── database/   5 entities, migrations, seeds
│   ├── modules/    auth, player, game, economy, health
│   └── main.ts
├── docker-compose.yml
└── package.json    879 packages, 12 API endpoints
```

---

## 1. EQUIPE D'AGENTS

L'equipe est composee de 7 agents specialises, chacun couvrant un domaine critique du projet.

### 1.1 Composition

| # | Agent | Type | Role | Responsabilites principales |
|---|-------|------|------|---------------------------|
| 1 | **Architecte Systemes** | `unity-core-architect` | Lead technique | GameManager, GameState, flux de jeu, EventBus, singletons, scene loading, boot sequence, assembly definitions |
| 2 | **Developpeur Gameplay** | `unity-gameplay-dev` | Moteur de jeu | Grid Engine (marche + cuisine), match-3, match recette, power-ups, tuiles speciales, cascades, jauge de feu, scoring, combos |
| 3 | **Developpeur UI/UX** | `unity-ui-expert` | Interface & experience | HUD (marche/cuisine), menus, carte, transitions, animations DOTween, safe area, popups, score display, localisation |
| 4 | **Ingenieur Audio** | `unity-audio-engineer` | Son & rythme | AudioManager, musique adaptative (FMOD), SFX, voix Mamie, mixage dynamique, haptics synchro |
| 5 | **Specialiste Data & Economie** | `unity-data-economy` | Donnees & monetisation | Schemas (GameData, LevelData, PlayerProgress), IAP, pubs (AdMob), CinetPay, boutique, cauris, balancing economie |
| 6 | **QA & Outillage** | `unity-qa-tooling` | Qualite & outils | Tests unitaires/integration, Level Editor Unity, debug overlays, CI/CD (GameCI), validation builds, performance profiling |
| 7 | **Developpeur Backend** | `general-purpose` | Serveur & infra | NestJS API, PostgreSQL, Redis, Firebase (Auth, FCM, Analytics), CloudFlare CDN, admin panel React |

### 1.2 Matrice de responsabilites par phase

| Phase | Architecte | Gameplay | UI/UX | Audio | Data/Eco | QA | Backend |
|-------|-----------|----------|-------|-------|----------|-----|---------|
| Pre-production | **Lead** | Support | Support | Planning | Planning | Setup CI | Setup |
| Prototype | Support | **Lead** | Support | - | Schemas | Tests | API base |
| Alpha Core | Support | **Lead** | **Lead** | Start | **Lead** | Tests | API game |
| Alpha Contenu | Support | Support | **Lead** | **Lead** | Content | Tests | API social |
| Beta | Support | Polish | Polish | Polish | **Lead** | **Lead** | **Lead** |
| Soft Launch | Monitor | Fix | Fix | Fix | Analytics | **Lead** | **Lead** |

### 1.3 Communication inter-agents

```
                    Architecte Systemes
                   /    |    |    \
                  /     |    |     \
          Gameplay   UI/UX  Audio  Data/Eco
              \       |      |      /
               \      |      |     /
                 QA & Outillage
                       |
                    Backend
```

- L'**Architecte** definit les interfaces et le EventBus que tous utilisent
- Le **Gameplay** expose les evenements de jeu consommes par UI, Audio et Data
- Le **QA** valide le travail de tous les agents
- Le **Backend** synchronise avec Data/Eco pour l'autorite serveur

---

## 2. ARCHITECTURE TECHNIQUE

### 2.1 Stack Client (Unity)

```
Unity 6 (6000.2.3f1) + URP 17
├── C# (.NET Standard 2.1)
├── New Input System 1.14.2 (activeInputHandler: 1)        [INSTALLE]
├── Unity Ads 4.4.2                                        [INSTALLE]
├── Unity Analytics 3.8.1                                  [INSTALLE]
├── Unity IAP (Purchasing 4.12.2)                          [INSTALLE]
├── DOTween Pro (animations)                               [A INSTALLER]
├── Nice Vibrations (haptics)                              [A INSTALLER]
├── FMOD (audio adaptatif)                                 [A INSTALLER]
├── Spine/Lottie (personnages Mamie)                       [A INSTALLER]
├── Firebase SDK (Auth, Analytics, Crashlytics, RC, FCM)   [A INSTALLER]
├── AdMob / AppLovin MAX                                   [A INSTALLER]
├── Addressables (assets dynamiques)                       [A INSTALLER]
├── TextMeshPro                                            [A INSTALLER]
└── Unity Localization                                     [A INSTALLER]
```

### 2.2 Stack Serveur

```
Node.js + TypeScript (NestJS)
├── PostgreSQL (donnees, economie, progression)
├── Redis (cache, leaderboards, sessions)
├── Firebase Realtime DB (social temps reel)
├── Cloudflare CDN (assets, PoP Abidjan)
├── CinetPay (Orange Money, MTN MoMo)
├── Google Cloud Platform (Cloud Run, Cloud SQL)
└── React + Next.js (Admin Panel)
```

### 2.3 Architecture Modules Client

```
┌─────────────────────────────────────────┐
│              CORE SYSTEMS               │
│  GameManager | EventBus | SceneLoader   │
│  SaveManager | PoolManager | Config     │
├─────────────────────────────────────────┤
│              GAMEPLAY                   │
│  GridEngine | MatchDetector | Gravity   │
│  RecipeMatch | MarketLogic | KitchenLogic│
│  MamieChallenge | PowerUpSystem         │
├─────────────────────────────────────────┤
│              UI / UX                    │
│  UIManager | HUDMarket | HUDKitchen    │
│  MapScreen | MenuSystem | Transitions   │
│  ScorePopup | ComboDisplay | Tutorials  │
├─────────────────────────────────────────┤
│              AUDIO                      │
│  AudioManager | MusicController         │
│  SFXController | VoiceManager           │
│  HapticManager | AdaptiveMusic          │
├─────────────────────────────────────────┤
│              DATA & ECONOMY             │
│  EconomyManager | CaurisSystem          │
│  IAPManager | AdManager | ShopSystem    │
│  LevelDataLoader | PlayerProgress       │
├─────────────────────────────────────────┤
│              NETWORK                    │
│  NetworkManager | AuthManager           │
│  SocialManager | LeaderboardManager     │
│  CloudSaveManager | RemoteConfigManager │
└─────────────────────────────────────────┘
```

---

## 3. ROADMAP DES SPRINTS

### Vue d'ensemble (22 sprints, 44 semaines)

```
PHASE 1: PRE-PRODUCTION          [S1───S2───S3]                    6 semaines
PHASE 2: PROTOTYPE               [S4───S5───S6]                    6 semaines
PHASE 3: ALPHA - SYSTEMES CORE   [S7───S8───S9───S10]              8 semaines
PHASE 4: ALPHA - CONTENU & UI    [S11──S12──S13──S14]              8 semaines
PHASE 5: BETA                    [S15──S16──S17──S18]              8 semaines
PHASE 6: PRE-LANCEMENT           [S19──S20]                        4 semaines
PHASE 7: SOFT LAUNCH             [S21──S22]                        4 semaines
                                                           Total: 44 semaines
```

### Detail par sprint

| Sprint | Semaines | Phase | Objectif principal | Agents leads | Statut |
|--------|----------|-------|-------------------|-------------|--------|
| **1** | S1-S2 | Pre-prod | Setup projet, architecture Unity, CI/CD | Architecte, QA | FAIT (~75%) |
| **2** | S3-S4 | Pre-prod | Prototypage grid, art direction, pipeline assets | Gameplay, UI/UX | FAIT (~65%) |
| **3** | S5-S6 | Pre-prod | Backend fondation, schemas BDD, auth | Backend, Data/Eco | —
| **4** | S7-S8 | Prototype | Grid Engine marche (match-3 classique) | Gameplay |
| **5** | S9-S10 | Prototype | Grid Engine cuisine (match recette) | Gameplay |
| **6** | S11-S12 | Prototype | Flow complet 1 niveau, validation core loop | Tous |
| **7** | S13-S14 | Alpha Core | Tutoriel + systeme de niveaux | Gameplay, UI/UX |
| **8** | S15-S16 | Alpha Core | Systeme Mamie (boss) + contraintes | Gameplay, UI/UX |
| **9** | S17-S18 | Alpha Core | Economie cauris + power-ups | Data/Eco, Gameplay |
| **10** | S19-S20 | Alpha Core | Jauge de feu + scoring + etoiles | Gameplay, UI/UX |
| **11** | S21-S22 | Alpha UI | UI complete (HUD, menus, transitions) | UI/UX |
| **12** | S23-S24 | Alpha UI | Integration Mamie 5 couches | UI/UX, Audio |
| **13** | S25-S26 | Alpha UI | Carte CI + progression + 20 niveaux | UI/UX, Data/Eco |
| **14** | S27-S28 | Alpha UI | Audio complet + haptics + animations polish | Audio, UI/UX |
| **15** | S29-S30 | Beta | Backend complet + save cloud + anti-triche | Backend, QA |
| **16** | S31-S32 | Beta | Social (amis, vies, classements) | Backend, UI/UX |
| **17** | S33-S34 | Beta | Monetisation (IAP, pubs, CinetPay) | Data/Eco, Backend |
| **18** | S35-S36 | Beta | 50+ niveaux + balancing + evenements | Data/Eco, QA |
| **19** | S37-S38 | Pre-launch | Optimisation performance + QA devices | QA, Architecte |
| **20** | S39-S40 | Pre-launch | Analytics + A/B testing + stores | Backend, QA |
| **21** | S41-S42 | Soft Launch | Deploiement CI/Senegal + monitoring | Tous |
| **22** | S43-S44 | Soft Launch | Iterations + preparation global launch | Tous |

---

## 4. LIVRABLES PAR PHASE

### Phase 1 - Pre-production (Sprints 1-3) — EN COURS

| Livrable | Statut |
|----------|--------|
| Projet Unity configure (URP, assemblies, folder structure) | FAIT (Sprint 1) |
| Pipeline CI/CD fonctionnel (GameCI) | FAIT (Sprint 1, Fastlane non configure) |
| Architecture EventBus + GameManager | FAIT (Sprint 1) |
| Prototype grille jouable (swipe, gravite, spawn) | FAIT (Sprint 2) |
| Prototype visuel des tuiles (art direction Wax Moderne) | PARTIEL (couleurs OK, sprites reportes) |
| Pipeline import assets (ASTC, Addressables) | PARTIEL (scripts prets, packages a installer) |
| Backend NestJS avec auth Firebase fonctionnelle | A FAIRE (Sprint 3) |
| Schema PostgreSQL deploye en staging | A FAIRE (Sprint 3) |
| Plugins tiers installes | A FAIRE (6 plugins manquants) |

### Phase 2 - Prototype (Sprints 4-6)
- Grid Engine marche jouable (7x8, match-3, gravite, cascades)
- Grid Engine cuisine jouable (6x7, match recette 3 ingredients differents)
- Flow complet : marche -> panier -> cuisine -> resultat
- Tuiles speciales (Elan, Tornade, Explosion)
- **Milestone : Core loop validee par playtests**

### Phase 3 - Alpha Core (Sprints 7-10)
- Tutoriel guide (niveaux 1-3)
- Systeme Mamie (6 types de defis boss)
- Economie cauris complete (gains, depenses, credit Mamie)
- 6 power-ups implementes
- Jauge de feu avec zones et multiplicateurs
- Systeme scoring + etoiles (1-3 par stage)
- 10 niveaux jouables et equilibres

### Phase 4 - Alpha Contenu & UI (Sprints 11-14)
- HUD marche et cuisine finaux
- Ecrans : menu principal, carte CI, parametres, cahier recettes
- Integration Mamie 5 couches (voix, transitions, boss, carte, micro-details)
- Carte de Cote d'Ivoire interactive avec 20 niveaux
- Audio adaptatif (musique reactive jauge feu)
- SFX + voix Mamie + haptics
- Animations polies (swap, cascade, production plat)
- **Milestone : Alpha jouable de bout en bout**

### Phase 5 - Beta (Sprints 15-18)
- Backend production-ready (HTTPS, rate limiting, validation)
- Sauvegarde cloud + migration comptes
- Social : amis, envoi vies, classements, partage WhatsApp
- IAP (Google Play, App Store) + CinetPay (Mobile Money)
- Publicites (rewarded + interstitiel)
- 50+ niveaux equilibres
- Systeme evenements saisonniers
- Connexion quotidienne et recompenses
- **Milestone : Beta feature-complete**

### Phase 6 - Pre-lancement (Sprints 19-20)
- Performance validee sur 7 devices cibles (Tecno Spark → iPhone 14)
- APK < 80 Mo, 30 FPS stable sur budget phones
- Analytics Firebase + GameAnalytics instrumentes
- A/B testing pret (Remote Config)
- Builds stores (App Store + Google Play) soumis
- Localisation FR + EN

### Phase 7 - Soft Launch (Sprints 21-22)
- Deploiement CI + Senegal
- Monitoring metriques (retention J1 > 40%, J7 > 15%)
- Iterations rapides basees sur les donnees
- Fix critiques et balancing
- **Milestone : Metriques go/no-go validees pour global launch**

---

## 5. METRIQUES DE SUCCES

### KPIs par phase

| Metrique | Prototype | Alpha | Beta | Soft Launch | Global Target |
|----------|-----------|-------|------|-------------|---------------|
| Retention J1 | - | > 30% | > 35% | > 40% | > 45% |
| Retention J7 | - | - | > 12% | > 15% | > 20% |
| Session length | > 3 min | > 5 min | > 7 min | > 8 min | 8-15 min |
| Crash rate | < 5% | < 3% | < 1.5% | < 1% | < 0.5% |
| FPS (budget phone) | 20+ | 25+ | 28+ | 30 stable | 30 stable |
| APK size | - | < 120 Mo | < 100 Mo | < 80 Mo | < 80 Mo |
| Niveaux | 1 | 10 | 50+ | 50+ | 100+ |

### Metriques de go/no-go (soft launch -> global)

| Metrique | Seuil minimum |
|----------|--------------|
| Retention J1 | > 40% |
| Retention J7 | > 15% |
| Retention J30 | > 7% |
| ARPDAU | > $0.05 |
| CPI (Afrique) | < $1.50 |
| Crash rate | < 1% |
| Session length | > 6 minutes |

---

## 6. GESTION DES RISQUES

| Risque | Probabilite | Impact | Mitigation |
|--------|-------------|--------|-----------|
| Match recette pas fun | Moyenne | Critique | Playtests des le sprint 5, pivot possible vers variante |
| Performance sur budget phones | Haute | Haute | Tests devices des le sprint 4, budget frame strict |
| Paiement Mobile Money instable | Moyenne | Haute | Fallback sur stores classiques, tests CinetPay des sprint 17 |
| Retention basse au soft launch | Moyenne | Critique | A/B testing agressif, tutoriel optimise, difficulte adaptative |
| Taille APK > 80 Mo | Moyenne | Haute | Addressables des le debut, assets on-demand, compression ASTC |
| Backend non scalable | Basse | Haute | Load testing sprint 19, auto-scaling Cloud Run |
| Problemes legaux recettes | Basse | Moyenne | Recettes simplifiees/inspirees, pas de copie exacte |

---

## 7. CONVENTIONS DE DEVELOPPEMENT

### Structure des dossiers Unity

```
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Core/          (GameManager, EventBus, SceneLoader)
│   │   ├── Gameplay/      (GridEngine, Match, PowerUps)
│   │   ├── UI/            (Screens, HUD, Popups)
│   │   ├── Audio/         (AudioManager, MusicController)
│   │   ├── Data/          (ScriptableObjects, Configs)
│   │   ├── Economy/       (CaurisSystem, IAPManager)
│   │   ├── Network/       (API, Auth, CloudSave)
│   │   ├── Social/        (Friends, Leaderboard)
│   │   └── Utils/         (Extensions, Constants, Pool)
│   ├── Prefabs/
│   ├── Scenes/
│   ├── ScriptableObjects/
│   ├── Sprites/
│   ├── Audio/
│   ├── Animations/
│   ├── Shaders/
│   └── Resources/
├── Plugins/
├── StreamingAssets/
└── AddressableAssets/
```

### Conventions de nommage

- Classes : `PascalCase` (ex: `GridEngine`, `MarketManager`)
- Methodes : `PascalCase` (ex: `DetectMatch()`, `ProduceDish()`)
- Variables privees : `_camelCase` (ex: `_gridData`, `_caurisBalance`)
- Constantes : `UPPER_SNAKE` (ex: `MAX_INGREDIENTS`, `GRID_COLS`)
- Evenements : `On` prefix (ex: `OnDishProduced`, `OnFireChanged`)
- ScriptableObjects : `SO_` prefix (ex: `SO_LevelConfig`, `SO_DishData`)

### Branching Git

```
main           ← builds de release
├── develop    ← integration continue
│   ├── feature/grid-engine
│   ├── feature/mamie-system
│   ├── feature/economy
│   └── fix/cascade-bug
└── release/v0.1-alpha
```

---

## 8. INDEX DES PLANS DE SPRINT

| Fichier | Sprint | Phase | Contenu | Statut |
|---------|--------|-------|---------|--------|
| [sprint-01.md](sprint-01.md) | Sprint 1 | Pre-production | Setup projet, architecture, CI/CD | FAIT (100%) |
| [sprint-02.md](sprint-02.md) | Sprint 2 | Pre-production | Prototypage grid, art direction | FAIT (100%) |
| [sprint-03.md](sprint-03.md) | Sprint 3 | Pre-production | Backend fondation, schemas, auth | FAIT (92%) - [Audit](sprint-03-final-audit.md) |
| [sprint-04.md](sprint-04.md) | Sprint 4 | Prototype | Grid Engine marche | EN COURS |
| [sprint-05.md](sprint-05.md) | Sprint 5 | Prototype | Grid Engine cuisine | A FAIRE |
| [sprint-06.md](sprint-06.md) | Sprint 6 | Prototype | Flow complet, validation core loop | A FAIRE |
| [sprint-07.md](sprint-07.md) | Sprint 7 | Alpha Core | Tutoriel + systeme de niveaux | A FAIRE |
| [sprint-08.md](sprint-08.md) | Sprint 8 | Alpha Core | Systeme Mamie boss | A FAIRE |
| [sprint-09.md](sprint-09.md) | Sprint 9 | Alpha Core | Economie cauris + power-ups | A FAIRE |
| [sprint-10.md](sprint-10.md) | Sprint 10 | Alpha Core | Jauge de feu + scoring | A FAIRE |
| [sprint-11.md](sprint-11.md) | Sprint 11 | Alpha UI | UI complete | A FAIRE |
| [sprint-12.md](sprint-12.md) | Sprint 12 | Alpha UI | Integration Mamie 5 couches | A FAIRE |
| [sprint-13.md](sprint-13.md) | Sprint 13 | Alpha UI | Carte + progression + niveaux | A FAIRE |
| [sprint-14.md](sprint-14.md) | Sprint 14 | Alpha UI | Audio + haptics + polish | A FAIRE |
| [sprint-15.md](sprint-15.md) | Sprint 15 | Beta | Backend complet + securite | A FAIRE |
| [sprint-16.md](sprint-16.md) | Sprint 16 | Beta | Social features | A FAIRE |
| [sprint-17.md](sprint-17.md) | Sprint 17 | Beta | Monetisation | A FAIRE |
| [sprint-18.md](sprint-18.md) | Sprint 18 | Beta | Contenu + balancing | A FAIRE |
| [sprint-19.md](sprint-19.md) | Sprint 19 | Pre-launch | Performance + QA | A FAIRE |
| [sprint-20.md](sprint-20.md) | Sprint 20 | Pre-launch | Analytics + stores | A FAIRE |
| [sprint-21.md](sprint-21.md) | Sprint 21 | Soft Launch | Deploiement + monitoring | A FAIRE |
| [sprint-22.md](sprint-22.md) | Sprint 22 | Soft Launch | Iterations + global prep | A FAIRE |

---

*Plan de realisation - Mamie Cuisine - Genere le 2026-02-11 - Mis a jour le 2026-02-11 (post Sprint 2)*
