import { Test, TestingModule } from '@nestjs/testing';
import { INestApplication, ValidationPipe } from '@nestjs/common';
import * as request from 'supertest';
import { AppModule } from '../src/app.module';

describe('Mamie Cuisine API (e2e)', () => {
  let app: INestApplication;
  let token: string;
  let playerId: string;
  let sessionId: string;

  beforeAll(async () => {
    const moduleFixture: TestingModule = await Test.createTestingModule({
      imports: [AppModule],
    }).compile();

    app = moduleFixture.createNestApplication();
    app.useGlobalPipes(
      new ValidationPipe({
        whitelist: true,
        forbidNonWhitelisted: true,
        transform: true,
        transformOptions: { enableImplicitConversion: true },
      }),
    );
    app.setGlobalPrefix('api/v1');
    await app.init();
  });

  afterAll(async () => {
    await app.close();
  });

  // ── Health ──────────────────────────────────────────

  describe('Health', () => {
    it('GET /health should return ok', () => {
      return request(app.getHttpServer())
        .get('/api/v1/health')
        .expect(200)
        .expect((res) => {
          expect(res.body.status).toBeDefined();
        });
    });
  });

  // ── Auth ────────────────────────────────────────────

  describe('Auth', () => {
    it('POST /auth/login/guest should create guest account', () => {
      return request(app.getHttpServer())
        .post('/api/v1/auth/login/guest')
        .send({ device_id: 'e2e-test-device-001' })
        .expect(201)
        .expect((res) => {
          expect(res.body.token).toBeDefined();
          expect(res.body.player).toBeDefined();
          expect(res.body.player.cauris_balance).toBe(500);
          token = res.body.token;
          playerId = res.body.player.id;
        });
    });

    it('POST /auth/login/guest should return same player on re-login', () => {
      return request(app.getHttpServer())
        .post('/api/v1/auth/login/guest')
        .send({ device_id: 'e2e-test-device-001' })
        .expect(201)
        .expect((res) => {
          expect(res.body.player.id).toBe(playerId);
        });
    });
  });

  // ── Player ──────────────────────────────────────────

  describe('Player', () => {
    it('GET /player/me should return profile', () => {
      return request(app.getHttpServer())
        .get('/api/v1/player/me')
        .set('Authorization', `Bearer ${token}`)
        .expect(200)
        .expect((res) => {
          expect(res.body.id).toBe(playerId);
          expect(res.body.cauris_balance).toBe(500);
          expect(res.body.current_level).toBe(1);
        });
    });

    it('GET /player/me without token should return 401', () => {
      return request(app.getHttpServer())
        .get('/api/v1/player/me')
        .expect(401);
    });
  });

  // ── Economy ─────────────────────────────────────────

  describe('Economy', () => {
    it('GET /economy/balance should return 500 cauris', () => {
      return request(app.getHttpServer())
        .get('/api/v1/economy/balance')
        .set('Authorization', `Bearer ${token}`)
        .expect(200)
        .expect((res) => {
          expect(res.body.cauris_balance).toBe(500);
        });
    });

    it('GET /economy/transactions should return empty list', () => {
      return request(app.getHttpServer())
        .get('/api/v1/economy/transactions')
        .set('Authorization', `Bearer ${token}`)
        .expect(200)
        .expect((res) => {
          expect(res.body.transactions).toEqual([]);
          expect(res.body.total).toBe(0);
        });
    });

    it('GET /economy/daily-reward should return status', () => {
      return request(app.getHttpServer())
        .get('/api/v1/economy/daily-reward')
        .set('Authorization', `Bearer ${token}`)
        .expect(200)
        .expect((res) => {
          expect(res.body.current_day).toBeDefined();
          expect(res.body.has_claimed_today).toBe(false);
        });
    });

    it('POST /economy/daily-reward/claim should grant cauris', () => {
      return request(app.getHttpServer())
        .post('/api/v1/economy/daily-reward/claim')
        .set('Authorization', `Bearer ${token}`)
        .expect(201)
        .expect((res) => {
          expect(res.body.success).toBe(true);
          expect(res.body.cauris_earned).toBeGreaterThan(0);
        });
    });

    it('POST /economy/daily-reward/claim twice should fail', () => {
      return request(app.getHttpServer())
        .post('/api/v1/economy/daily-reward/claim')
        .set('Authorization', `Bearer ${token}`)
        .expect(400);
    });

    it('POST /economy/credit-mamie should fail (balance too high)', () => {
      return request(app.getHttpServer())
        .post('/api/v1/economy/credit-mamie')
        .set('Authorization', `Bearer ${token}`)
        .expect(400);
    });
  });

  // ── Game Session ────────────────────────────────────

  describe('Game Session', () => {
    it('POST /game/start should create session', () => {
      return request(app.getHttpServer())
        .post('/api/v1/game/start')
        .set('Authorization', `Bearer ${token}`)
        .send({ level_number: 1 })
        .expect(201)
        .expect((res) => {
          expect(res.body.session_id).toBeDefined();
          expect(res.body.level_number).toBe(1);
          sessionId = res.body.session_id;
        });
    });

    it('POST /game/start for locked level should fail', () => {
      return request(app.getHttpServer())
        .post('/api/v1/game/start')
        .set('Authorization', `Bearer ${token}`)
        .send({ level_number: 99 })
        .expect(400);
    });

    it('POST /game/end should complete session and reward cauris', () => {
      return request(app.getHttpServer())
        .post('/api/v1/game/end')
        .set('Authorization', `Bearer ${token}`)
        .send({
          session_id: sessionId,
          status: 'completed',
          kitchen_score: 2500,
          stars_earned: 3,
          dishes_produced: 4,
          ingredients_collected: { Atieke: 3, Poisson: 3, Tomate: 3, Oignon: 3 },
          market_budget_spent: 80,
          duration_seconds: 120,
        })
        .expect(201)
        .expect((res) => {
          expect(res.body.status).toBe('completed');
          expect(res.body.cauris_earned).toBe(150);
          expect(res.body.next_level_unlocked).toBe(true);
        });
    });

    it('POST /game/end on already ended session should fail', () => {
      return request(app.getHttpServer())
        .post('/api/v1/game/end')
        .set('Authorization', `Bearer ${token}`)
        .send({
          session_id: sessionId,
          status: 'completed',
          kitchen_score: 100,
          stars_earned: 1,
          dishes_produced: 1,
          duration_seconds: 30,
        })
        .expect(400);
    });
  });

  // ── Remote Config ───────────────────────────────────

  describe('Remote Config', () => {
    it('GET /config/remote should return config (no auth needed)', () => {
      return request(app.getHttpServer())
        .get('/api/v1/config/remote')
        .expect(200)
        .expect((res) => {
          expect(res.body).toBeDefined();
        });
    });
  });

  // ── Full Flow ───────────────────────────────────────

  describe('Full Flow', () => {
    it('should complete full game cycle: start -> end -> verify balance + level', async () => {
      // Start a new game session on level 2 (unlocked from previous test)
      const startRes = await request(app.getHttpServer())
        .post('/api/v1/game/start')
        .set('Authorization', `Bearer ${token}`)
        .send({ level_number: 2 })
        .expect(201);

      const newSessionId = startRes.body.session_id;

      // End with 2 stars
      const endRes = await request(app.getHttpServer())
        .post('/api/v1/game/end')
        .set('Authorization', `Bearer ${token}`)
        .send({
          session_id: newSessionId,
          status: 'completed',
          kitchen_score: 2000,
          stars_earned: 2,
          dishes_produced: 3,
          ingredients_collected: { Banane: 3, Huile: 3, Piment: 3 },
          market_budget_spent: 100,
          duration_seconds: 90,
        })
        .expect(201);

      expect(endRes.body.cauris_earned).toBe(100);
      expect(endRes.body.next_level_unlocked).toBe(true);

      // Verify balance increased
      const balanceRes = await request(app.getHttpServer())
        .get('/api/v1/economy/balance')
        .set('Authorization', `Bearer ${token}`)
        .expect(200);

      expect(balanceRes.body.cauris_balance).toBeGreaterThan(500);

      // Verify transactions logged
      const txRes = await request(app.getHttpServer())
        .get('/api/v1/economy/transactions')
        .set('Authorization', `Bearer ${token}`)
        .expect(200);

      expect(txRes.body.transactions.length).toBeGreaterThan(0);
    });
  });
});
