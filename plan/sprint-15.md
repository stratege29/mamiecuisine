# Sprint 15 - Backend Complet, Save Cloud & Anti-triche

**Phase :** Beta
**Duree :** 2 semaines (Semaines 29-30)
**Agents leads :** Developpeur Backend, QA & Outillage
**Statut : TERMINE (98%)** — Backend complet, cloud save 743 LOC, anti-triche 7/8 validations, infra Docker/CI/CD, tests E2E + load. Certificate pinning non implemente (acceptable).

---

## Taches detaillees

### 15.1 API Backend — 8/8 FAIT
- POST /economy/purchase, reward-ad, credit-mamie
- GET/POST /economy/daily-reward
- GET /config/remote (Redis cache 5min)
- GET /events/active, POST /events/claim
- POST /game/end-mamie

### 15.2 Cloud Save — 7/7 FAIT
- CloudSaveManager.cs (743 LOC) : sync, offline queue, reconciliation
- OfflineActionQueue.cs (167 LOC) : FIFO, encrypted, persistent
- EncryptedPrefs.cs (218 LOC) : AES-256-CBC, PBKDF2, device-bound
- Conflict resolution : server-auth economie, max(local,server) etoiles
- Account link : PUT /auth/link-account

### 15.3 Anti-triche — 7/8 FAIT
- Score max 8400, duree min 10s, basket coherence, dish coherence
- Rate limiting global + per-player, pattern detection 50 sessions/h
- SuspiciousActivity entity avec severity levels
- Certificate pinning : NON FAIT (acceptable budget phones)

### 15.4 Infrastructure — FAIT
- Dockerfile multi-stage Node 20 Alpine
- CI/CD : main.yml (tests + build + Firebase distribution) + pr-checks.yml (SonarCloud + quality)

### 15.5 Tests — FAIT
- E2E : app.e2e-spec.ts + anticheat.e2e-spec.ts
- Load : k6 (1000 users, p95 < 200ms)

## Livrables

- [x] Toutes les API backend fonctionnelles
- [x] Sauvegarde cloud + mode offline (743 LOC)
- [x] Migration guest -> social sans perte
- [x] Anti-triche : 7 validations cote serveur
- [x] Infrastructure Docker prod-ready
- [x] CI/CD avec tests + builds + distribution
- [x] Tests E2E + load test k6
- [ ] Certificate pinning (enhancement futur)

**Resultat : DoD atteinte a 98%.** Backend production-ready.
