# Sprint 21 - Soft Launch CI/Senegal & Monitoring

**Phase :** Soft Launch
**Duree :** 2 semaines (Semaines 41-42)
**Agents leads :** Tous les agents

---

## Objectifs

- Lancer le jeu en soft launch en Cote d'Ivoire et au Senegal
- Monitorer les metriques cles en temps reel
- Reagir rapidement aux problemes (hotfixes)
- Collecter les premiers retours joueurs reels
- Premiers tests d'acquisition utilisateur

---

## Taches detaillees

### 21.1 Deploiement soft launch (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 21.1.1 | Publier sur Google Play (CI + Senegal uniquement) | Build disponible dans ces 2 pays |
| 21.1.2 | Publier sur App Store (CI + Senegal) | Build disponible via geo-restriction |
| 21.1.3 | Verifier le telechargement sur 3 devices | APK/IPA installe et jouable |
| 21.1.4 | Verifier CinetPay en production | Orange Money CI reel, MTN MoMo reel |
| 21.1.5 | Verifier IAP en production | Achat reel Google Play + App Store |
| 21.1.6 | Verifier les notifications push | Recues sur devices reels |
| 21.1.7 | Backend production stable | Cloud Run + Cloud SQL + Redis operationnels |

### 21.2 Acquisition utilisateurs (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 21.2.1 | Campagne Facebook Ads (CI + Senegal) | Budget : $2,000, ciblage 18-45 ans, interets cuisine/jeux |
| 21.2.2 | Campagne Google Ads (UAC) | Budget : $1,000, automatique |
| 21.2.3 | Posts organiques sur reseaux sociaux | Facebook, Instagram, TikTok |
| 21.2.4 | Partage WhatsApp (equipe + amis) | Premiere vague organique |
| 21.2.5 | Objectif : 5,000 installations en 2 semaines | Tracker CPI et sources |

### 21.3 Monitoring metriques (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|

**Dashboard en temps reel :**

| Metrique | Seuil d'alerte | Cible soft launch |
|----------|---------------|-------------------|
| Crash rate | > 2% | < 1% |
| Retention J1 | < 30% | > 40% |
| Retention J7 | < 10% | > 15% |
| Session length moyenne | < 4 min | > 8 min |
| Taux completion tutoriel | < 60% | > 80% |
| Taux completion niveau 1 | < 70% | > 85% |
| Funnel : niveau 1 -> niveau 5 | < 30% | > 50% |
| Taux de conversion IAP | - | > 2% |
| ARPDAU | < $0.02 | > $0.05 |
| CPI | > $2.00 | < $1.50 |

| 21.3.1 | Dashboard metriques live | Grafana/Metabase accessible par toute l'equipe |
| 21.3.2 | Alertes automatiques | Slack/email si un seuil est franchi |
| 21.3.3 | Rapport quotidien | Email resume des KPIs du jour |
| 21.3.4 | Rapport hebdomadaire detaille | Analyse cohortes, funnels, economie |

### 21.4 Hotfixes (Tous)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 21.4.1 | Processus hotfix defini | Bug detecte -> fix -> test -> deploy en < 4h pour P0 |
| 21.4.2 | Pipeline de release rapide | Build + deploy en 1h max |
| 21.4.3 | Rollback possible | Revenir a la version precedente en 15 min |
| 21.4.4 | Remote Config pour kill switch | Desactiver une feature buggee sans mise a jour |

### 21.5 Collecte feedback (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 21.5.1 | Formulaire feedback in-app | Apres niveau 10, popup "Comment trouves-tu le jeu ?" |
| 21.5.2 | Suivi avis stores | Repondre a chaque avis Google Play / App Store |
| 21.5.3 | Groupe WhatsApp beta testeurs | 20-30 joueurs volontaires pour feedback direct |
| 21.5.4 | Tracker les points de friction | Niveaux ou les joueurs abandonnent, features ignorees |

### 21.6 Surveillance infrastructure (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 21.6.1 | Monitoring serveur | CPU, memoire, requetes/seconde, latence |
| 21.6.2 | Scaling automatique | Cloud Run scale si > 70% CPU |
| 21.6.3 | CDN : taux de hit | > 90% des assets servis depuis le cache CDN |
| 21.6.4 | Backup BDD quotidien verifie | Restauration testee |
| 21.6.5 | Latence depuis Abidjan | < 200ms pour les API, < 1s pour les assets CDN |

---

## Dependances

- Sprint 20 : Build release candidate, fiches stores, analytics

## Risques

| Risque | Mitigation |
|--------|-----------|
| Crash rate eleve sur devices africains | Tests pre-launch sur Tecno/Infinix, hotfix rapide |
| CinetPay instable en prod | Support CinetPay en standby, fallback stores |
| Retention basse | A/B testing immediat sur tutoriel et difficulte |
| Serveur surcharge | Auto-scaling Cloud Run, monitoring |

## Livrables fin de sprint

- [ ] Jeu live en CI + Senegal (Google Play + App Store)
- [ ] 5,000+ installations
- [ ] Dashboard metriques operationnel
- [ ] Premieres metriques de retention (J1, J3, J7)
- [ ] CinetPay fonctionne en prod
- [ ] Processus hotfix rode
- [ ] Groupe beta testeurs actif

## Definition of Done

Le jeu est en ligne et jouable par de vrais joueurs en CI et au Senegal. L'equipe monitore les metriques en temps reel et peut deployer des hotfixes rapidement. Les premiers signaux de retention sont collectes.
