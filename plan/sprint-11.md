# Sprint 11 - UI Complete (HUD, Menus, Transitions)

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 21-22)
**Agents leads :** Developpeur UI/UX

---

## Objectifs

- Creer tous les ecrans UI du jeu (menus, HUD, popups)
- Implementer les transitions animees entre ecrans
- Safe area handling pour tous les appareils
- HUD marche et cuisine finaux

---

## Taches detaillees

### 11.1 HUD Marche final (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.1.1 | Porte-monnaie visuel (budget) | Animation pieces qui tombent, decompte en temps reel |
| 11.1.2 | Panier a droite de la grille | 3 barres d'ingredients avec icones, X/8, animation remplissage |
| 11.1.3 | Indicateur "PLEIN" quand 8/8 | Checkmark vert, tuile grisee sur la grille |
| 11.1.4 | Zone power-ups en bas | Boutons d'activation dans la zone pouce |
| 11.1.5 | Bouton pause (coin haut droit) | Icone pause, ouvre le menu pause |
| 11.1.6 | Layout responsive 320pt-430pt | S'adapte a toutes les tailles d'ecran cibles |

### 11.2 HUD Cuisine final (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.2.1 | Rappel recette en haut | Icone plat + "3/5 plats" + icones des 3 ingredients |
| 11.2.2 | Jauge de feu a gauche | Barre verticale avec flammes animees |
| 11.2.3 | Score en haut a droite | Compteur anime, multiplicateur visible |
| 11.2.4 | Indicateurs bonus actifs | Icone Maggi x2, Piment x2 avec timer |
| 11.2.5 | Zone power-ups + legendaire en bas | Boutons dans la zone pouce |
| 11.2.6 | Layout responsive | Tuiles 53-58pt, adapte a toutes les tailles |

### 11.3 Menu principal (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.3.1 | Ecran titre | Logo Mamie Cuisine, animation de fond (vapeur, marmite) |
| 11.3.2 | Bouton "Jouer" (acces carte) | Animation press, transition vers la carte |
| 11.3.3 | Bouton "Parametres" | Ouvre l'ecran parametres |
| 11.3.4 | Bouton "Cahier de recettes" | Ouvre le cahier (placeholder sprint 13) |
| 11.3.5 | Bouton "Boutique" | Ouvre la boutique (placeholder sprint 17) |
| 11.3.6 | Affichage cauris + vies en header | Solde cauris, flammes de vie avec timer regen |
| 11.3.7 | Profil joueur (coin) | Avatar, nom, niveau courant |

### 11.4 Menu pause (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.4.1 | Overlay sombre + panneau central | Le jeu est en pause (time scale = 0) |
| 11.4.2 | Bouton "Reprendre" | Countdown 3-2-1 avant reprise |
| 11.4.3 | Bouton "Recommencer" | Confirmer puis recharger le stage |
| 11.4.4 | Bouton "Quitter" | Retour carte, confirmation de perte de progression |
| 11.4.5 | Sliders son/musique | Controle volume en temps reel |
| 11.4.6 | Toggle vibrations | On/Off haptics |

### 11.5 Ecran Parametres (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.5.1 | Volume musique (slider) | 0-100%, sauvegarde immediate |
| 11.5.2 | Volume SFX (slider) | 0-100%, sauvegarde immediate |
| 11.5.3 | Volume voix Mamie (slider) | 0-100%, independant des SFX |
| 11.5.4 | Vibrations (toggle) | On/Off |
| 11.5.5 | Langue (FR/EN) | Changement instantane |
| 11.5.6 | Lier compte (Facebook/Google/Apple) | Boutons de liaison, status connecte |
| 11.5.7 | Notifications (toggle) | Activer/desactiver les push |
| 11.5.8 | Credits | Noms de l'equipe |
| 11.5.9 | Version de l'app | Affichage numero de version |

### 11.6 Popups et modales (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.6.1 | Popup generique (titre, message, boutons) | Reutilisable pour toutes les confirmations |
| 11.6.2 | Popup "Plus de vies" | Timer, option pub, option achat |
| 11.6.3 | Popup "Plus de cauris" | Option Credit Mamie, option achat |
| 11.6.4 | Popup "Recompense quotidienne" | Grille 7 jours, animation claim |
| 11.6.5 | Popup "Niveau debloque" | Animation festive, nom du plat et ville |
| 11.6.6 | Popup "Nouveau record" | Ancien vs nouveau score, animation |

### 11.7 Transitions (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.7.1 | Transition ecran de chargement | Mamie qui goute avec cuillere, barre de progression |
| 11.7.2 | Transition carte -> niveau | Zoom sur la ville, slide vers l'ecran intro |
| 11.7.3 | Transition marche -> cuisine | Animation wipe, changement de fond |
| 11.7.4 | Transition cuisine -> resultat | Fondu avec score qui monte |
| 11.7.5 | Toutes les transitions < 1s | Pas de temps mort frustrant |

### 11.8 Safe Area (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 11.8.1 | Safe area handler | Gestion encoche (iPhone), barre navigation (Android) |
| 11.8.2 | Tester sur 5 formats d'ecran | 16:9, 18:9, 19.5:9, 20:9, avec/sans encoche |

---

## Dependances

- Sprint 7 : Systeme de niveaux, vies
- Sprint 9 : Economie cauris, power-ups
- Sprint 10 : Scoring, etoiles

## Livrables fin de sprint

- [ ] HUD marche et cuisine finaux, responsive
- [ ] Menu principal avec tous les boutons
- [ ] Menu pause fonctionnel
- [ ] Ecran parametres complet
- [ ] 6 popups (vies, cauris, daily, debloque, record, generique)
- [ ] 4 transitions animees
- [ ] Safe area geree sur tous les formats

## Definition of Done

Tous les ecrans du jeu sont navigables avec des transitions fluides. Le HUD est lisible sur ecrans de 320pt a 430pt. Le jeu se met en pause correctement. Les parametres sont sauvegardes.
