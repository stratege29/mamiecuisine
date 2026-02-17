import http from 'k6/http';
import { check, sleep, group } from 'k6';
import { Rate, Trend } from 'k6/metrics';

const errorRate = new Rate('errors');
const loginDuration = new Trend('login_duration');
const gameStartDuration = new Trend('game_start_duration');
const gameEndDuration = new Trend('game_end_duration');
const balanceDuration = new Trend('balance_duration');

const BASE_URL = __ENV.BASE_URL || 'http://localhost:3000/api/v1';

export const options = {
  stages: [
    { duration: '30s', target: 100 },   // Ramp up to 100 users
    { duration: '1m', target: 500 },     // Ramp up to 500 users
    { duration: '2m', target: 1000 },    // Ramp up to 1000 users
    { duration: '2m', target: 1000 },    // Stay at 1000 users
    { duration: '30s', target: 0 },      // Ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<200'],    // 95% of requests under 200ms
    errors: ['rate<0.01'],               // Error rate under 1%
    login_duration: ['p(95)<300'],
    game_start_duration: ['p(95)<200'],
    game_end_duration: ['p(95)<200'],
    balance_duration: ['p(95)<100'],
  },
};

export default function () {
  let token;
  const deviceId = `k6-device-${__VU}-${__ITER}`;

  group('Authentication', () => {
    const loginRes = http.post(
      `${BASE_URL}/auth/login/guest`,
      JSON.stringify({ device_id: deviceId }),
      { headers: { 'Content-Type': 'application/json' } },
    );

    loginDuration.add(loginRes.timings.duration);
    check(loginRes, { 'login status 201': (r) => r.status === 201 });
    errorRate.add(loginRes.status !== 201);

    if (loginRes.status === 201) {
      token = JSON.parse(loginRes.body).token;
    }
  });

  if (!token) return;

  const authHeaders = {
    'Content-Type': 'application/json',
    Authorization: `Bearer ${token}`,
  };

  group('Check Balance', () => {
    const res = http.get(`${BASE_URL}/economy/balance`, {
      headers: authHeaders,
    });

    balanceDuration.add(res.timings.duration);
    check(res, { 'balance status 200': (r) => r.status === 200 });
    errorRate.add(res.status !== 200);
  });

  sleep(0.5);

  let sessionId;

  group('Start Game', () => {
    const res = http.post(
      `${BASE_URL}/game/start`,
      JSON.stringify({ level_number: 1 }),
      { headers: authHeaders },
    );

    gameStartDuration.add(res.timings.duration);
    check(res, { 'start game status 201': (r) => r.status === 201 });
    errorRate.add(res.status !== 201);

    if (res.status === 201) {
      sessionId = JSON.parse(res.body).session_id;
    }
  });

  sleep(1);

  if (sessionId) {
    group('End Game', () => {
      const res = http.post(
        `${BASE_URL}/game/end`,
        JSON.stringify({
          session_id: sessionId,
          status: 'completed',
          kitchen_score: 2500,
          stars_earned: 2,
          dishes_produced: 4,
          ingredients_collected: { Atieke: 3, Poisson: 3, Tomate: 3, Oignon: 3 },
          market_budget_spent: 80,
          duration_seconds: 120,
        }),
        { headers: authHeaders },
      );

      gameEndDuration.add(res.timings.duration);
      check(res, { 'end game status 201': (r) => r.status === 201 });
      errorRate.add(res.status !== 201);
    });
  }

  sleep(0.5);

  group('Get Daily Reward', () => {
    const res = http.get(`${BASE_URL}/economy/daily-reward`, {
      headers: authHeaders,
    });

    check(res, { 'daily reward status 200': (r) => r.status === 200 });
    errorRate.add(res.status !== 200);
  });

  group('Get Remote Config', () => {
    const res = http.get(`${BASE_URL}/config/remote`);
    check(res, { 'config status 200': (r) => r.status === 200 });
    errorRate.add(res.status !== 200);
  });

  sleep(1);
}
