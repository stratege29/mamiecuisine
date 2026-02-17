import { Test, TestingModule } from '@nestjs/testing';
import { INestApplication, ValidationPipe } from '@nestjs/common';
import * as request from 'supertest';
import { AppModule } from '../src/app.module';

describe('Anti-cheat Validation (e2e)', () => {
  let app: INestApplication;
  let token: string;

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

    // Login
    const loginRes = await request(app.getHttpServer())
      .post('/api/v1/auth/login/guest')
      .send({ device_id: 'e2e-anticheat-device' });
    token = loginRes.body.token;
  });

  afterAll(async () => {
    await app.close();
  });

  async function startAndGetSessionId(): Promise<string> {
    const res = await request(app.getHttpServer())
      .post('/api/v1/game/start')
      .set('Authorization', `Bearer ${token}`)
      .send({ level_number: 1 });
    return res.body.session_id;
  }

  it('should reject session with duration < 10 seconds', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 100,
        stars_earned: 1,
        dishes_produced: 1,
        duration_seconds: 3, // Too fast
      })
      .expect(400);
  });

  it('should reject impossible score', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 999999, // Impossible
        stars_earned: 3,
        dishes_produced: 5,
        duration_seconds: 120,
      })
      .expect(400);
  });

  it('should reject incoherent basket (total > 24)', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 2000,
        stars_earned: 2,
        dishes_produced: 4,
        ingredients_collected: {
          Atieke: 10,
          Poisson: 10,
          Tomate: 10, // Total = 30, exceeds 24
        },
        duration_seconds: 120,
      })
      .expect(400);
  });

  it('should reject incoherent basket (single type > 8)', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 2000,
        stars_earned: 2,
        dishes_produced: 4,
        ingredients_collected: {
          Atieke: 9, // Exceeds per-type cap of 8
          Poisson: 3,
        },
        duration_seconds: 120,
      })
      .expect(400);
  });

  it('should reject dish/ingredient incoherence', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 2000,
        stars_earned: 2,
        dishes_produced: 8, // 8 dishes but only 6 ingredients -> impossible
        ingredients_collected: {
          Atieke: 3,
          Poisson: 3,
        },
        duration_seconds: 120,
      })
      .expect(400);
  });

  it('should accept valid game data', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'completed',
        kitchen_score: 2500,
        stars_earned: 2,
        dishes_produced: 4,
        ingredients_collected: {
          Atieke: 4,
          Poisson: 4,
          Tomate: 4,
        },
        market_budget_spent: 80,
        duration_seconds: 120,
      })
      .expect(201);
  });

  it('should accept failed game without validation', async () => {
    const sessionId = await startAndGetSessionId();

    await request(app.getHttpServer())
      .post('/api/v1/game/end')
      .set('Authorization', `Bearer ${token}`)
      .send({
        session_id: sessionId,
        status: 'failed',
        kitchen_score: 0,
        stars_earned: 0,
        dishes_produced: 0,
        duration_seconds: 5, // Short duration OK for failed games
      })
      .expect(201);
  });

  it('should reject ad reward with invalid token', async () => {
    await request(app.getHttpServer())
      .post('/api/v1/economy/reward-ad')
      .set('Authorization', `Bearer ${token}`)
      .send({ ad_token: 'fake-token-that-does-not-exist' })
      .expect(400);
  });
});
