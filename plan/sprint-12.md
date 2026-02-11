# Sprint 12 - Integration Mamie 5 Couches

**Phase :** Alpha - Contenu & UI
**Duree :** 2 semaines (Semaines 23-24)
**Agents leads :** Developpeur UI/UX, Ingenieur Audio

---

## Objectifs

- Implementer la strategie Mamie 5 couches complete
- Couche 1 : Voix invisible (commentaires audio pendant le gameplay)
- Couche 2 : Hotesse entre les niveaux (apparitions plein ecran)
- Couche 3 : Boss level (bandeau, deja fait sprint 8, polish)
- Couche 4 : Carte et galerie de Mamies
- Couche 5 : Micro-details omni-presents

---

## Taches detaillees

### 12.1 Couche 1 - Voix invisible (Ingenieur Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.1.1 | Creer `VoiceManager` | Joue des clips audio Mamie a des moments cles |
| 12.1.2 | Trigger "Bon coup" | Apres un match recette : "Ca c'est bien !", "Ah, tu commences a comprendre !" |
| 12.1.3 | Trigger "Combo x3+" | "Djakouadjo ! Tu geres oh !" |
| 12.1.4 | Trigger "Feu qui baisse" | "Attention ! Le feu va mourir !", "Souffle dessus !" |
| 12.1.5 | Trigger "Plat produit" | "Hmm, ca sent bon !", "C'est comme ca meme !" |
| 12.1.6 | Trigger "Echec" | "C'est pas grave, recommence !", "Meme moi je rate parfois..." |
| 12.1.7 | Trigger "Inactivite 3s" | "Tu dors la ?", "Bouge un peu !" |
| 12.1.8 | Cooldown entre commentaires | Maximum 1 commentaire toutes les 15-20 secondes |
| 12.1.9 | Variation aleatoire | Chaque trigger a 2-3 phrases alternatives |
| 12.1.10 | Placeholder audio (TTS ou equipe) | Enregistrer les phrases en attendant les vrais acteurs |

### 12.2 Couche 2 - Hotesse entre niveaux (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.2.1 | Ecran pre-marche | Mamie plein ecran : "Aujourd'hui on fait du garba ! Va me chercher ca au marche" |
| 12.2.2 | Ecran pre-cuisine | Mamie inspecte le panier : "T'as pas beaucoup de poisson mais on va se debrouiller" |
| 12.2.3 | Commentaire contextuel panier | Mamie reagit au contenu reel du panier (bon/moyen/faible) |
| 12.2.4 | Ecran post-cuisine (1 etoile) | Mamie goute, moue : "C'est passable..." |
| 12.2.5 | Ecran post-cuisine (2 etoiles) | Mamie sourit : "Pas mal du tout !" |
| 12.2.6 | Ecran post-cuisine (3 etoiles) | Mamie danse : "Mon petit(e) est devenu(e) chef !" |
| 12.2.7 | Ecran echec | Mamie console : "Ca va aller, on recommence" |
| 12.2.8 | Animations personnage Mamie | Idle, parler, moue, sourire, danse (Spine/Lottie) |
| 12.2.9 | Texte defilant avec tap pour continuer | Dialogue style RPG (texte lettre par lettre, tap = suivant) |

### 12.3 Couche 3 - Polish Boss (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.3.1 | Refonte bandeau Mamie | Visage Mamie + bulle contrainte, design final |
| 12.3.2 | Animation apparition bandeau | Slide down + fade in, 3s d'affichage, slide up |
| 12.3.3 | Filtre couleur tension | Saturation legerement augmentee pendant le defi |

### 12.4 Couche 4 - Galerie de Mamies (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.4.1 | Ecran galerie de personnages | Liste scrollable de toutes les Mamies |
| 12.4.2 | Fiche Mamie | Portrait, nom, ville, personnalite, specialite culinaire |
| 12.4.3 | Statistiques boss | Nombre de victoires/defaites contre cette Mamie |
| 12.4.4 | Mamie verrouillee | Silhouette sombre avec "?" pour les non debloquees |
| 12.4.5 | Animation deblocage | Effet reveal quand on bat la Mamie pour la premiere fois |
| 12.4.6 | Acces depuis la carte | Tap sur l'icone Mamie d'une ville = ouvre sa fiche |

### 12.5 Couche 5 - Micro-details (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.5.1 | Icone app : silhouette Mamie avec marmite | Icone visible dans le design |
| 12.5.2 | Ecran de chargement : Mamie goute | Illustration + barre de chargement |
| 12.5.3 | Noms thematiques | Vies = "Energie de cuisine", Credit = "Credit Mamie" |
| 12.5.4 | Messages de notification Mamie | Templates : "Mamie Adjoua te demande : tu reviens cuisiner ?" |
| 12.5.5 | Tips de chargement | Phrases Mamie aleatoires pendant les chargements |

### 12.6 Sous-titres (Developpeur UI/UX + Audio)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 12.6.1 | Systeme de sous-titres | Toutes les voix Mamie ont des sous-titres affichables |
| 12.6.2 | Option sous-titres dans parametres | On/Off, taille ajustable |
| 12.6.3 | Position des sous-titres | En bas de l'ecran, ne gene pas le gameplay |

---

## Dependances

- Sprint 8 : Systeme Mamie, dialogues, bandeau
- Sprint 11 : UI complete, transitions, popups

## Risques

| Risque | Mitigation |
|--------|-----------|
| Voix Mamie trop frequentes = agacant | Cooldown strict 15-20s, test utilisateur |
| Animations Spine/Lottie lourdes | Optimiser le rigging, tester sur budget phone |
| Trop d'ecrans transition = casse le rythme | Chaque ecran Mamie skippable par tap |

## Livrables fin de sprint

- [ ] Voix invisible : 7 triggers avec 2-3 variantes chacun
- [ ] Hotesse : 7 ecrans de transition Mamie (pre/post marche et cuisine)
- [ ] Animations Mamie : idle, parler, moue, sourire, danse
- [ ] Galerie de personnages : 6 Mamies avec fiches
- [ ] Micro-details : ecran chargement, icone, noms thematiques
- [ ] Sous-titres pour toutes les voix

## Definition of Done

Mamie est presente a chaque moment du jeu : on l'entend commenter pendant le gameplay, on la voit entre les niveaux, elle a sa galerie. Le tout sans jamais gener le gameplay. Les sous-titres fonctionnent.
