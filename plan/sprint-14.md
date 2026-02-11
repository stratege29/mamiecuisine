# Sprint 14 - Audio Complet, Haptics & Animations Polish

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 27-28)
**Agents leads :** Ingenieur Audio, Developpeur UI/UX

---

## Objectifs

- Integrer le systeme audio complet (FMOD ou Unity Audio)
- Musique adaptative liee a la jauge de feu
- Tous les SFX de gameplay
- Haptic feedback sur toutes les actions cles
- Polish final des animations de gameplay

---

## Taches detaillees

### 14.1 Audio Manager (Ingenieur Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.1.1 | Creer `AudioManager` complet | Singleton, gestion musique + SFX + voix, volume independant |
| 14.1.2 | Pool de sources SFX | 8-12 AudioSource poolees pour SFX simultanes |
| 14.1.3 | Systeme de priorite | Voix > SFX critiques > SFX ambiance > musique |
| 14.1.4 | Ducking automatique | Musique baisse quand voix Mamie parle |
| 14.1.5 | Persistence des volumes | Sauvegarde PlayerPrefs, restauration au boot |
| 14.1.6 | Mute/unmute par categorie | Musique, SFX, Voix independants |

### 14.2 Musique adaptative (Ingenieur Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.2.1 | Musique marche | Coupe-decale leger, percussions africaines, tempo rapide |
| 14.2.2 | Musique cuisine - 4 layers | Froid: minimal, Tiede: + percussion legere, OK/Bon: + melodie, Chaud: intensite max |
| 14.2.3 | Transitions entre layers | Crossfade doux (0.5-1s) quand la zone de feu change |
| 14.2.4 | Musique Defi Mamie | Dramatique, tam-tam, tension croissante |
| 14.2.5 | Musique victoire | Fanfare festive, coupe-decale joyeux (5s) |
| 14.2.6 | Musique echec | Douce et encourageante (3s) |
| 14.2.7 | Musique menu/carte | Zouglou doux, ambiance chaleureuse |
| 14.2.8 | Integration FMOD (ou Unity Audio fallback) | Parametres lies au gameplay (jauge feu -> intensite musique) |

### 14.3 SFX (Ingenieur Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.3.1 | SFX swap (echange tuiles) | "Swoosh" leger, 0.1s |
| 14.3.2 | SFX match de 3 (filler) | "Pop" satisfaisant |
| 14.3.3 | SFX match recette (plat produit) | Gresillement + "ding" culminant |
| 14.3.4 | SFX match de 4 (Elan cree) | "Shwiiing!" |
| 14.3.5 | SFX match de 5 (Tornade creee) | Vent montant |
| 14.3.6 | SFX activation Elan | "Shwiiing!" puissant |
| 14.3.7 | SFX activation Explosion | "BOOM" sourd |
| 14.3.8 | SFX activation Tornade | Vent violent + crash |
| 14.3.9 | SFX Tornade+Tornade mega combo | Vent extreme + impact |
| 14.3.10 | SFX cascade x3 | Montee musicale |
| 14.3.11 | SFX cascade x5+ "DJAKOUADJO!" | Cri + explosion musicale |
| 14.3.12 | SFX pieces cauris | Tintement de pieces |
| 14.3.13 | SFX etoile gagnee | Eclat lumineux sonore |
| 14.3.14 | SFX feu qui baisse | Tic-tac angoissant |
| 14.3.15 | SFX feu eteint | Souffle d'extinction |
| 14.3.16 | Ambiance marche | Brouhaha, klaxons, appels marchandes (loop) |
| 14.3.17 | Ambiance cuisine | Gresillement huile, marmite, vapeur (loop) |

### 14.4 Haptic feedback (Ingenieur Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.4.1 | Configurer Nice Vibrations | iOS Core Haptics + Android VibrationEffect |
| 14.4.2 | Match de 3 filler | Vibration courte 10ms |
| 14.4.3 | Match recette (plat) | Vibration montante culminante 50ms |
| 14.4.4 | Match de 4 (Elan) | Vibration directionnelle 20ms |
| 14.4.5 | Match de 5 (Tornade) | Vibration spirale 30ms |
| 14.4.6 | Activation Elan | Vibration ligne 40ms |
| 14.4.7 | Activation Explosion | Vibration forte 60ms |
| 14.4.8 | Tornade+Tornade | Vibration longue decroissante 100ms |
| 14.4.9 | Cascade x3 | Triple vibration rapide |
| 14.4.10 | Cascade x5+ | Vibration longue puissante 150ms |
| 14.4.11 | Feu en zone Chaud | Micro-vibrations continues |
| 14.4.12 | Feu en zone Froid | Vibrations d'alerte |
| 14.4.13 | Respecter le toggle off | Aucune vibration si desactivee dans parametres |

### 14.5 Animations polish (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.5.1 | Swap elastique | Tuiles depassent legerement et rebondissent (0.20s) |
| 14.5.2 | Disparition avec particules | Pop + etincelles colorees a la destruction |
| 14.5.3 | Chute avec rebond | Tuiles rebondissent legerement a l'atterrissage (0.18s/case) |
| 14.5.4 | Production plat - moment star | Fusion doree, vapeur, icone du plat qui apparait (1.0s) |
| 14.5.5 | Activation Elan | Rayon lumineux traversant la ligne (0.30s) |
| 14.5.6 | Activation Explosion | Onde de choc circulaire (0.35s) |
| 14.5.7 | Activation Tornade | Spirale aspirante (0.50s) |
| 14.5.8 | Mega-combo | Ecran tremble, flash lumineux (0.80s) |
| 14.5.9 | Particules feu (jauge) | Flammes animees sur la jauge |
| 14.5.10 | Animations UI (boutons) | Press: scale 0.9, release: bounce 1.05 -> 1.0 |

### 14.6 Feedback triple synchronise (Tous)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 14.6.1 | Synchroniser visuel + son + haptic | Les 3 canaux se declenchent au meme frame |
| 14.6.2 | Tester les 10 evenements principaux | Chaque evenement du tableau section 11.4 du GDD est couvert |
| 14.6.3 | Profiler l'impact performance | Audio + haptic < 2ms de CPU par frame |

---

## Dependances

- Sprint 10 : Scoring, cascades, feedback visuel
- Sprint 12 : Voix Mamie (VoiceManager)

## Livrables fin de sprint

- [ ] AudioManager complet avec pool SFX
- [ ] Musique adaptative (4 layers cuisine + transitions)
- [ ] 17+ SFX de gameplay
- [ ] 2 ambiances (marche + cuisine)
- [ ] 12+ patterns haptic
- [ ] 10 animations de gameplay polies
- [ ] Feedback triple synchronise sur tous les evenements
- [ ] **MILESTONE : Alpha jouable de bout en bout**

## Definition of Done

Le jeu a du son, de la musique, des vibrations. Chaque action produit un feedback triple satisfaisant. La musique reagit a la jauge de feu. C'est le moment "wow" ou le jeu prend vie. Alpha jouable de A a Z.
