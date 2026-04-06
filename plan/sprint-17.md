# Sprint 17 - Monetisation (IAP, Publicites, Paystack)

**Phase :** Beta
**Duree :** 2 semaines (Semaines 33-34)
**Agents leads :** Specialiste Data & Economie, Developpeur Backend
**Statut : TERMINE (100%)** — IAP complet (Google Play + App Store validation), Paystack Mobile Money, pubs recompensees + interstitielles, boutique 4 onglets, VIP avec tous avantages.

---

## Implementation verifiee

### 17.1 Achats in-app — 10/10 FAIT
- IAPManager.cs (315 LOC) : Unity IAP avec 5 produits (3 packs cauris + power pack + VIP)
- Validation recus Google Play : JWT service account auth + Android Publisher API v3
- Validation App Store : verifyReceipt endpoint (prod + sandbox fallback 21007)
- Flow atomique : client -> serveur -> store -> credit (transaction DB)
- Duplicate prevention via store_transaction_id uniqueness
- Gestion pending purchases : ConfirmPendingPurchase pattern
- GET /iap/restore : restauration des achats valides
- IapReceipt entity avec status tracking (pending/validated/failed/refunded)

### 17.2 Pass Chef VIP — 6/6 FAIT
- VIPManager.cs (294 LOC) : activation, extension, expiry check
- GET /vip/status : verification statut a chaque login
- POST /vip/claim-daily : 100 cauris/jour (Redis daily flag)
- POST /vip/claim-weekly : 1 legendaire random/semaine
- Badge VIP : is_vip flag dans player response
- Notification expiration : cron job @10AM UTC notifie 3 jours avant expiry via FCM

### 17.3 Publicites — 9/9 FAIT
- AdManager.cs (294 LOC) : Unity Ads integration (#if UNITY_ADS)
- Pub recompensee : +50 cauris (via ad-token anti-replay)
- Pub recompensee : +1 vie (option quand 0 vies)
- Interstitielle : entre stages, 180s cooldown
- VIP skip : aucune interstitielle si is_vip
- POST /economy/ad-impression : tracking impression/clic par type et placement
- Compteur Redis journalier par joueur (ad:impressions:{id}:{date})
- Token anti-replay : single-use, 5min TTL, valide cote serveur
- Fallback si pub non disponible

### 17.4 Paystack - Mobile Money — 9/9 FAIT (remplace CinetPay)
- PaystackModule NestJS complet (controller + service + dto)
- POST /paystack/initiate : initialise paiement (retourne authorization_url)
- POST /paystack/webhook : webhook signe (HMAC SHA-512 verification)
- GET /paystack/status/:reference : check statut paiement
- GET /paystack/methods?country=CI : methodes triees par pays
- Channels : mobile_money, card, bank_transfer
- Webhook verification cryptographique (x-paystack-signature)
- PaystackTransaction entity (reference unique, status tracking)
- Prix XOF configures (500F, 1500F, 2500F, 1000F, 2000F)

### 17.5 Boutique in-game — 7/7 FAIT
- ShopScreenUI.cs (366 LOC) : 4 onglets (Cauris, Power-ups, VIP, Cosmetiques)
- PaymentMethodPopupUI.cs (219 LOC) : Store vs Paystack (Mobile Money, Card, Bank Transfer)
- Affichage prix localises (IAPManager.GetLocalizedPrice)
- Section VIP : description avantages, statut, boutons daily/weekly
- Animation achat reussi (IAPPurchaseCompletedEvent)
- GET /economy/detect-country : detection pays via CF-IPCountry, X-Country, ou locale
- Priorite Mobile Money si pays ouest-africain

### 17.6 Detection Pays — NOUVEAU
- GET /economy/detect-country : detecte pays via Cloudflare headers, proxy headers, ou locale
- 10 pays ouest-africains supportes (CI, SN, ML, BF, GN, TG, BJ, NE, CM, GH)
- Reponse : country_code, country_name, is_west_africa, source
- PaymentMethodPopupUI adapte l'ordre des methodes de paiement

### DTOs & Entities
- MonetisationResponses.cs (Unity) : PaystackInitiateResponse, PaystackStatusResponse, VIPStatusResponse, VIPClaimResponse, CountryDetectionResponse
- PaystackTransaction entity (60 LOC) : reference, paystack_id, status, webhook_data
- IapReceipt entity (56 LOC) : store, receipt_data, validation_response
- AdRewardToken entity (29 LOC) : token, expires_at, is_consumed

### GameEvents (Sprint 17)
- IAPPurchaseCompletedEvent, IAPPurchaseFailedEvent
- RewardedAdCompletedEvent, InterstitialShownEvent
- VIPStatusChangedEvent
- OpenShopEvent
- MobileMoneyPaymentStatusEvent
- EconomySyncRequestEvent (ActionType 5-8)

## Variables d'environnement requises

```
# IAP
STORE_VALIDATION_ENABLED=true
GOOGLE_SERVICE_ACCOUNT_KEY={"type":"service_account",...}
GOOGLE_PACKAGE_NAME=com.mamiecuisine.game
APPLE_SHARED_SECRET=your_apple_shared_secret

# Paystack
PAYSTACK_SECRET_KEY=sk_live_...
PAYSTACK_PUBLIC_KEY=pk_live_...
PAYSTACK_CALLBACK_URL=https://api.mamiecuisine.com/paystack/callback

# Ads
UNITY_ADS_GAME_ID_ANDROID=your_android_game_id
UNITY_ADS_GAME_ID_IOS=your_ios_game_id
```

## Livrables

- [x] 5 produits IAP (3 packs cauris + 1 pack power-ups + 1 VIP)
- [x] Validation recus serveur (Google Play + Apple)
- [x] Restauration des achats (GET /iap/restore)
- [x] Pubs recompensees (cauris + vie)
- [x] Pubs interstitielles (avec limites 180s)
- [x] Ad impression tracking (Redis journalier)
- [x] Paystack : Mobile Money, Carte bancaire, Virement
- [x] Boutique complete avec 4 onglets
- [x] Pass VIP avec tous les avantages
- [x] Notification VIP expiration (cron 3 jours avant)
- [x] Detection pays pour methode de paiement
- [x] Webhook Paystack signe (HMAC SHA-512)

**Resultat : DoD atteinte a 100%.** Monetisation complete. Paystack remplace CinetPay pour les paiements Mobile Money.
