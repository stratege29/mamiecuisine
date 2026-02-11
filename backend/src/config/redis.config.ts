import { RedisOptions } from 'ioredis';

export const redisConfig = (): RedisOptions => ({
  host: process.env.REDIS_HOST || 'localhost',
  port: parseInt(process.env.REDIS_PORT || '6379', 10),
  password: process.env.REDIS_PASSWORD || undefined,
  retryStrategy: (times: number) => {
    const delay = Math.min(times * 50, 2000);
    return delay;
  },
  maxRetriesPerRequest: 3,
});

export const REDIS_KEYS = {
  SESSION: (playerId: string) => `session:${playerId}`,
  LEADERBOARD_DAILY: 'leaderboard:daily',
  LEADERBOARD_WEEKLY: 'leaderboard:weekly',
  LEADERBOARD_ALLTIME: 'leaderboard:alltime',
  CACHE_PLAYER: (playerId: string) => `cache:player:${playerId}`,
  CACHE_LEVEL: (levelId: number) => `cache:level:${levelId}`,
};
