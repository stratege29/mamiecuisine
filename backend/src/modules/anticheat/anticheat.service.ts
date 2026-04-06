import { Injectable, Inject } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, MoreThan } from 'typeorm';
import Redis from 'ioredis';
import { SuspiciousActivity, GameSession, Player } from '@database/entities';
import { EndGameDto } from '../game/dto';
import { REDIS_CLIENT } from './redis.provider';

export interface AnticheatResult {
  valid: boolean;
  reasons: string[];
}

@Injectable()
export class AnticheatService {
  private readonly MAX_SCORE = 8400;
  private readonly MIN_DURATION = 10;
  private readonly MAX_TOTAL_INGREDIENTS = 24;
  private readonly MAX_PER_INGREDIENT = 8;
  private readonly RATE_LIMIT_MAX = parseInt(process.env.ANTICHEAT_RATE_LIMIT || '20', 10);
  private readonly RATE_LIMIT_WINDOW = 60;
  private readonly SUSPICIOUS_SESSIONS_THRESHOLD = 50;

  constructor(
    @InjectRepository(SuspiciousActivity)
    private readonly suspiciousActivityRepository: Repository<SuspiciousActivity>,
    @InjectRepository(GameSession)
    private readonly gameSessionRepository: Repository<GameSession>,
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
  ) {}

  validateScore(dto: EndGameDto): { valid: boolean; reason?: string } {
    if (dto.kitchen_score > this.MAX_SCORE) {
      return {
        valid: false,
        reason: `Score ${dto.kitchen_score} exceeds maximum ${this.MAX_SCORE}`,
      };
    }
    return { valid: true };
  }

  validateDuration(dto: EndGameDto): { valid: boolean; reason?: string } {
    if (dto.duration_seconds !== undefined && dto.duration_seconds < this.MIN_DURATION) {
      return {
        valid: false,
        reason: `Duration ${dto.duration_seconds}s is below minimum ${this.MIN_DURATION}s`,
      };
    }
    return { valid: true };
  }

  validateBasket(dto: EndGameDto): { valid: boolean; reason?: string } {
    if (!dto.ingredients_collected) {
      return { valid: true };
    }

    const values = Object.values(dto.ingredients_collected);
    const total = values.reduce((sum, v) => sum + v, 0);

    if (total > this.MAX_TOTAL_INGREDIENTS) {
      return {
        valid: false,
        reason: `Total ingredients ${total} exceeds maximum ${this.MAX_TOTAL_INGREDIENTS}`,
      };
    }

    for (const [name, count] of Object.entries(dto.ingredients_collected)) {
      if (count > this.MAX_PER_INGREDIENT) {
        return {
          valid: false,
          reason: `Ingredient ${name} count ${count} exceeds maximum ${this.MAX_PER_INGREDIENT}`,
        };
      }
    }

    return { valid: true };
  }

  validateDishCoherence(dto: EndGameDto): { valid: boolean; reason?: string } {
    if (!dto.ingredients_collected) {
      return { valid: true };
    }

    const totalIngredients = Object.values(dto.ingredients_collected).reduce(
      (sum, v) => sum + v,
      0,
    );
    const maxDishes = Math.floor(totalIngredients / 3);

    if (dto.dishes_produced > maxDishes) {
      return {
        valid: false,
        reason: `Dishes produced ${dto.dishes_produced} exceeds max possible ${maxDishes} from ${totalIngredients} ingredients`,
      };
    }

    return { valid: true };
  }

  async checkRateLimit(playerId: string): Promise<{ valid: boolean; reason?: string }> {
    const key = `anticheat:rate:${playerId}`;
    const current = await this.redis.incr(key);

    if (current === 1) {
      await this.redis.expire(key, this.RATE_LIMIT_WINDOW);
    }

    if (current > this.RATE_LIMIT_MAX) {
      return {
        valid: false,
        reason: `Rate limit exceeded: ${current} requests in ${this.RATE_LIMIT_WINDOW}s window`,
      };
    }

    return { valid: true };
  }

  async checkSuspiciousPattern(playerId: string): Promise<{ valid: boolean; reason?: string }> {
    const oneHourAgo = new Date(Date.now() - 60 * 60 * 1000);

    const sessionCount = await this.gameSessionRepository.count({
      where: {
        player_id: playerId,
        status: 'completed',
        completed_at: MoreThan(oneHourAgo),
      },
    });

    if (sessionCount >= this.SUSPICIOUS_SESSIONS_THRESHOLD) {
      return {
        valid: false,
        reason: `${sessionCount} completed sessions in the last hour (threshold: ${this.SUSPICIOUS_SESSIONS_THRESHOLD})`,
      };
    }

    return { valid: true };
  }

  async validateEndGame(playerId: string, dto: EndGameDto): Promise<AnticheatResult> {
    const reasons: string[] = [];

    // Skip content validation for failed/abandoned games — only rate limit applies
    const isFailed = dto.status !== 'completed';

    if (!isFailed) {
      const scoreCheck = this.validateScore(dto);
      if (!scoreCheck.valid) reasons.push(scoreCheck.reason);

      const durationCheck = this.validateDuration(dto);
      if (!durationCheck.valid) reasons.push(durationCheck.reason);

      const basketCheck = this.validateBasket(dto);
      if (!basketCheck.valid) reasons.push(basketCheck.reason);

      const dishCheck = this.validateDishCoherence(dto);
      if (!dishCheck.valid) reasons.push(dishCheck.reason);
    }

    const rateCheck = await this.checkRateLimit(playerId);
    if (!rateCheck.valid) reasons.push(rateCheck.reason);

    const patternCheck = await this.checkSuspiciousPattern(playerId);
    if (!patternCheck.valid) reasons.push(patternCheck.reason);

    // If any checks failed, log suspicious activity and increment cheat score
    if (reasons.length > 0) {
      for (const reason of reasons) {
        const severity = reason.includes('Rate limit') || reason.includes('sessions in the last hour') ? 2 : 1;
        const activityType = reason.includes('Score') ? 'score_impossible'
          : reason.includes('Duration') ? 'speed_hack'
          : reason.includes('Rate limit') ? 'rate_abuse'
          : reason.includes('sessions') ? 'pattern_suspicious'
          : 'score_impossible';

        await this.logSuspicious(playerId, activityType, { reason, dto }, severity);
      }

      // Increment cheat score
      await this.playerRepository.increment({ id: playerId }, 'cheat_score', reasons.length);
    }

    return {
      valid: reasons.length === 0,
      reasons,
    };
  }

  async logSuspicious(
    playerId: string,
    activityType: string,
    details: Record<string, any>,
    severity: number,
  ): Promise<void> {
    const activity = this.suspiciousActivityRepository.create({
      player_id: playerId,
      activity_type: activityType,
      details,
      severity,
    });

    await this.suspiciousActivityRepository.save(activity);
  }
}
