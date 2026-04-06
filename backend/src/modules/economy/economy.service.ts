import { Injectable, NotFoundException, BadRequestException, Inject, Logger } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource } from 'typeorm';
import { Player, Transaction, Inventory, DailyReward, AdRewardToken } from '@database/entities';
import { PurchaseDto } from './dto/purchase.dto';
import { RewardAdDto } from './dto/reward-ad.dto';
import { REDIS_CLIENT } from '../anticheat/redis.provider';
import Redis from 'ioredis';
import { Request } from 'express';

@Injectable()
export class EconomyService {
  private readonly logger = new Logger(EconomyService.name);

  private readonly WEST_AFRICA_COUNTRIES = ['CI', 'SN', 'ML', 'BF', 'GN', 'TG', 'BJ', 'NE', 'CM', 'GH'];

  private readonly POWER_UP_COSTS: Record<string, number> = {
    pousse_pousse: 30,
    allume_feu: 30,
    melangeur: 40,
    oeil_de_mamie: 25,
    panier_davance: 50,
    pilon: 60,
    main_de_mamie: 50,
    sablier: 35,
    derniere_chance: 40,
  };

  private readonly LEGENDARY_COSTS: Record<string, number> = {
    adjovan: 100,
    kankankan: 80,
    sel_du_village: 75,
  };

