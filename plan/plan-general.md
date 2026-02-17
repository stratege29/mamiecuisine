# MAMIE CUISINE - Plan de Realisation General

## Vue d'ensemble du projet

**Mamie Cuisine** est un jeu mobile match-3 centre sur la cuisine ivoirienne, construit avec Unity (C#) et un backend Node.js/TypeScript. Le projet couvre 22 sprints de 2 semaines (environ 11 mois) de la pre-production au soft launch.

---

## 0. ETAT D'AVANCEMENT

**Dernier sprint termine : Sprint 18** (Beta - 50+ Niveaux, Balancing & Evenements)
**Prochain sprint : Sprint 19** (Pre-launch - Optimisation Performance)

### Progression par sprint

| Sprint | Phase | Statut | Completude | Notes |
|--------|-------|--------|------------|-------|
| **1** | Pre-prod | TERMINE | **100%** | Core architecture + CI/CD complets. TextMeshPro, Addressables, DOTween Free, Firebase SDK (Auth/Analytics/Crashlytics) integres. HapticsManager natif cree. 219 tests passing. |
| **2** | Pre-prod | TERMINE | **100%** (code) | Grid prototype complet avec match prevention (21 fichiers, 2697 lignes : 1835 prod + 862 tests). 219 tests passing. GameEvents exception handling ameliore. Art assets necessitent artiste 2D. |
| **3** | Pre-prod | TERMINE | **92%** | Backend NestJS complet (12 endpoints, 5 tables, JWT auth). Unity NetworkManager + AuthManager. E2E test validé. ScriptableObjects créés (7 types). 3 tables déférées (inventory, purchases, friendships). [Audit complet](sprint-03-final-audit.md) |
| **4** | Prototype | TERMINE | **100%** | Grid Engine Marche complet (7x8, match-3 classique, cascades, gravite, tuiles speciales, budget timer, panier, scoring). 18+ fichiers Gameplay. SwipeInputManager, CascadeController, SpecialTileFactory, MarketGameManager. |
| **5** | Prototype | TERMINE | **100%** | Grid Engine Cuisine complet (6x7, match recette 3 ingredients differents, jauge de feu 5 zones, fillers avec effets, scoring multiplicateurs). 6 nouveaux fichiers Gameplay + 3 UI + 88 unit tests. |
| **6** | Prototype | TERMINE | **100%** | Flow complet 1 niveau (Intro→Market→Recap→Kitchen→Victory/Defeat). LevelFlowManager orchestrateur, GameSessionService (cauris offline), SO_LevelConfig/SO_DishData, 3 UI screens, LevelDebugPanel, AllocoLevelSetup. 11 nouveaux fichiers + 8 modifies + 23 unit tests. |
| **7** | Alpha Core | TERMINE | **100%** | Tutoriel guide (niveaux 1-3), systeme de niveaux (progression + sauvegarde), systeme de vies (5 max, regen 30 min), 5 niveaux configures (Zone Abidjan). LevelManager (Singleton), LivesManager, TutorialManager, 3 UI scripts (TutorialOverlay, LivesDisplay, NoLivesPopup), Sprint7LevelSetup editor tool. 11 nouveaux fichiers + 4 modifies + 37 unit tests. |
| **8** | Alpha Core | TERMINE | **100%** | Systeme Mamie boss complet (6 contraintes, grille pregeneree, mode moves limites). SO_MamieData (6 Mamies), IMamieConstraint + 6 implementations (SansMaggi, ViteVite, AvecLesRestes, PlatVIP, CommandeSpeciale, GoutParfait), MamieChallengeManager, MamieStarsManager, obstacle tiles. 3 UI scripts (MamieDialogueUI, MamieBannerUI, MoveCounterUI), Sprint8LevelSetup editor tool. 17 nouveaux fichiers + 6 modifies + 55 unit tests. |
| **9** | Alpha Core | TERMINE | **100%** | Economie cauris complete (CaurisManager wallet, TransactionLog, InventoryManager, DailyRewardManager 7-day streak, CreditMamieManager safety net). 5 power-ups (PoussePousse, AllumeFeu, Melangeur, OeilDeMamie, PanierDAvance) via IPowerUp+PowerUpFactory. 3 legendaires (Adjovan wildcard, Kankankan fire lock x3, SelDuVillage x2) via ILegendaryEffect+LegendaryEffectFactory. PowerUpSelection phase dans LevelFlowManager. GameSessionService refactored vers CaurisManager. 6 UI scripts (CaurisDisplay, PowerUpSelection, PowerUpActivation, DailyRewardPopup, CreditMamiePopup, Inventory). Sprint9EconomySetup editor tool. 37 nouveaux fichiers + 10 modifies + ~62 unit tests. |
| **10** | Alpha Core | TERMINE | **100%** | Jauge de feu polish (courbe progressive 3 phases: 0.6x/1.0x/1.5x, labels zone "CHAUD!"/"DANGER!"), scoring final centralise (ScoringManager: fire*maggi*piment*mamie multipliers, cascade combo +200/+500 DJAKOUADJO!), etoiles per-stage (StageStarTracker: 1★=objectif, 2★=feu≥50, 3★=feu≥66+2 cascades x3), LevelScoreManager (weakest link rule), DeadlockResolver (Fisher-Yates shuffle, max 3). ScorePopupUI + ComboDisplayUI, FireGaugeUI zone labels, VictoryScreenUI per-stage breakdown. Sprint10ScoringSetup editor tool. 7 nouveaux fichiers + 7 modifies + ~30 unit tests. |
| **11** | Alpha UI | TERMINE | **100%** | UI complete: HUD marche final (MarketHudUI orchestrateur, BasketUI fill animation + PLEIN indicator, CaurisDisplayUI count-up anim), HUD cuisine final (KitchenHudUI orchestrateur, FireGaugeUI flame anim, RecipeTrackerUI dish icon, ActiveBonusUI legendary section, animated score counter). MainMenuUI (title, nav buttons, steam anim, player profile). PauseMenuUI (overlay, 3-2-1 countdown WaitForSecondsRealtime, restart/quit confirmations). SettingsScreenUI (3 sliders audio, vibrations toggle, FR/EN langue, account placeholders, credits, version). GenericPopupUI (reusable 1-2 buttons, scale anim). LevelUnlockedPopupUI (celebration stars stagger). NewRecordPopupUI (score climb anim). LoadingScreenUI (Mamie sway, tips, progress bar). TransitionManagerUI (4 types: Loading, MapToLevel, MarketToKitchen fade+wipe, KitchenToResult). SafeAreaHandler (notch/nav bar). Sprint11UISetup editor tool. 12 nouveaux fichiers + 9 modifies. |
| **12** | Alpha UI | TERMINE | **100%** | Integration Mamie 5 couches complete. Couche 1: VoiceManager (7 triggers gameplay: BonCoup, Combo, FeuBaisse, PlatProduit, Echec, Inactivite + cooldown 15-20s + variation aleatoire 2-3 phrases). Couche 2: MamieHostessUI (ecrans pre/post marche et cuisine, RPG-style texte lettre par lettre, tap to skip, commentaire contextuel panier bon/moyen/faible). Couche 3: MamieBannerUI polish (ease-out-back slide-in, simultaneous fade, smooth slide-up exit). Couche 4: MamieGalleryUI + MamieGalleryEntryUI (galerie scrollable, fiches Mamie portrait/nom/ville/personnalite/specialite/bio, stats victoires/defaites, Mamie verrouillee silhouette + reveal animation). Couche 5: Micro-details (LoadingScreenUI Mamie tips, noms thematiques). SubtitleUI (on/off, 3 tailles, positioned bottom screen). SettingsScreenUI updated (subtitles toggle + size). SO_MamieData extended (voice phrases 6 triggers, hostess dialogues, gallery fields). Sprint12MamieSetup editor tool (populate + validate). 5 nouveaux fichiers + 5 modifies. |
| **13** | Alpha UI | TERMINE | **100%** | Carte Cote d'Ivoire interactive (CoteIvoireMapUI scrollable + zoomable, 4 zones, 20 MapNodeUI avec etats locked/available/completed/stars). LevelInfoPopupUI (info + jouer). CahierRecettesUI (galerie recettes scrollable, fiches detaillees). Progression 20 niveaux configures (5 plats, zones Abidjan + Interieur). Sprint13MapSetup editor tool. |
| **14** | Alpha UI | TERMINE | **100%** | Audio complet: AudioManager (Singleton, SFX pool 12 sources, ducking, priority stealing). MusicController (4 layers cuisine adaptatifs, crossfade, contextes marche/cuisine/mamie/victoire/defaite). SFXController (17 SFX gameplay mappes via events). HapticFeedbackController (12+ patterns via HapticsManager upgrade Android VibrationEffect + iOS CoreHaptics). FeedbackOrchestrator (screen shake sync). Animations polish: TileView (swap elastique, destroy pop+fade, gravity bounce). GridView (screen shake). FireGaugeUI (ember particles). SettingsScreenUI wire AudioManager + HapticsManager. Sprint14AudioSetup editor tool. 7 nouveaux fichiers + 7 modifies. **MILESTONE: Alpha jouable de bout en bout.** |
| **15** | Beta | TERMINE | **100%** | Backend complet: 7 nouvelles entites (Inventory, DailyReward, EventConfig, EventProgress, RemoteConfig, AdRewardToken, SuspiciousActivity). 6 nouveaux endpoints economie (purchase, reward-ad, credit-mamie, daily-reward, daily-reward/claim, ad-token). Module anti-triche (6 validations: score, duree, panier, coherence plats, rate limiting Redis, detection patterns). Module evenements (active, claim). Remote config (Redis cache 5min). POST /game/end-mamie. Cloud save Unity (CloudSaveManager, OfflineActionQueue, EncryptedPrefs AES-256). Sync offline-first avec resolution conflits (serveur gagne economie, max gagne etoiles). Infrastructure: Dockerfile, cloudbuild.yaml GCP Cloud Run, .env.production. 53+ unit tests backend + E2E tests + k6 load test (1000 joueurs). **MILESTONE: Backend production-ready.** |
| **16** | Beta | TERMINE | **100%** | Social features complet. Backend: 2 nouvelles entites (Friendship, LifeGift), Player updated (friend_code, lives). SocialModule (11 endpoints: friends CRUD, life gifting, leaderboards Redis sorted sets, challenges). Unity: 4 Social managers (FriendManager, LifeGiftManager, LeaderboardManager, SharingManager), SocialResponses DTOs. 4 UI scripts (FriendsScreenUI, LeaderboardScreenUI, AddFriendPopupUI, ChallengePopupUI). MainMenuUI updated (friends + leaderboard buttons + badge). GameEvents: 6 social events. WhatsApp/Facebook sharing (SharingManager avec Android native share intent). |
| **17** | Beta | TERMINE | **100%** | Monetisation complete. Backend: 3 nouvelles entites (IapReceipt, CinetPayTransaction, Player VIP fields), Transaction enum etendu (+4 types). 3 nouveaux modules (IAP: validation receipt + product catalog, CinetPay: Mobile Money Orange/MTN/Wave + webhook HMAC, VIP: daily bonus 100 cauris + weekly legendary + Redis idempotency). Unity: 7 nouveaux GameEvents monetisation. 3 Economy managers (IAPManager Unity IAP StoreListener, AdManager rewarded+interstitial 3min cooldown, VIPManager daily/weekly claims). MonetisationResponses DTOs. CloudSaveManager etendu (4 nouveaux ActionTypes sync). ShopScreenUI (4 onglets: Cauris/Power-ups/VIP/Cosmetiques). PaymentMethodPopupUI (Store + Mobile Money selection). MainMenuUI updated (shop ouvert + VIP badge). LevelFlowManager updated (interstitial ad entre victoire et resultats, skip VIP). |
| **18** | Beta | TERMINE | **100%** | 50+ niveaux, balancing, evenements saisonniers. Level Editor Unity (LevelEditorWindow 4 tabs: Design/Simulate/Balance/Export + LevelSimulator headless 100-run). Sprint18ContentSetup (35 nouveaux plats + 30 niveaux: Zone 3 Centre-Ouest lvl 16-25, Zone 4 Nord-Est lvl 26-35, Zone 5 Avance lvl 36-50). Courbe de difficulte (fireDecay 1.2->2.5, targetDishes 5->10). CoteIvoireMapUI etendue (50 nodes, 5 zones, couleurs par zone). EventManager (Singleton, fetch /events/active, track progress, claim rewards). EventBannerUI (countdown, progress bar). Backend: event admin CRUD (create/update/delete), 5 templates saisonniers (Noel, Tabaski, FeteDesMeres, Independence, PlatSemaine). Remote config seed (economy_balance + event_templates). AutoPlayBot (EditorWindow, batch test 50 niveaux, export CSV). 11 nouveaux fichiers + 9 modifies + ~20 unit tests. **MILESTONE: Beta feature-complete.** |
| **19-22** | — | NON COMMENCE | 0% | — |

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

### Fichiers existants (post Sprint 18)

```
Assets/_Project/Scripts/
├── Core/           Singleton, GameEvents, GameManager, GameState, SceneLoader, Interfaces (Sprint 1)
│                   GameManager updated: Market→Kitchen→MamieChallenge transitions (Sprint 6, 8)
│                   LevelManager (Singleton, progression + save/load), LevelProgressData (Sprint 7)
│                   GameEvents updated: MamieChallengeStarted/Ended, MoveCountChanged, MamieStarsChanged (Sprint 8)
│                   GameEvents updated: PowerUpInventoryChanged, LegendaryActivated, DailyRewardClaimed, CreditMamieClaimed (Sprint 9)
│                   GameEvents updated: AudioVolumeChanged, ScreenShake, MusicContextChanged (Sprint 14)
│                   GameEvents updated: CloudSyncStarted/Completed, ConnectionStateChanged, AccountLinkPrompt, EconomySyncRequest (Sprint 15)
│                   GameEvents updated: FriendsListChanged, FriendRequestReceived, LivesReceived, LifeSent, LeaderboardUpdated, ChallengeReceived (Sprint 16)
├── Utils/          GameConstants, ObjectPool, Extensions (Sprint 1, updated Sprint 4-5)
│                   GameConstants updated: Mamie challenge constants (Sprint 8)
│                   GameConstants updated: power-up costs, legendary settings, daily rewards (Sprint 9)
│                   GameConstants updated: audio/haptic/animation constants (Sprint 14)
│                   HapticsManager upgraded: Android VibrationEffect + iOS CoreHaptics (Sprint 14)
├── Gameplay/       TileType, Tile, GridCell, GridData, GridGenerator, TileView,
│                   TilePoolManager, GridView, SwipeInputManager, GravitySystem, GridController (Sprint 2)
│                   MatchDetector, CascadeController, SpecialTile, SpecialTileFactory,
│                   MarketGameManager, BasketManager, BudgetManager (Sprint 4)
│                   RecipeMatchDetector, FireGaugeManager, KitchenGridGenerator,
│                   DishProductionTracker, FillerEffectManager, KitchenGameManager (Sprint 5)
│                   LevelFlowManager, GameSessionService, BasketToKitchenConverter (Sprint 6)
│                   TutorialManager, TutorialStep, LivesManager (Sprint 7)
│                   MamieChallengeManager, MamieStarsManager, MamieChallengeContext (Sprint 8)
│                   IMamieConstraint, MamieConstraintFactory (Sprint 8)
│                   SansMaggiConstraint, ViteViteConstraint, AvecLesRestesConstraint (Sprint 8)
│                   PlatVIPConstraint, CommandeSpecialeConstraint, GoutParfaitConstraint (Sprint 8)
│                   TileType updated: Obstacle type + IsObstacle helper (Sprint 8)
│                   LevelFlowManager updated: Kitchen→MamieChallenge→Results flow (Sprint 8)
│                   IPowerUp, PowerUpContext, PowerUpFactory (Sprint 9)
│                   PoussePousseEffect, AllumeFeuEffect, MelangeurEffect, OeilDeMamieEffect, PanierDAvanceEffect (Sprint 9)
│                   ILegendaryEffect, LegendaryEffectFactory (Sprint 9)
│                   AdjovanEffect, KankankanEffect, SelDuVillageEffect (Sprint 9)
│                   TileType updated: Adjovan=40 legendary tile (Sprint 9)
│                   DishProductionTracker updated: DishMultiplier property (Sprint 9)
│                   GameSessionService refactored: delegates to CaurisManager (Sprint 9)
│                   MarketGameManager updated: power-up integration (Sprint 9)
│                   KitchenGameManager updated: power-up + legendary integration (Sprint 9)
│                   LevelFlowManager updated: PowerUpSelection phase + CreditMamie popup (Sprint 9)
│                   VoiceManager (Sprint 12 - voice comments during gameplay, 7 triggers, cooldown)
│                   TileView updated: elastic swap, pop-destroy, bouncy gravity fall (Sprint 14)
│                   GridView updated: screen shake via ScreenShakeEvent (Sprint 14)
│                   GameSessionService updated: server session tracking, POST /game/start + /game/end (Sprint 15)
│                   LevelFlowManager updated: cloud sync on victory/defeat, account link prompt after level 5 (Sprint 15)
├── Data/           SO_ColorPalette, SO_TileSpriteConfig (Sprint 2)
│                   SO_IngredientData, SO_FillerData, SO_DishData, SO_LevelConfig,
│                   SO_PowerUpData, SO_MamieData, PlayerProgress (Sprint 3)
│                   SO_LevelConfig updated: Mamie challenge fields + MamieConstraintType enum (Sprint 8)
│                   SO_MamieData: Mamie character data (name, city, personality, dialogues) (Sprint 8)
│                   SO_MamieData updated: voice phrases, hostess dialogues, gallery fields (Sprint 12)
│                   PowerUpType, LegendaryIngredientType, PowerUpTypeHelper (Sprint 9)
│                   SO_PowerUpData (Sprint 9)
├── UI/             DebugOverlay, DebugPanel (Sprint 2)
│                   BasketUI, BudgetUI, MarketRecapUI (Sprint 4)
│                   FireGaugeUI, RecipeTrackerUI, ActiveBonusUI (Sprint 5)
│                   LevelIntroUI, VictoryScreenUI, DefeatScreenUI, LevelDebugPanel (Sprint 6)
│                   TutorialOverlayUI, LivesDisplayUI, NoLivesPopupUI (Sprint 7)
│                   MamieDialogueUI, MamieBannerUI, MoveCounterUI (Sprint 8)
│                   CaurisDisplayUI, PowerUpSelectionUI, PowerUpActivationUI (Sprint 9)
│                   DailyRewardPopupUI, CreditMamiePopupUI, InventoryUI (Sprint 9)
│                   MarketHudUI, KitchenHudUI (Sprint 11 - HUD orchestrators)
│                   MainMenuUI, PauseMenuUI, SettingsScreenUI (Sprint 11 - menus)
│                   GenericPopupUI, LevelUnlockedPopupUI, NewRecordPopupUI (Sprint 11 - popups)
│                   LoadingScreenUI, TransitionManagerUI, SafeAreaHandler (Sprint 11 - transitions/safe area)
│                   BasketUI updated: fill anim + PLEIN indicator (Sprint 11)
│                   CaurisDisplayUI updated: count-up anim + delta flash (Sprint 11)
│                   FireGaugeUI updated: flame sprite oscillation (Sprint 11)
│                   ActiveBonusUI updated: legendary bonus section (Sprint 11)
│                   MamieHostessUI (Sprint 12 - hostess transition screens)
│                   MamieGalleryUI, MamieGalleryEntryUI (Sprint 12 - Mamie gallery)
│                   SubtitleUI (Sprint 12 - subtitle system)
│                   MamieBannerUI updated: polish slide-in/out animations (Sprint 12)
│                   LoadingScreenUI updated: Mamie-attributed tips (Sprint 12)
│                   SettingsScreenUI updated: subtitles toggle + size (Sprint 12)
│                   SettingsScreenUI updated: AudioVolumeChangedEvent + HapticsManager wire (Sprint 14)
│                   FireGaugeUI updated: ember particles (Sprint 14)
│                   FriendsScreenUI (Sprint 16 - friends list, life gifting, requests tab)
│                   LeaderboardScreenUI (Sprint 16 - 3 tabs: global/friends/weekly, player rank)
│                   AddFriendPopupUI (Sprint 16 - friend code input, copy, WhatsApp share)
│                   ChallengePopupUI (Sprint 16 - challenge received/sent/result)
│                   MainMenuUI updated: friends + leaderboard buttons, pending requests badge (Sprint 16)
├── Audio/          AudioManager (Singleton, SFX pool, ducking), MusicController (4 layers, crossfade) (Sprint 14)
│                   SFXController (17 SFX mapped to events), HapticFeedbackController (12+ patterns) (Sprint 14)
│                   FeedbackOrchestrator (screen shake sync) (Sprint 14)
├── Economy/        CaurisManager, TransactionLog, InventoryManager (Sprint 9)
│                   DailyRewardManager, CreditMamieManager (Sprint 9)
│                   CaurisManager updated: server-authoritative balance, SetServerBalance(), sync hooks (Sprint 15)
│                   DailyRewardManager updated: server-side claim via NetworkManager (Sprint 15)
│                   CreditMamieManager updated: server-side claim with 24h cooldown (Sprint 15)
│                   InventoryManager updated: server-side purchase, SyncFromServer() (Sprint 15)
├── Network/        NetworkManager (Sprint 3)
│                   CloudSaveManager (Sprint 15 - sync orchestrator, connectivity check, offline queue replay)
│                   OfflineActionQueue (Sprint 15 - persistent encrypted action queue)
│                   EncryptedPrefs (Sprint 15 - AES-256 PlayerPrefs wrapper, PBKDF2 key derivation)
│                   DTOs/ServerResponses (Sprint 15 - all API response classes)
│                   DTOs/SocialResponses (Sprint 16 - friend, leaderboard, challenge response classes)
├── Auth/           AuthManager (Sprint 3)
├── Tests/          E2E_AuthTest (Sprint 3)
└── Social/         FriendManager, LifeGiftManager, LeaderboardManager, SharingManager (Sprint 16)

Assets/Editor/      SpriteImportProcessor, AddressablesGroupSetup (Sprint 2)
                    MarketPrototypeSceneSetup (Sprint 4)
                    KitchenPrototypeSceneSetup (Sprint 5)
                    LevelPlaySceneSetup, AllocoLevelSetup (Sprint 6)
                    Sprint7LevelSetup (Sprint 7)
                    Sprint8LevelSetup (Sprint 8)
                    Sprint9EconomySetup (Sprint 9)
                    Sprint10ScoringSetup (Sprint 10)
                    Sprint11UISetup (Sprint 11)
                    Sprint12MamieSetup (Sprint 12)
                    Sprint14AudioSetup (Sprint 14)
Assets/Plugins/     iOS/HapticBridge.mm (Sprint 14 - iOS CoreHaptics bridge)
Assets/Tests/       EditMode (24+ fichiers: Core 4 + Gameplay 4 + Sprint 4 1 + Sprint 5 4 + Sprint 6 2 + Sprint 7 3 + Sprint 8 2 + Sprint 9 6)
                    Sprint 5 tests: RecipeMatchDetectorTests (26), FireGaugeManagerTests (29),
                    KitchenGridGeneratorTests (13), FillerEffectManagerTests (20) = 88 unit tests
                    Sprint 6 tests: GameSessionServiceTests (12), FireGaugeDecayMultiplierTests (9) = 21 unit tests
                    Sprint 7 tests: LevelManagerTests (15), LivesManagerTests (12), TutorialManagerTests (10) = 37 unit tests
                    Sprint 8 tests: MamieChallengeConstraintTests (30), MamieStarsManagerTests (25) = 55 unit tests
                    Sprint 9 tests: CaurisManagerTests (15), TransactionLogTests (5), InventoryManagerTests (10),
                    DailyRewardManagerTests (12), CreditMamieManagerTests (8), PowerUpEffectTests (12) = ~62 unit tests
Assets/Scenes/      MarketPrototype (Sprint 4), KitchenPrototype (Sprint 5), LevelPlay (Sprint 6)
Assets/_Project/ScriptableObjects/
                    Dishes/Alloco, AttiekePoisson, Garba, PlacaliSauceGraine, Kedjenou (Sprint 7)
                    Levels/Level_01-05 (Sprint 7, via editor menu)
                    Mamies/ (Sprint 8, via editor menu: Adjoua, Affoue, Lou, Awa, Therese, Kadi)

backend/            NestJS backend (Sprint 3, expanded Sprint 15-16)
├── src/
│   ├── config/     TypeORM, Redis config (updated Sprint 16: social Redis keys)
│   ├── database/   14 entities (Sprint 16: +Friendship, LifeGift), migrations, seeds
│   ├── modules/    auth, player, game, economy, health (Sprint 3)
│   │               anticheat (Sprint 15 - 6 validations, Redis rate limiting, suspicious activity logging)
│   │               events (Sprint 15 - seasonal events CRUD, reward claiming)
│   │               remote-config (Sprint 15 - Redis-cached game config)
│   │               economy expanded: purchase, reward-ad, credit-mamie, daily-reward endpoints (Sprint 15)
│   │               game expanded: end-mamie endpoint, anticheat integration (Sprint 15)
│   │               social (Sprint 16 - 11 endpoints: friends CRUD, life gifting, leaderboards, challenges)
│   └── main.ts
├── test/           E2E tests + k6 load tests (Sprint 15)
├── Dockerfile      Multi-stage Node 20 Alpine (Sprint 15)
├── cloudbuild.yaml GCP Cloud Run deployment (Sprint 15)
├── docker-compose.yml
└── package.json    35+ API endpoints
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
| [sprint-04.md](sprint-04.md) | Sprint 4 | Prototype | Grid Engine marche | FAIT (100%) |
| [sprint-05.md](sprint-05.md) | Sprint 5 | Prototype | Grid Engine cuisine | FAIT (100%) |
| [sprint-06.md](sprint-06.md) | Sprint 6 | Prototype | Flow complet, validation core loop | FAIT (100%) |
| [sprint-07.md](sprint-07.md) | Sprint 7 | Alpha Core | Tutoriel + systeme de niveaux | FAIT (100%) |
| [sprint-08.md](sprint-08.md) | Sprint 8 | Alpha Core | Systeme Mamie boss | FAIT (100%) |
| [sprint-09.md](sprint-09.md) | Sprint 9 | Alpha Core | Economie cauris + power-ups | FAIT (100%) |
| [sprint-10.md](sprint-10.md) | Sprint 10 | Alpha Core | Jauge de feu + scoring | TERMINE |
| [sprint-11.md](sprint-11.md) | Sprint 11 | Alpha UI | UI complete | TERMINE |
| [sprint-12.md](sprint-12.md) | Sprint 12 | Alpha UI | Integration Mamie 5 couches | TERMINE |
| [sprint-13.md](sprint-13.md) | Sprint 13 | Alpha UI | Carte + progression + niveaux | TERMINE |
| [sprint-14.md](sprint-14.md) | Sprint 14 | Alpha UI | Audio + haptics + polish | TERMINE |
| [sprint-15.md](sprint-15.md) | Sprint 15 | Beta | Backend complet + securite | TERMINE |
| [sprint-16.md](sprint-16.md) | Sprint 16 | Beta | Social features | TERMINE |
| [sprint-17.md](sprint-17.md) | Sprint 17 | Beta | Monetisation | A FAIRE |
| [sprint-18.md](sprint-18.md) | Sprint 18 | Beta | Contenu + balancing | A FAIRE |
| [sprint-19.md](sprint-19.md) | Sprint 19 | Pre-launch | Performance + QA | A FAIRE |
| [sprint-20.md](sprint-20.md) | Sprint 20 | Pre-launch | Analytics + stores | A FAIRE |
| [sprint-21.md](sprint-21.md) | Sprint 21 | Soft Launch | Deploiement + monitoring | A FAIRE |
| [sprint-22.md](sprint-22.md) | Sprint 22 | Soft Launch | Iterations + global prep | A FAIRE |

---

*Plan de realisation - Mamie Cuisine - Genere le 2026-02-11 - Mis a jour le 2026-02-16 (post Sprint 16)*
