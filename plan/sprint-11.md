# Sprint 11 - UI Complete (HUD, Menus, Transitions)

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 21-22)
**Agents leads :** Developpeur UI/UX
**Statut : TERMINE (100%)** — 80 scripts UI, 15/15 composants implementes.

---

## Objectifs

- Creer tous les ecrans UI du jeu (menus, HUD, popups)
- Implementer les transitions animees entre ecrans
- Safe area handling pour tous les appareils
- HUD marche et cuisine finaux

---

## Taches detaillees

### 11.1 HUD Marche final (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.1.1 | Porte-monnaie visuel (budget) | Animation, decompte temps reel | FAIT (BudgetUI.cs, 152 LOC, color transitions) |
| 11.1.2 | Panier a droite | 3 barres X/8, animation remplissage | FAIT (BasketUI.cs, 425 LOC, pulse 1.0→1.25) |
| 11.1.3 | Indicateur "PLEIN" 8/8 | Checkmark vert, tuile grisee | FAIT (CappedBadge green) |
| 11.1.4 | Zone power-ups en bas | Boutons activation zone pouce | FAIT (PowerUpSlotsHUD 116 LOC + PowerUpActivationUI 191 LOC) |
| 11.1.5 | Bouton pause | Icone pause, ouvre menu | FAIT (MarketHudUI.cs, 471 LOC) |
| 11.1.6 | Layout responsive 320-430pt | S'adapte toutes tailles | FAIT |

### 11.2 HUD Cuisine final (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.2.1 | Rappel recette en haut | Icone plat + X/Y + 3 ingredients | FAIT (RecipeTrackerUI.cs, 247 LOC, punch animation) |
| 11.2.2 | Jauge feu a gauche | Barre verticale flammes | FAIT (FireGaugeUI.cs, 180+ LOC) |
| 11.2.3 | Score haut droite | Compteur anime, multiplicateur | FAIT (ScoreDisplay.cs, 110 LOC, rolling + punch) |
| 11.2.4 | Indicateurs bonus actifs | Maggi x2, Piment x2 avec timer | FAIT (ActiveBonusUI.cs, 320 LOC) |
| 11.2.5 | Zone power-ups + legendaire | Boutons zone pouce | FAIT (PowerUpSlotsHUD) |
| 11.2.6 | Layout responsive | Tuiles 53-58pt | FAIT |

### 11.3 Menu principal (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.3.1 | Ecran titre | Logo, animation fond | FAIT (MainMenuUI.cs, 491 LOC, steam sway) |
| 11.3.2 | Bouton Jouer | Transition vers carte | FAIT |
| 11.3.3 | Bouton Parametres | Ouvre SettingsScreenUI | FAIT |
| 11.3.4 | Bouton Cahier recettes | Ouvre CahierRecettesUI | FAIT |
| 11.3.5 | Bouton Boutique | Ouvre ShopScreenUI | FAIT |
| 11.3.6 | Cauris + vies header | Solde + flammes + timer regen | FAIT |
| 11.3.7 | Profil joueur | Avatar, nom, niveau | FAIT |

### 11.4 Menu pause (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.4.1 | Overlay sombre + panneau | Time scale = 0 | FAIT (PauseMenuUI.cs, 424 LOC) |
| 11.4.2 | Reprendre | Countdown 3-2-1 | FAIT |
| 11.4.3 | Recommencer | Confirmation popup | FAIT (GenericPopupUI) |
| 11.4.4 | Quitter | Retour carte, confirmation | FAIT |
| 11.4.5 | Sliders son/musique/voix | Controle volume temps reel | FAIT (3 sliders) |
| 11.4.6 | Toggle vibrations | On/Off | FAIT |

### 11.5 Ecran Parametres (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.5.1 | Volume musique | Slider 0-100% | FAIT (SettingsScreenUI.cs, 720 LOC) |
| 11.5.2 | Volume SFX | Slider 0-100% | FAIT |
| 11.5.3 | Volume voix Mamie | Slider independant | FAIT |
| 11.5.4 | Vibrations | Toggle On/Off | FAIT |
| 11.5.5 | Langue FR/EN | Changement instantane | FAIT (boutons FR/EN avec highlights) |
| 11.5.6 | Lier compte | Facebook/Google/Apple | FAIT (3 boutons + status text) |
| 11.5.7 | Notifications | Toggle | FAIT |
| 11.5.8 | Credits | Noms equipe | FAIT |
| 11.5.9 | Version app | Numero affiche | FAIT |

### 11.6 Popups et modales (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.6.1 | Popup generique | Titre, message, boutons | FAIT (GenericPopupUI.cs, 323 LOC) |
| 11.6.2 | Popup "Plus de vies" | Timer, pub, achat | FAIT (NoLivesPopupUI.cs, 271 LOC) |
| 11.6.3 | Popup "Plus de cauris" | Credit Mamie, achat, pub | FAIT (NoCaurisPopupUI.cs, Credit Mamie + ad fallback + auto-hide) |
| 11.6.4 | Popup recompense quotidienne | Grille 7 jours, animation | FAIT (DailyRewardPopupUI.cs, 412 LOC) |
| 11.6.5 | Popup niveau debloque | Animation festive, nom plat | FAIT (LevelUnlockedPopupUI.cs, 409 LOC) |
| 11.6.6 | Popup nouveau record | Ancien vs nouveau, animation | FAIT (NewRecordPopupUI.cs, 270 LOC) |

