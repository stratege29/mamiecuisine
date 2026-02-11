# Sprint 20 - Analytics, A/B Testing & Preparation Stores

**Phase :** Pre-lancement
**Duree :** 2 semaines (Semaines 39-40)
**Agents leads :** Developpeur Backend, QA & Outillage

---

## Objectifs

- Instrumenter les analytics complets (Firebase + GameAnalytics)
- Configurer l'A/B testing (Firebase Remote Config)
- Preparer les soumissions App Store et Google Play
- Localisation finale FR + EN
- Crashlytics et monitoring

---

## Taches detaillees

### 20.1 Analytics (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.1.1 | Firebase Analytics : tous les evenements | Selon section 8.2 specs : level_start, market_end, kitchen_end, mamie_end, level_complete |
| 20.1.2 | Evenements economie | cauris_earned, cauris_spent, credit_mamie_used, iap_initiated, iap_completed, ad_watched |
| 20.1.3 | Evenements social | friend_added, life_sent, dish_shared, challenge_created |
| 20.1.4 | GameAnalytics integration | Progression events, economy events, heatmaps |
| 20.1.5 | BigQuery export | Firebase -> BigQuery pour analyses profondes |
| 20.1.6 | Dashboard Grafana/Metabase | KPIs en temps reel : DAU, retention, ARPDAU, conversion |
| 20.1.7 | Funnels d'onboarding | Tuto step 1 -> step 2 -> ... -> premier niveau -> premier achat |
| 20.1.8 | Tracking retention J1/J7/J30 | Cohorts Firebase, rapport automatique |

### 20.2 A/B Testing (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.2.1 | Firebase Remote Config setup | Tous les parametres de balancing dans Remote Config |
| 20.2.2 | Parametres testables | Budget marche, vitesse feu, objectif plats, prix power-ups, frequence pubs |
| 20.2.3 | Premier test A/B pre-soft launch | Budget marche Z1 : 150c vs 180c vs 200c |
| 20.2.4 | Variantes de tutoriel | Version courte (2 steps) vs longue (5 steps) |
| 20.2.5 | Integration client | Le client fetch Remote Config au boot, applique les valeurs |
| 20.2.6 | Force update via Remote Config | Si version trop ancienne, forcer la mise a jour |

### 20.3 Crashlytics et monitoring (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.3.1 | Firebase Crashlytics actif | Toutes les exceptions attrapees et reportees |
| 20.3.2 | Breadcrumbs de navigation | Log ecran actuel, niveau, stage lors du crash |
| 20.3.3 | Custom keys | Device, OS, niveau_courant, cauris_balance |
| 20.3.4 | Alerting crash rate | Alerte email/Slack si crash rate > 1% |
| 20.3.5 | Logs desactives en prod | Sauf Crashlytics, aucun log en production |
| 20.3.6 | Symboles de debug uploades | dSYM (iOS) et mapping (Android) pour Crashlytics |

### 20.4 Localisation (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.4.1 | Extraction de toutes les strings | Toutes les strings du jeu dans des fichiers de localisation |
| 20.4.2 | Traduction EN complete | Tous les textes traduits en anglais |
| 20.4.3 | Dialogues Mamie en FR ivoirien | Revus par un locuteur natif |
| 20.4.4 | Dialogues Mamie traduits EN | Adaptes (pas traduits mot a mot) |
| 20.4.5 | Test localisation EN | Jouer le jeu entier en anglais sans string FR |
| 20.4.6 | Gestion des textes longs | Aucun debordement de texte en EN ou FR |

### 20.5 Preparation stores (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.5.1 | App Store Connect : fiche produit | Titre, description FR+EN, mots-cles, categorie |
| 20.5.2 | Google Play Console : fiche produit | Titre, description FR+EN, categorie |
| 20.5.3 | Screenshots (6 par plateforme) | iPhone 6.7", iPhone 6.1", iPad, Android phone, Android tablet |
| 20.5.4 | Video trailer (30s) | Gameplay capture sur device, montage dynamique |
| 20.5.5 | Icone app finale | Mamie avec marmite, respecte guidelines Apple/Google |
| 20.5.6 | Feature graphic (Google Play) | Banniere 1024x500 |
| 20.5.7 | Rating : contenu adapte tous ages | PEGI 3 / Everyone |
| 20.5.8 | Privacy policy | Page web avec politique de confidentialite |
| 20.5.9 | Build de soumission (release candidate) | Build signe, ProGuard, IL2CPP, pas de debug |
| 20.5.10 | Soumettre en internal testing | Google Play Internal + TestFlight pour review Apple |

### 20.6 Notifications push (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 20.6.1 | FCM configure iOS + Android | Tokens enregistres, push recues |
| 20.6.2 | "Tes vies sont rechargees !" | Trigger : 5 vies pleines, 2h30 apres perte |
| 20.6.3 | "Mamie te demande de revenir" | Trigger : inactivite 24h |
| 20.6.4 | "Ton ami t'a envoye une vie" | Trigger : envoi de vie |
| 20.6.5 | "Nouveau plat de la semaine !" | Trigger : lundi 10h |
| 20.6.6 | "Ton classement est menace" | Trigger : ami depasse le score |
| 20.6.7 | Respect des preferences joueur | Pas de push si desactive dans parametres |

---

## Dependances

- Sprint 19 : Performance validee, zero bugs P0/P1
- Sprint 17 : IAP configures dans les stores

## Livrables fin de sprint

- [ ] Analytics complets (Firebase + GameAnalytics + BigQuery)
- [ ] Dashboard KPIs temps reel
- [ ] A/B testing pret (Remote Config)
- [ ] Crashlytics actif avec alerting
- [ ] Localisation FR + EN complete
- [ ] Fiches stores Apple + Google preparees
- [ ] Screenshots + video trailer
- [ ] Build release candidate soumise en internal testing
- [ ] 6 types de notifications push

## Definition of Done

Le jeu est pret a etre soumis aux stores. Les analytics trackent tout, l'A/B testing est configure, les crashs sont detectes. Les fiches stores sont remplies et la release candidate est en test interne.
