# Sprint 6 - Flow Complet 1 Niveau & Validation Core Loop

**Phase :** Prototype
**Duree :** 2 semaines (Semaines 11-12)
**Agents leads :** Tous les agents

---

## Objectifs

- Connecter Marche -> Cuisine en un flow jouable de bout en bout
- Integrer le backend (start-level, end-market, end-kitchen)
- Premiers playtests internes pour valider le core loop
- Milestone critique : la boucle de jeu est fun ou on pivote

---

## Taches detaillees

### 6.1 Flow de niveau complet (Architecte Systemes)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.1.1 | Implementer `LevelFlowManager` | Orchestre la sequence : intro -> marche -> recap -> cuisine -> resultat |
| 6.1.2 | Ecran d'introduction du niveau | Affiche : nom du plat, ville, 3 ingredients, bouton "Commencer" |
| 6.1.3 | Transition Marche -> Recap Panier | Animation transition, ecran panier avec avertissements |
| 6.1.4 | Transition Recap -> Cuisine | Passage des donnees panier a la generation grille cuisine |
| 6.1.5 | Ecran de resultat Victoire | Etoiles, score, cauris gagnes, bouton "Continuer" |
| 6.1.6 | Ecran de resultat Echec | Message encourageant, options : recommencer le stage / retour carte |
| 6.1.7 | Logique de recommencer un stage (pas tout le niveau) | Echec cuisine = recommencer cuisine avec le meme panier |
| 6.1.8 | Logique de recommencer le marche (repayer le budget) | Option explicite, verifie le solde cauris |

### 6.2 Integration Backend (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.2.1 | Appel POST /game/start-level au debut | Debite le budget cauris, retourne la config du niveau |
| 6.2.2 | Appel POST /game/end-market a la fin du marche | Envoie le panier, stocke en session serveur |
| 6.2.3 | Appel POST /game/end-kitchen a la fin de la cuisine | Envoie score, etoiles, resultat, serveur valide et credite cauris |
| 6.2.4 | Mode offline gracieux | Si pas de connexion, stocker localement et sync plus tard |
| 6.2.5 | Gestion des erreurs reseau | Retry automatique, popup "connexion perdue", pas de perte de progression |

### 6.3 Scoring et etoiles (Developpeur Gameplay)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.3.1 | Implementer le scoring cuisine | 100pts/plat * multiplicateur zone feu + bonus cascades + points fillers |
| 6.3.2 | Calcul des etoiles | 1 etoile (objectif atteint), 2 (feu moyen >= Bon), 3 (feu moyen >= Chaud + 2 cascades x3) |
| 6.3.3 | Attribution des cauris de recompense | 20-50 cauris selon etoiles, affichage animation |
| 6.3.4 | Bonus completion de niveau | Si les 3 stages sont termines (dont Mamie en sprint 8) : +100 cauris |

### 6.4 Premier niveau jouable : Alloco (Developpeur Gameplay + UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.4.1 | Configurer le niveau 1 (Alloco, Cocody) | Ingredients : Banane plantain (jaune), Huile (orange), Piment (rouge) |
| 6.4.2 | Budget marche : 150 cauris | Timer de 2min30 |
| 6.4.3 | Objectif cuisine : 3 plats d'Alloco | Accessible pour un debutant |
| 6.4.4 | Vitesse de feu reduite (niveau tutoriel) | fire_decay_speed = 0.5 (moitie de la vitesse normale) |
| 6.4.5 | Test du flow complet sur device | Jouable de bout en bout sur Android |

### 6.5 Tests et QA (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.5.1 | Tests d'integration : flow complet | Test auto : start -> market -> kitchen -> result |
| 6.5.2 | Tests de regression : match detection | Aucun match manque sur 1000 grilles generees aleatoirement |
| 6.5.3 | Tests de performance | FPS stable a 30+ sur Samsung Galaxy A14 |
| 6.5.4 | Tests de memoire | Pas de memory leak apres 10 niveaux consecutifs |
| 6.5.5 | Session de playtest interne | 5 personnes testent le niveau, feedback collecte |

### 6.6 Debug et outils (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 6.6.1 | Cheat panel debug | Boutons : ajouter cauris, remplir panier, skip marche, tuer feu |
| 6.6.2 | Visualisation debug grille | Afficher les types de tuiles en texte, positions match possibles |
| 6.6.3 | Logger de gameplay | Enregistre chaque action (swap, match, cascade) pour replay |

---

## Dependances

- Sprint 4 : Grid Engine marche complet
- Sprint 5 : Grid Engine cuisine complet
- Sprint 3 : Backend API (start-level, end-market, end-kitchen)

## Risques

| Risque | Mitigation |
|--------|-----------|
| Core loop pas fun | Playtest des le jour 5, ajuster parametres (budget, feu, objectif) |
| Match recette trop difficile a reperer | Augmenter le guidage visuel, tester avec des non-gamers |
| Transition marche->cuisine confuse | Ecran de recap clair avec panier visuel |

## Livrables fin de sprint

- [ ] Niveau 1 (Alloco) jouable de bout en bout : marche -> cuisine -> resultat
- [ ] Integration backend fonctionnelle (cauris debites/credites)
- [ ] Scoring et etoiles fonctionnels
- [ ] Mode offline gracieux
- [ ] Cheat panel et outils debug
- [ ] Build Android testable
- [ ] Rapport de playtest avec feedback

## Decision Gate : Validation Core Loop

**C'est le moment critique du projet.** A la fin de ce sprint, l'equipe doit repondre :

| Question | Reponse attendue |
|----------|-----------------|
| Le match recette (3 differents) est-il fun et intuitif ? | Oui, ou ajustements identifies |
| La boucle marche -> cuisine cree-t-elle de la tension ? | Oui, le panier impacte la cuisine |
| Le joueur comprend-il le systeme en < 2 minutes ? | Oui, avec le guidage visuel |
| La jauge de feu cree-t-elle l'urgence sans frustrer ? | Oui, parametres ajustables |
| Le joueur veut-il rejouer immediatement ? | Signal positif = GO |

**Si NON :** Identifier les problemes et iterer pendant 1 sprint supplementaire avant d'avancer en Alpha.

## Definition of Done

Un non-joueur peut prendre le telephone, jouer le niveau Alloco (marche + cuisine), comprendre les mecaniques, et donner un feedback constructif. L'equipe est confiante que le core loop est fun.
