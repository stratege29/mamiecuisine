# Sprint 22 - Iterations & Preparation Lancement Global

**Phase :** Soft Launch
**Duree :** 2 semaines (Semaines 43-44)
**Agents leads :** Tous les agents

---

## Objectifs

- Analyser les donnees du soft launch et iterer
- Ajuster la difficulte, l'economie et la retention
- Corriger les problemes identifies par les joueurs reels
- Preparer le lancement mondial si les metriques sont au vert
- Decision go/no-go pour le global launch

---

## Taches detaillees

### 22.1 Analyse des donnees soft launch (Tous)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 22.1.1 | Rapport complet de retention | J1, J3, J7, J14 par cohorte |
| 22.1.2 | Analyse des funnels | Ou les joueurs abandonnent (tutoriel, niveau X, monetisation) |
| 22.1.3 | Analyse economie | Flux cauris reel vs simule, points de blocage |
| 22.1.4 | Analyse par device | Performance et retention par type de telephone |
| 22.1.5 | Analyse des niveaux | Taux de reussite par niveau, niveaux "murs" |
| 22.1.6 | Analyse monetisation | Taux conversion, ARPDAU, LTV estime |
| 22.1.7 | Analyse social | Taux d'utilisation amis, vies, classements, partage WhatsApp |
| 22.1.8 | Top 10 des feedbacks joueurs | Themes recurrents dans les avis et le groupe WhatsApp |

### 22.2 Iterations basees sur les donnees (Developpeur Gameplay + Data)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 22.2.1 | Ajuster la difficulte des niveaux problematiques | Taux reussite cible : 60-80% au premier essai |
| 22.2.2 | Ajuster la vitesse de la jauge de feu | Si retention basse : ralentir le feu |
| 22.2.3 | Ajuster l'economie cauris | Si joueurs bloques : augmenter les gains |
| 22.2.4 | Optimiser le tutoriel | Si completion < 80% : simplifier, raccourcir |
| 22.2.5 | Ajuster la frequence des pubs | Si avis negatifs pubs : reduire la frequence |
| 22.2.6 | A/B test des prix Mobile Money | Tester 500F vs 300F pour le premier pack |
| 22.2.7 | Deployer les ajustements via Remote Config | Pas de mise a jour app necessaire |

### 22.3 Fix et polish (Tous)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 22.3.1 | Fix tous les crashs detectes en prod | Crash rate < 0.5% |
| 22.3.2 | Fix les bugs reportes par les joueurs | Tous les bugs P0 et P1 |
| 22.3.3 | Ameliorer l'onboarding si necessaire | Basee sur les donnees de funnel |
| 22.3.4 | Ameliorer les performances si necessaire | Basee sur les donnees device |
| 22.3.5 | Polish visuel base sur les retours | Ajustements mineurs UI/UX |

### 22.4 Preparation lancement mondial (QA & Outillage)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 22.4.1 | Ouvrir la disponibilite a tous les pays | Google Play + App Store worldwide |
| 22.4.2 | Localisation : verifier EN | Texte anglais revu pour le marche global |
| 22.4.3 | ASO (App Store Optimization) | Keywords optimises FR + EN, titre et sous-titre optimises |
| 22.4.4 | Preparer la campagne de lancement | Budget, creatives, ciblage |
| 22.4.5 | Page de pre-inscription Google Play | Si le lancement est dans 2+ semaines |
| 22.4.6 | Press kit | Captures, logo, description, assets presse |
| 22.4.7 | Contacts presse gaming / tech africain | Liste de journalistes et influenceurs |

### 22.5 Infrastructure scaling (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 22.5.1 | Test de charge : simuler 50,000 joueurs simultanes | Latence < 300ms, pas de timeout |
| 22.5.2 | Auto-scaling verifie | Montee en charge progressive, pas de downtime |
| 22.5.3 | CDN : ajouter plus de PoP si necessaire | Verifier la latence par region |
| 22.5.4 | Database : read replicas si necessaire | Separation lecture/ecriture |
| 22.5.5 | Budget infra estime pour 100K MAU | Plan de cout documente |

### 22.6 Decision Go/No-Go

| Metrique | Seuil minimum | Resultat soft launch |
|----------|--------------|---------------------|
| Retention J1 | > 40% | _A remplir_ |
| Retention J7 | > 15% | _A remplir_ |
| ARPDAU | > $0.05 | _A remplir_ |
| CPI (Afrique) | < $1.50 | _A remplir_ |
| Crash rate | < 1% | _A remplir_ |
| Session length | > 6 minutes | _A remplir_ |
| Completion tutoriel | > 80% | _A remplir_ |

**Decision :**
- **GO** : Toutes les metriques au vert -> Lancement mondial
- **CONDITIONAL GO** : 5/7 metriques au vert -> Lancement avec iterations continues
- **NO-GO** : < 5 metriques au vert -> Sprint supplementaire d'iteration avant de relancer

---

## Dependances

- Sprint 21 : Soft launch live, metriques collectees

## Livrables fin de sprint

- [ ] Rapport d'analyse complet du soft launch
- [ ] Ajustements deployes (difficulte, economie, tutoriel)
- [ ] Crash rate < 0.5%
- [ ] Build mondiale prete
- [ ] ASO optimise FR + EN
- [ ] Press kit pret
- [ ] Decision go/no-go documentee
- [ ] Si GO : jeu publie worldwide

## Definition of Done

L'equipe a analyse les donnees, itere sur les problemes, et pris une decision data-driven sur le lancement global. Si go : le jeu est disponible mondialement. Si no-go : un plan d'iteration clair est defini.

---

## POST-LANCEMENT (au-dela du Sprint 22)

### Priorities continues

1. **Contenu** : 10 nouveaux niveaux par mois
2. **Evenements** : "Plat de la semaine" chaque semaine
3. **Social** : Guildes/clans (future feature)
4. **Saisonniers** : Noel, Tabaski, Fete des Meres, 7 Aout
5. **Expansion** : Cuisines senegalaise, camerounaise, nigeriane
6. **Monetisation** : Optimisation continue via A/B tests
7. **Performance** : Monitoring continu, support nouveaux devices

### Vision long terme

- **6 mois post-launch** : 100+ niveaux, 3 cuisines africaines, 100K MAU
- **12 mois post-launch** : 200+ niveaux, guildes, evenements PvP, 500K MAU
- **24 mois post-launch** : Expansion pan-africaine (20 pays), 1M+ MAU