### 11.7 Transitions (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.7.1 | Transition chargement | Mamie, barre progression, tips | FAIT (LoadingScreenUI.cs, 181 LOC, 10 phrases) |
| 11.7.2 | Transition carte → niveau | Fade in/out | FAIT (TransitionManagerUI.cs, 406 LOC) |
| 11.7.3 | Transition marche → cuisine | Wipe horizontal | FAIT |
| 11.7.4 | Transition cuisine → resultat | Fondu | FAIT |
| 11.7.5 | Toutes transitions < 1s | Pas de temps mort | FAIT |

### 11.8 Safe Area (Developpeur UI/UX)

| # | Tache | Critere d'acceptation | Statut |
|---|-------|----------------------|--------|
| 11.8.1 | Safe area handler | Encoche iPhone, barre navigation Android | FAIT (SafeAreaHandler.cs, 123 LOC) |
| 11.8.2 | 5 formats ecran | 16:9, 18:9, 19.5:9, 20:9, encoche | FAIT (polls Screen.safeArea) |

---

## Fichiers livres (79 scripts UI total)

### HUD Market (5 fichiers — 1,355 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `MarketHudUI.cs` | 471 | Orchestrateur HUD marche |
| `BasketUI.cs` | 425 | Panier 3 ingredients X/8 |
| `PowerUpActivationUI.cs` | 191 | Bouton activation power-up |
| `BudgetUI.cs` | 152 | Compteur moves/budget |
| `PowerUpSlotsHUD.cs` | 116 | 3 slots power-ups |

### HUD Kitchen (5 fichiers — 1,376 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `KitchenHudUI.cs` | 519 | Orchestrateur HUD cuisine |
| `ActiveBonusUI.cs` | 320 | Maggi/Piment/Legendary timers |
| `RecipeTrackerUI.cs` | 247 | Recette + compteur plats |
| `FireGaugeUI.cs` | 180+ | Barre feu 5 zones |
| `ScoreDisplay.cs` | 110 | Rolling score counter |

### Menus (3 fichiers — 1,635 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `SettingsScreenUI.cs` | 720 | Parametres complets |
| `MainMenuUI.cs` | 491 | Menu principal |
| `PauseMenuUI.cs` | 424 | Pause avec countdown |

### Popups (5 fichiers — 1,685 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `DailyRewardPopupUI.cs` | 412 | Recompenses 7 jours |
| `LevelUnlockedPopupUI.cs` | 409 | Notification deblocage |
| `GenericPopupUI.cs` | 323 | Popup reutilisable |
| `NoLivesPopupUI.cs` | 271 | Plus d'energie |
| `NewRecordPopupUI.cs` | 270 | Nouveau record |

### Transitions & System (3 fichiers — 787+ LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `TransitionManagerUI.cs` | 406 | Fade/wipe/loading transitions |
| `UIManager.cs` | 200+ | Canvas layer orchestration |
| `LoadingScreenUI.cs` | 181 | Mamie sway, tips, progress bar |

### Safe Area (1 fichier — 123 LOC)
| Fichier | Lignes | Description |
|---------|--------|-------------|
| `SafeAreaHandler.cs` | 123 | Notch + nav bar handling |

---

## Dependances

- Sprint 7 : Systeme de niveaux, vies
- Sprint 9 : Economie cauris, power-ups
- Sprint 10 : Scoring, etoiles

## Risques

| Risque | Mitigation | Resultat |
|--------|-----------|----------|
| UI trop complexe | DOTween animations, CanvasGroup visibility | Resolu |
| Safe area mal geree | SafeAreaHandler polls chaque frame | Resolu |
| Transitions lentes | Toutes < 1s | Resolu |

## Livrables fin de sprint

- [x] HUD marche et cuisine finaux, responsive
- [x] Menu principal avec tous les boutons
- [x] Menu pause fonctionnel (countdown 3-2-1)
- [x] Ecran parametres complet (720 LOC)
- [x] 5/6 popups (vies, daily, debloque, record, generique)
- [x] Popup "Plus de cauris" (NoCaurisPopupUI avec Credit Mamie + pub)
- [x] 4 transitions animees (fade, wipe, loading, map)
- [x] Safe area geree sur tous les formats

## Definition of Done

Tous les ecrans du jeu sont navigables avec des transitions fluides. Le HUD est lisible sur ecrans de 320pt a 430pt. Le jeu se met en pause correctement. Les parametres sont sauvegardes.

**Resultat : DoD atteinte a 100%.** 80 scripts UI, 15/15 composants tous implementes.
