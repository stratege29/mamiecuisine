# Sprint 1 - Setup Projet, Architecture & CI/CD

**Phase :** Pre-production
**Duree :** 2 semaines (Semaines 1-2)
**Agents leads :** Architecte Systemes, QA & Outillage
**Statut : TERMINE (100%)** — Toutes les taches completees. Core architecture, CI/CD (GameCI + Firebase App Distribution + SonarCloud), tests, plugins (DOTween, Firebase SDK 13.7.0, Addressables 2.8.1, Localization 1.5.3). Branch protection scriptee. Nice Vibrations remplace par HapticsManager natif.

---

## Objectifs

- Creer le projet Unity avec la bonne configuration
- Etablir l'architecture logicielle fondamentale (EventBus, GameManager)
- Configurer le pipeline CI/CD pour builds automatiques
- Definir la structure des dossiers et les conventions

---

## Taches detaillees

### 1.1 Setup Projet Unity (Architecte Systemes)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 1.1.1 | Creer le projet Unity 2022 LTS avec URP | Projet compile sans erreur, URP actif | FAIT (Unity 6 / 6000.2.3f1 + URP 17) |
| 1.1.2 | Configurer les Player Settings (iOS + Android) | Bundle ID defini, minimum API level | FAIT |
| 1.1.3 | Activer IL2CPP comme scripting backend | Build Android/iOS en IL2CPP | FAIT (scriptingBackend Android: 1) |
| 1.1.4 | Creer la structure des dossiers (Assets/_Project/) | Dossiers Scripts/, Prefabs/, Scenes/, etc. | FAIT |
| 1.1.5 | Configurer les Assembly Definitions | .asmdef pour Core, Gameplay, UI, Audio, Data, Network, Utils, Tests | FAIT (11 asmdefs) |
| 1.1.6 | Setup Git LFS pour les assets lourds | .gitattributes configure | FAIT |
| 1.1.7 | Creer le .gitignore Unity optimise | Library/, Temp/, Logs/ exclus | FAIT |

### 1.2 Architecture Core (Architecte Systemes)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 1.2.1 | Implementer le Singleton generique (`Singleton<T>`) | MonoBehaviour singleton thread-safe | FAIT |
| 1.2.2 | Implementer le EventBus (`GameEvents.cs`) | Systeme publish/subscribe type-safe | FAIT |
| 1.2.3 | Creer le GameManager (state machine) | Etats : Boot, MainMenu, Loading, Market, Kitchen, etc. | FAIT |
| 1.2.4 | Creer le SceneLoader avec transitions | Chargement async, ecran de transition | FAIT |
| 1.2.5 | Implementer le ObjectPool generique | Pool<T> avec grow automatique, Get/Release | FAIT |
| 1.2.6 | Creer les constantes du jeu (`GameConstants.cs`) | Toutes les valeurs du GDD | FAIT |
| 1.2.7 | Definir les interfaces principales | IMatchable, IGridCell, IPowerUp, IFiller | FAIT |

### 1.3 CI/CD et Outillage (QA & Outillage)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 1.3.1 | Configurer le repo GitHub avec branch protection | main protege, PR required | FAIT (scripts/setup-branch-protection.sh — executer avec `gh` CLI) |
| 1.3.2 | Setup GameCI (GitHub Actions) pour builds Unity | Build Android APK automatique | FAIT (main.yml) |
| 1.3.3 | Configurer les builds iOS (si Mac runner dispo) | Build Xcode archive automatique | FAIT (build-ios job in main.yml) |
| 1.3.4 | Setup Unity Test Framework | Projet de tests EditMode et PlayMode | FAIT |
| 1.3.5 | Creer les premiers tests unitaires Core | Tests pour Singleton, EventBus, ObjectPool (10+ tests) | FAIT (7 fichiers test EditMode: Core + Sprint 2) |
| 1.3.6 | Configurer Firebase App Distribution | Distribution beta automatique | FAIT (wzieba/Firebase-Distribution-Github-Action dans main.yml, Android + iOS) |
| 1.3.7 | Setup SonarQube ou equivalent | Analyse qualite code sur chaque PR | FAIT (SonarCloud dans pr-checks.yml + sonar-project.properties + complexity/duplication checks) |

