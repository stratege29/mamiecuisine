# Sprint 16 - Social Features (Amis, Vies, Classements)

**Phase :** Beta
**Duree :** 2 semaines (Semaines 31-32)
**Agents leads :** Developpeur Backend, Developpeur UI/UX
**Statut : TERMINE (100%)** — Systeme social complet : amis, vies, classements, defis, partage WhatsApp, FCM push notifications, Facebook import, deep links, Open Graph preview, rewards defis, badge vies HUD, avatars amis carte.

---

## Implementation verifiee

### 16.1 Amis — 7/7 FAIT
- Backend social module (controller 200+ LOC, service 700+ LOC)
- 8 endpoints : my-code, friends, add-friend, accept-friend, remove-friend, pending-requests, import-facebook-friends, invite-link
- Code ami 6 chars alphanumeriques (sans I/O/0/1)
- Import Facebook : POST /social/import-facebook-friends (auto-add amis qui jouent deja)
- Deep links invitation : GET /social/invite-link (Firebase Dynamic Links) + DeepLinkManager.cs Unity

### 16.2 Vies — 5/5 FAIT
- send-life, send-life-all, pending-lives, claim-life
- Rate limit 1/ami/jour via Redis, max 5 vies cap
- LifeGift entity avec indexes
- Push notification FCM sur reception de vie (NotificationService.notifyLifeReceived)

### 16.3 Classements — 6/6 FAIT
- Redis Sorted Sets (ZADD, ZREVRANGE, ZREVRANK, ZSCORE, ZCARD)
- 3 types : global (alltime), friends, weekly
- Player rank + total players + is_self highlight
- Notification quand depasse : notifySurpassedPlayers() + RankSurpassedEvent Unity

### 16.4 UI Social — 7/7 FAIT
- FriendsScreenUI (195 LOC), LeaderboardScreenUI (172 LOC), AddFriendPopupUI (137 LOC)
- FriendManager (192 LOC), LeaderboardManager (117 LOC, cache 60s), LifeGiftManager (162 LOC)
- ChallengePopupUI (142 LOC) : accept/decline, score comparison + reward display
- LifeBadgeUI : badge pulsant sur HUD carte avec compteur vies en attente
- FriendAvatarOverlayUI : avatars amis sur les niveaux de la carte

### 16.5 WhatsApp — 6/6 FAIT
- SharingManager (95 LOC) : invitations + victoires WhatsApp/Facebook
- Native share Android (Intent.ACTION_SEND), iOS fallback
- Open Graph preview : GET /share/invite + GET /share/victory (HTML avec og:title, og:image, og:description)
- Deep links : DeepLinkManager.cs (Application.deepLinkActivated, extraction invite code)
- URLs de partage avec OG preview au lieu de liens bruts

### 16.6 Defis — 4/4 FAIT
- POST /social/challenge + GET /social/challenges (Redis 24h TTL)
- POST /social/complete-challenge : recompense +25 cauris au gagnant (transaction enregistree)
- ChallengePopupUI avec score comparison (win/loss color-coded) + affichage reward
- Push notification FCM sur defi recu

### 16.7 Push Notifications — NOUVEAU
- NotificationModule NestJS (controller + service)
- Firebase Cloud Messaging via firebase-admin SDK
- Enregistrement device token (POST /notifications/register-token)
- 4 types : life_received, challenge_received, friend_request, rank_surpassed
- Nettoyage automatique des tokens invalides
- PushNotificationManager.cs Unity (Firebase Messaging SDK, auto-refresh sur notification)

### 16.8 Facebook Import — NOUVEAU
- FacebookFriendImporter.cs Unity (Facebook Unity SDK /me/friends)
- POST /social/import-facebook-friends backend (match par facebook_id)
- Auto-send friend request aux amis Facebook qui jouent deja
- Player entity : nouveau champ facebook_id (unique, nullable)

### DTOs
- SocialResponses.cs (160+ LOC) : 17 classes serialisables (ajout ChallengeResultResponse, DeviceTokenRequest, DeepLinkInviteResponse, FacebookFriendData, FacebookFriendsResponse)

## Livrables

- [x] Systeme d'amis complet (ajout, liste, code ami)
- [x] Envoi/reception de vies (rate limited)
- [x] 3 classements Redis (global, amis, hebdomadaire)
- [x] Partage WhatsApp (invitations + plats)
- [x] Defis entre amis (challenge + comparison)
- [x] UI social (3 ecrans + 6 managers)
- [x] Push notifications FCM (4 types)
- [x] Import Facebook (auto-add amis)
- [x] Deep links (generation + reception)
- [x] Open Graph preview (invite + victory)
- [x] Notification quand depasse (classement)
- [x] Badge vies sur HUD carte
- [x] Avatars amis sur carte
- [x] Recompense defi +25 cauris

**Resultat : DoD atteinte a 100%.** Sprint 16 entierement implemente. Toutes les fonctionnalites sociales sont en place.
