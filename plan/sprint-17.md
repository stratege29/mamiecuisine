# Sprint 17 - Monetisation (IAP, Publicites, CinetPay)

**Phase :** Beta
**Duree :** 2 semaines (Semaines 33-34)
**Agents leads :** Specialiste Data & Economie, Developpeur Backend

---

## Objectifs

- Integrer les achats in-app (Google Play + App Store)
- Integrer les publicites (recompensees + interstitielles)
- Integrer CinetPay pour le Mobile Money (Orange Money, MTN MoMo)
- Boutique in-game complete
- Pass Chef VIP (abonnement mensuel)

---

## Taches detaillees

### 17.1 Achats in-app (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 17.1.1 | Configurer Unity IAP | Package installe, produits crees sur Play Console et App Store Connect |
| 17.1.2 | Produit : 500 cauris | Consumable, prix $1.99 / 500 FCFA |
| 17.1.3 | Produit : 1500 cauris | Consumable, prix $4.99 / 1500 FCFA |
| 17.1.4 | Produit : 5000 cauris | Consumable, prix $9.99 / 3000 FCFA |
| 17.1.5 | Pack power-ups (3 de chaque) | Consumable, prix $2.99 / 1000 FCFA |
| 17.1.6 | Pass Chef VIP (mensuel) | Subscription, $7.99 / 3000 FCFA |
| 17.1.7 | Validation recus cote serveur | Google Play Developer API + App Store Server API v2 |
| 17.1.8 | Flow achat : client -> serveur -> store -> credit | Transaction atomique, pas de doublon |
| 17.1.9 | Gestion des achats pending | Restauration des achats non finalises |
| 17.1.10 | Restore purchases | Bouton dans parametres pour restaurer les achats |

### 17.2 Pass Chef VIP (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 17.2.1 | Verification statut VIP | Check cote serveur a chaque login |
| 17.2.2 | Avantages VIP : pas de pubs interstitielles | Flag isVIP supprime les interstitielles |
| 17.2.3 | Avantages VIP : 100 cauris/jour | Credit automatique au login |
| 17.2.4 | Avantages VIP : 1 legendaire/semaine | Choix parmi les 3 chaque lundi |
| 17.2.5 | Badge VIP | Icone dorée a cote du nom |
| 17.2.6 | Gestion expiration | Notification 3 jours avant, downgrade propre |

### 17.3 Publicites (Specialiste Data & Economie)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 17.3.1 | Integrer AdMob SDK (ou AppLovin MAX) | SDK installe, IDs de test actifs |
| 17.3.2 | Pub recompensee : +50 cauris | Bouton "Regarder une pub" dans la boutique et apres echec |
| 17.3.3 | Pub recompensee : +1 vie | Option quand 0 vies |
| 17.3.4 | Pub interstitielle : entre les stages | Apres ecran de resultat, avant le stage suivant |
| 17.3.5 | Frequence interstitielle | Maximum 1 toutes les 3 minutes, pas apres un echec |
| 17.3.6 | Pas de pub pour VIP | Aucune interstitielle si VIP actif |
| 17.3.7 | Tracking impression/clic | Analytics pour chaque pub affichee |
| 17.3.8 | Fallback si pub non disponible | Message "Pas de pub disponible, reessaie plus tard" |
| 17.3.9 | Token anti-replay pour pub recompensee | Backend valide que la pub a bien ete vue (callback AdMob) |

### 17.4 CinetPay - Mobile Money (Developpeur Backend)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 17.4.1 | Creer un compte marchand CinetPay | Compte actif, API keys obtenues |
| 17.4.2 | Integration API CinetPay (backend) | POST pour initier paiement, webhook pour confirmation |
| 17.4.3 | Orange Money CI | Paiement via USSD, confirmation webhook |
| 17.4.4 | MTN MoMo CI | Paiement via USSD, confirmation webhook |
| 17.4.5 | Wave | Paiement via app Wave, confirmation webhook |
| 17.4.6 | Flow complet Mobile Money | Client -> backend -> CinetPay -> USSD joueur -> webhook -> credit cauris |
| 17.4.7 | Gestion des echecs de paiement | Timeout, annulation, notification au joueur |
| 17.4.8 | Prix adaptes CI (FCFA) | 500c: 500F, 1500c: 1500F, 5000c: 3000F |
| 17.4.9 | Detection pays pour methode de paiement | Si CI/Senegal/Mali : proposer Mobile Money en priorite |

### 17.5 Boutique in-game (Developpeur UI/UX)

| # | Tache | Critere d'acceptation |
|---|-------|----------------------|
| 17.5.1 | Ecran boutique avec onglets | Cauris, Power-ups, VIP, Cosmetiques |
| 17.5.2 | Affichage des packs cauris | Prix, quantite, meilleure offre mise en valeur |
| 17.5.3 | Affichage power-ups achetables | Icone, prix en cauris, description |
| 17.5.4 | Section VIP | Description avantages, bouton abonnement, statut |
| 17.5.5 | Cosmetiques (Etoiles Mamie) | Tabliers, cuisines, avatars - achat avec Etoiles Mamie |
| 17.5.6 | Animation achat reussi | Pieces qui tombent, solde mis a jour |
| 17.5.7 | Selection methode de paiement | Si CI : Mobile Money (Orange, MTN, Wave) + Store |

---

## Dependances

- Sprint 15 : Backend complet, infrastructure prod
- Sprint 9 : Economie cauris
- Sprint 8 : Etoiles Mamie (cosmetiques)

## Risques

| Risque | Mitigation |
|--------|-----------|
| Validation recus complexe | Suivre la doc officielle Google/Apple, tester en sandbox |
| CinetPay instable | Timeout genere, fallback sur stores classiques |
| Pubs trop intrusives | Max 1 interstitielle/3min, jamais apres un echec |
| Rejet App Store (IAP non conforme) | Tester avec les guidelines Apple, pas de lien vers paiement externe |

## Livrables fin de sprint

- [ ] 5 produits IAP (3 packs cauris + 1 pack power-ups + 1 VIP)
- [ ] Validation recus serveur (Google + Apple)
- [ ] Pubs recompensees (cauris + vie)
- [ ] Pubs interstitielles (avec limites)
- [ ] CinetPay : Orange Money, MTN MoMo, Wave
- [ ] Boutique complete avec 4 onglets
- [ ] Pass VIP avec tous les avantages
- [ ] Detection pays pour methode de paiement

## Definition of Done

Le joueur peut acheter des cauris via les stores (Google/Apple) ou via Mobile Money (Orange/MTN/Wave en CI). Les pubs recompensees donnent des cauris et des vies. La boutique est complete. Toutes les transactions sont validees cote serveur.
