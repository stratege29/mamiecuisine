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
  // Social (Sprint 16)
  LIFE_DAILY: (senderId: string, receiverId: string) =>
    `life:${senderId}:${receiverId}`,
  CHALLENGE: (challengerId: string, friendId: string) =>
    `challenge:${challengerId}:${friendId}`,
  // Monetisation (Sprint 17)
  VIP_STATUS: (playerId: string) => `vip:status:${playerId}`,
  VIP_DAILY: (playerId: string, date: string) => `vip:daily:${playerId}:${date}`,
  VIP_WEEKLY: (playerId: string, week: string) => `vip:weekly:${playerId}:${week}`,
  CINETPAY_PENDING: (transactionId: string) => `cinetpay:pending:${transactionId}`,
  AD_INTERSTITIAL_COOLDOWN: (playerId: string) => `ad:interstitial:${playerId}`,
  // Paystack (Sprint 17)
  PAYSTACK_PENDING: (reference: string) => `paystack:pending:${reference}`,
  // Ad tracking (Sprint 17)
  AD_IMPRESSION: (playerId: string, date: string) => `ad:impressions:${playerId}:${date}`,
};
