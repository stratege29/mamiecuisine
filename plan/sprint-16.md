# Sprint 16 - Social Features (Amis, Vies, Classements)

**Phase :** Beta
**Duree :** 2 semaines (Semaines 31-32)
**Agents leads :** Developpeur Backend, Developpeur UI/UX

---

## Objectifs

- Systeme d'amis (ajout, liste, statut)
- Envoi et reception de vies entre amis
- Classements (amis + global + hebdomadaire)
- Partage WhatsApp (critique pour le marche cible)
- Defis entre amis

---

## Taches detaillees

### 16.1 Systeme d'amis (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.1.1 | GET /social/friends | Liste des amis avec statut (en ligne, derniere connexion) |
| 16.1.2 | POST /social/add-friend | Ajout par code ami, recherche par nom, import Facebook |
| 16.1.3 | POST /social/accept-friend | Accepter une demande d'ami |
| 16.1.4 | DELETE /social/remove-friend | Retirer un ami |
| 16.1.5 | Import amis Facebook | SDK Facebook, match avec joueurs existants |
| 16.1.6 | Code ami unique | Chaque joueur a un code partageable (6 caracteres) |
| 16.1.7 | Deep link invitation | Lien qui ouvre l'app et pre-remplit l'ajout d'ami |

### 16.2 Envoi de vies (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.2.1 | POST /social/send-life | Envoyer 1 vie a un ami (max 1 par ami par jour) |
| 16.2.2 | GET /social/pending-lives | Liste des vies recues non reclamees |
| 16.2.3 | POST /social/claim-life | Reclamer une vie (max 5 vies) |
| 16.2.4 | Notification push a la reception | FCM : "Ton ami X t'a envoye une vie" |
| 16.2.5 | Bouton "Envoyer a tous" | Envoyer 1 vie a chaque ami en 1 tap |

### 16.3 Classements (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.3.1 | GET /social/leaderboard?type=global | Top 100 joueurs par score total |
| 16.3.2 | GET /social/leaderboard?type=friends | Classement entre amis |
| 16.3.3 | GET /social/leaderboard?type=weekly | Reset chaque lundi, top 100 |
| 16.3.4 | Redis Sorted Sets pour les leaderboards | O(log N) pour insert et query |
| 16.3.5 | Position du joueur | "Tu es 34eme sur 1,245 joueurs" |
| 16.3.6 | Notification quand depasse | "Ton ami X t'a depasse au classement !" |

### 16.4 UI Social (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.4.1 | Ecran amis | Liste scrollable, avatar + nom + niveau + derniere connexion |
| 16.4.2 | Bouton envoyer vie par ami | Coeur/flamme a cote de chaque ami |
| 16.4.3 | Badge vies recues | Notification sur l'icone amis |
| 16.4.4 | Ecran classement | 3 onglets (Global, Amis, Semaine), scroll, position joueur |
| 16.4.5 | Classement sur la carte | Avatars des amis sur les niveaux qu'ils jouent |
| 16.4.6 | Popup invitation ami | Code ami + bouton partager |
| 16.4.7 | Ecran ajout ami | Recherche par code, scan, import Facebook |

### 16.5 Partage WhatsApp (Developpeur Backend + UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.5.1 | Deep link WhatsApp pour invitation | "Rejoins-moi sur Mamie Cuisine ! [lien]" |
| 16.5.2 | Partage de plat termine | Image du plat + score + lien vers le jeu |
| 16.5.3 | Preview image (Open Graph) | Image avec le plat illustre, nom, score |
| 16.5.4 | Bouton partage apres victoire | Icone WhatsApp sur l'ecran de resultat |
| 16.5.5 | Partage Facebook | Alternative pour ceux qui preferent Facebook |
| 16.5.6 | Tracking des partages | Analytics : quel plat, quelle plateforme |

### 16.6 Defis entre amis (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 16.6.1 | POST /social/challenge | Defier un ami sur un niveau specifique |
| 16.6.2 | Notification defi recu | "Mamie te defie : bats le score de X sur le Garba !" |
| 16.6.3 | Comparaison post-jeu | Ecran : ton score vs score de l'ami |
| 16.6.4 | Recompense defi gagne | +25 cauris bonus |

---

## Dependances

- Sprint 15 : Backend complet, infrastructure prod
- Sprint 11 : UI menus et transitions

## Livrables fin de sprint

- [ ] Systeme d'amis complet (ajout, liste, code ami)
- [ ] Envoi/reception de vies
- [ ] 3 classements (global, amis, hebdomadaire)
- [ ] Partage WhatsApp (invitations + plats)
- [ ] Defis entre amis
- [ ] UI social complete (amis, classements)
- [ ] Avatars amis sur la carte
- [ ] Notifications push sociales

## Definition of Done

Le joueur peut ajouter des amis (code/Facebook), leur envoyer des vies, se comparer dans les classements, partager ses plats sur WhatsApp, et defier ses amis sur des niveaux. Le social est le moteur de retention.