  private readonly DAILY_REWARDS = [25, 35, 50, 50, 75, 75, 100];
  private readonly AD_REWARD_AMOUNT = 50;
  private readonly CREDIT_MAMIE_AMOUNT = 200;
  private readonly CREDIT_MAMIE_THRESHOLD = 100;

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @InjectRepository(Inventory)
    private readonly inventoryRepository: Repository<Inventory>,
    @InjectRepository(DailyReward)
    private readonly dailyRewardRepository: Repository<DailyReward>,
    @InjectRepository(AdRewardToken)
    private readonly adRewardTokenRepository: Repository<AdRewardToken>,
    private readonly dataSource: DataSource,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
  ) {}

  async getBalance(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
      select: ['id', 'cauris_balance'],
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    return {
      player_id: player.id,
      cauris_balance: player.cauris_balance,
    };
  }

  async getTransactions(playerId: string, limit: number = 50) {
    const transactions = await this.transactionRepository.find({
      where: { player_id: playerId },
      order: { created_at: 'DESC' },
      take: limit,
    });

    return {
      transactions,
      total: transactions.length,
    };
  }

  async purchaseItem(playerId: string, dto: PurchaseDto) {
    const costMap = dto.item_type === 'power_up' ? this.POWER_UP_COSTS : this.LEGENDARY_COSTS;
    const unitCost = costMap[dto.item_name];

    if (!unitCost) {
      throw new BadRequestException(`Unknown item: ${dto.item_name}`);
    }

    const totalCost = unitCost * dto.quantity;

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    if (player.cauris_balance < totalCost) {
      throw new BadRequestException(
        `Insufficient balance. Need ${totalCost} cauris, have ${player.cauris_balance}`,
      );
    }

    // Use a transaction to ensure atomicity
    const result = await this.dataSource.transaction(async (manager) => {
      // Debit player
      player.cauris_balance -= totalCost;
      await manager.save(Player, player);

      // Find or create inventory
      let inventory = await manager.findOne(Inventory, {
        where: { player_id: playerId },
      });

      if (!inventory) {
        inventory = manager.create(Inventory, { player_id: playerId });
      }

      // Increment the item count
      inventory[dto.item_name] = (inventory[dto.item_name] || 0) + dto.quantity;
      await manager.save(Inventory, inventory);

      // Create transaction record
      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'power_up_purchase',
        amount: -totalCost,
        balance_after: player.cauris_balance,
        description: `Purchased ${dto.quantity}x ${dto.item_name}`,
        metadata: {
          item_type: dto.item_type,
          item_name: dto.item_name,
          quantity: dto.quantity,
          unit_cost: unitCost,
        },
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        new_balance: player.cauris_balance,
        item_name: dto.item_name,
        quantity: dto.quantity,
      };
    });

    return result;
  }

  async rewardAd(playerId: string, dto: RewardAdDto) {
    const token = await this.adRewardTokenRepository.findOne({
      where: { token: dto.ad_token, player_id: playerId },
    });

    if (!token) {
      throw new BadRequestException('Invalid ad reward token');
    }

    if (token.is_consumed) {
      throw new BadRequestException('Ad reward token already consumed');
    }

    if (token.expires_at < new Date()) {
      throw new BadRequestException('Ad reward token has expired');
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Mark token as consumed and credit cauris
    const result = await this.dataSource.transaction(async (manager) => {
      token.is_consumed = true;
      await manager.save(AdRewardToken, token);

      player.cauris_balance += this.AD_REWARD_AMOUNT;
      await manager.save(Player, player);

      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'ad_reward',
        amount: this.AD_REWARD_AMOUNT,
        balance_after: player.cauris_balance,
        description: 'Rewarded ad viewed',
        metadata: { token_id: token.id },
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        cauris_earned: this.AD_REWARD_AMOUNT,
        new_balance: player.cauris_balance,
      };
    });

    return result;
  }

  async creditMamie(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    if (player.cauris_balance >= this.CREDIT_MAMIE_THRESHOLD) {
      throw new BadRequestException('Balance too high for Credit Mamie');
    }

    // Check if already claimed today
    if (player.last_credit_mamie_at) {
      const today = new Date();
      const lastClaim = new Date(player.last_credit_mamie_at);
      if (
        lastClaim.getFullYear() === today.getFullYear() &&
        lastClaim.getMonth() === today.getMonth() &&
        lastClaim.getDate() === today.getDate()
      ) {
        throw new BadRequestException('Already claimed today');
      }
    }

    // Credit cauris
    const result = await this.dataSource.transaction(async (manager) => {
      player.cauris_balance += this.CREDIT_MAMIE_AMOUNT;
      player.last_credit_mamie_at = new Date();
      await manager.save(Player, player);

      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'credit_mamie',
        amount: this.CREDIT_MAMIE_AMOUNT,
        balance_after: player.cauris_balance,
        description: 'Credit Mamie - low balance aid',
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        cauris_earned: this.CREDIT_MAMIE_AMOUNT,
        new_balance: player.cauris_balance,
      };
    });

    return result;
  }

  async getDailyRewardStatus(playerId: string) {
    let dailyReward = await this.dailyRewardRepository.findOne({
      where: { player_id: playerId },
    });

    if (!dailyReward) {
      dailyReward = this.dailyRewardRepository.create({
        player_id: playerId,
        current_streak: 0,
        last_claim_date: null,
      });
      await this.dailyRewardRepository.save(dailyReward);
    }

    const today = new Date();
    let hasClaimedToday = false;

    if (dailyReward.last_claim_date) {
      const lastClaim = new Date(dailyReward.last_claim_date);
      hasClaimedToday =
        lastClaim.getFullYear() === today.getFullYear() &&
        lastClaim.getMonth() === today.getMonth() &&
        lastClaim.getDate() === today.getDate();
    }

    return {
      current_day: dailyReward.current_streak,
      has_claimed_today: hasClaimedToday,
      rewards: this.DAILY_REWARDS,
      next_reward: this.DAILY_REWARDS[dailyReward.current_streak] || this.DAILY_REWARDS[0],
    };
  }

  async claimDailyReward(playerId: string) {
    let dailyReward = await this.dailyRewardRepository.findOne({
      where: { player_id: playerId },
    });

    if (!dailyReward) {
      dailyReward = this.dailyRewardRepository.create({
        player_id: playerId,
        current_streak: 0,
        last_claim_date: null,
      });
      await this.dailyRewardRepository.save(dailyReward);
    }

    const today = new Date();
    const todayStr = today.toISOString().split('T')[0];

    // Check if already claimed today
    if (dailyReward.last_claim_date) {
      const lastClaim = new Date(dailyReward.last_claim_date);
      const lastClaimStr = lastClaim.toISOString().split('T')[0];

      if (lastClaimStr === todayStr) {
        throw new BadRequestException('Already claimed daily reward today');
      }

      // Check if streak is consecutive (last claim was yesterday)
      const yesterday = new Date(today);
      yesterday.setDate(yesterday.getDate() - 1);
      const yesterdayStr = yesterday.toISOString().split('T')[0];

      if (lastClaimStr !== yesterdayStr) {
        // Streak broken, reset to 0
        dailyReward.current_streak = 0;
      }
    }

    const currentStreak = dailyReward.current_streak;
    const reward = this.DAILY_REWARDS[currentStreak] || this.DAILY_REWARDS[0];

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Credit cauris and update streak
    const result = await this.dataSource.transaction(async (manager) => {
      player.cauris_balance += reward;
      await manager.save(Player, player);

      // Increment streak (mod 7) and update last claim date
      dailyReward.current_streak = (currentStreak + 1) % 7;
      dailyReward.last_claim_date = today;
      await manager.save(DailyReward, dailyReward);

      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'daily_login',
        amount: reward,
        balance_after: player.cauris_balance,
        description: `Daily reward - Day ${currentStreak + 1}`,
        metadata: {
          day: currentStreak,
          streak_day: currentStreak + 1,
        },
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        day: currentStreak,
        cauris_earned: reward,
        new_balance: player.cauris_balance,
        streak_complete: currentStreak === 6,
      };
    });

    return result;
  }

  async generateAdToken(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    const { randomUUID } = await import('crypto');
    const token = randomUUID();
    const expiresAt = new Date(Date.now() + 5 * 60 * 1000); // 5 minutes

    const adToken = this.adRewardTokenRepository.create({
      player_id: playerId,
      token,
      expires_at: expiresAt,
    });

    await this.adRewardTokenRepository.save(adToken);

    return {
      token,
      expires_at: expiresAt,
    };
  }

  async logAdImpression(playerId: string, adType: string, placement: string) {
    const today = new Date().toISOString().split('T')[0];
    const key = `ad:impressions:${playerId}:${today}`;

    // Increment daily impression counter
    const count = await this.redis.hincrby(key, adType, 1);

    // Set expiry on first increment
    if (count === 1) {
      await this.redis.expire(key, 86400 + 3600); // 25h
    }

    // Get total impressions today
    const allCounts = await this.redis.hgetall(key);
    const totalToday = Object.values(allCounts).reduce(
      (sum, v) => sum + parseInt(v, 10),
      0,
    );

    this.logger.debug(
      `Ad impression logged: player=${playerId}, type=${adType}, placement=${placement}, total_today=${totalToday}`,
    );

    return {
      ad_type: adType,
      placement,
      impressions_today: totalToday,
      by_type: allCounts,
    };
  }

  async detectCountry(req: Request) {
    // Try X-Forwarded-For, CF-IPCountry, or IP geolocation
    const cfCountry = req.headers['cf-ipcountry'] as string;
    if (cfCountry) {
      return {
        country_code: cfCountry,
        country_name: this.getCountryName(cfCountry),
        is_west_africa: this.WEST_AFRICA_COUNTRIES.includes(cfCountry),
        source: 'cloudflare',
      };
    }

    // Fallback: check X-Country header (set by reverse proxy/CDN)
    const xCountry = req.headers['x-country'] as string;
    if (xCountry) {
      return {
        country_code: xCountry,
        country_name: this.getCountryName(xCountry),
        is_west_africa: this.WEST_AFRICA_COUNTRIES.includes(xCountry),
        source: 'proxy',
      };
    }

    // Fallback: use phone locale hint from query
    const locale = (req.query.locale as string) || '';
    const countryFromLocale = this.extractCountryFromLocale(locale);
    if (countryFromLocale) {
      return {
        country_code: countryFromLocale,
        country_name: this.getCountryName(countryFromLocale),
        is_west_africa: this.WEST_AFRICA_COUNTRIES.includes(countryFromLocale),
        source: 'locale',
      };
    }

    // Default: unknown
    return {
      country_code: null,
      country_name: null,
      is_west_africa: false,
      source: 'unknown',
    };
  }

  private extractCountryFromLocale(locale: string): string | null {
    // Parse "fr_CI", "fr-CI", "en_GH" etc.
    const parts = locale.split(/[_-]/);
    if (parts.length >= 2) {
      return parts[1].toUpperCase();
    }
    // French locale without country defaults to CI
    if (parts[0]?.toLowerCase() === 'fr') {
      return 'CI';
    }
    return null;
  }

  private getCountryName(code: string): string {
    const names: Record<string, string> = {
      CI: "Cote d'Ivoire",
      SN: 'Senegal',
      ML: 'Mali',
      BF: 'Burkina Faso',
      GN: 'Guinee',
      TG: 'Togo',
      BJ: 'Benin',
      NE: 'Niger',
      CM: 'Cameroun',
      GH: 'Ghana',
      FR: 'France',
      US: 'United States',
    };
    return names[code] || code;
  }
}