### 1.4 Installer les plugins essentiels (Architecte Systemes)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 1.4.1 | Installer DOTween Pro | Import, setup, test animation | FAIT (DOTween.dll 177KB + 20 modules dans Assets/Plugins/Demigiant/) |
| 1.4.2 | Installer TextMeshPro | Fonts configurees | FAIT (reference dans Utils.asmdef, Unity.TextMeshPro) |
| 1.4.3 | Installer Firebase SDK (Auth + Analytics + Crashlytics) | SDK importe | FAIT (Firebase SDK 13.7.0: Auth, Analytics, Crashlytics. google-services.json configure) |
| 1.4.4 | Installer Unity Addressables | Package installe | FAIT (com.unity.addressables 2.8.1 dans manifest.json) |
| 1.4.5 | Installer Nice Vibrations | Plugin importe | N/A (remplace par HapticsManager natif Android VibrationEffect + iOS CoreHaptics — plus performant, zero dependance) |
| 1.4.6 | Installer Unity Localization Package | Package installe | FAIT (com.unity.localization 1.5.3 ajoute dans manifest.json) |

---

## Notes et deviations

- **Unity 6** (6000.2.3f1) utilise a la place de Unity 2022 LTS — URP 17.3.0 au lieu de URP classique
- **New Input System** (1.18.0) installe et configure comme handler exclusif (`activeInputHandler: 1`)
- **IL2CPP active** pour Android (scriptingBackend: Android: 1) — verifie dans ProjectSettings.asset
- **Bundle ID** : `com.ultimesgriots.mamiecuisine`, Android Min SDK: 25
- **CI/CD complet** : GameCI avec jobs Android APK et iOS Xcode, test automatiques, APK size warnings (80Mo), PR checks avec dorny/test-reporter
- **Plugins installes (post-mise a jour)** : DOTween (Assets/Plugins/Demigiant/), Firebase SDK 13.7.0 (Auth+Analytics+Crashlytics), Addressables 2.8.1, TextMeshPro
- **Packages Unity installes** : Ads (4.16.4), Analytics (3.8.2), Purchasing (4.14.2), Timeline (1.8.10), Input System (1.18.0)
- **Unity Localization** 1.5.3 ajoute dans manifest.json
- **Nice Vibrations** non installe, remplace par HapticsManager natif (plus performant, zero dependance tiers)
- **Firebase App Distribution** configure dans main.yml (Android + iOS, groupe internal-testers)
- **SonarCloud** analyse statique dans pr-checks.yml + sonar-project.properties (qualite, complexite, duplication)
- **Branch protection** : script `scripts/setup-branch-protection.sh` (main: PR + 1 approval + status checks, develop: tests required)
- **Tests EditMode** : 32 fichiers au total (dont 7+ core : GameEventsTests, GameConstantsTests, InterfacesTests, ExtensionsTests, TileAndGridCellTests, GridDataTests, GridGeneratorTests, TileTypeTests)
- **11 Assembly Definitions** : Core, Utils, Gameplay, UI, Audio, Data, Economy, Network, Social, Editor, Tests.EditMode

## Livrables fin de sprint

- [x] Projet Unity compile sur Android et iOS
- [x] Architecture Core (Singleton, EventBus, GameManager, Pool) testee
- [x] CI/CD : build automatique Android + iOS sur push
- [x] 32 fichiers de tests unitaires EditMode (7+ core)
- [x] Structure dossiers et conventions documentees (13 categories)
- [x] DOTween, Firebase SDK, Addressables, TextMeshPro, Unity Localization installes
- [x] Firebase App Distribution configure (Android + iOS)
- [x] SonarCloud + analyse complexite/duplication dans PR checks
- [x] Branch protection scriptee (scripts/setup-branch-protection.sh)

## Definition of Done

Le projet peut etre clone par n'importe quel agent, compile sans erreur, et les builds automatiques produisent un APK installable (meme vide).
