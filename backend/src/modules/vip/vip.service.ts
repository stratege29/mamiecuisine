import { Injectable, BadRequestException, NotFoundException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource } from 'typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import Redis from 'ioredis';
import { redisConfig } from '@config/redis.config';

@Injectable()
export class VipService {
  private readonly redis = new Redis(redisConfig());

  private readonly VIP_DAILY_BONUS = 100;
  private readonly LEGENDARIES = ['adjovan', 'kankankan', 'sel_du_village'];

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @InjectRepository(Inventory)
    private readonly inventoryRepository: Repository<Inventory>,
    private readonly dataSource: DataSource,
  ) {}

  async getStatus(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Auto-expire if VIP has lapsed
    if (player.is_vip && player.vip_expires_at && player.vip_expires_at < new Date()) {
      player.is_vip = false;
      await this.playerRepository.save(player);
    }

    const today = new Date();
    const todayStr = today.toISOString().split('T')[0];
    const weekStr = this.getISOWeek(today);

    const canClaimDaily = player.is_vip
      ? !(await this.redis.exists(`vip:daily:${playerId}:${todayStr}`))
      : false;

    const canClaimWeekly = player.is_vip
      ? !(await this.redis.exists(`vip:weekly:${playerId}:${weekStr}`))
      : false;

    return {
      is_vip: player.is_vip,
      expires_at: player.vip_expires_at,
      vip_platform: player.vip_platform,
      can_claim_daily: canClaimDaily,
      can_claim_weekly: canClaimWeekly,
      benefits: ['no_interstitials', 'daily_100_cauris', 'weekly_legendary', 'vip_badge'],
    };
  }

  async activateVip(playerId: string, days: number, platform: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    const now = new Date();

    if (player.is_vip && player.vip_expires_at && player.vip_expires_at > now) {
      // Extend from current expiry
      player.vip_expires_at = new Date(
        player.vip_expires_at.getTime() + days * 24 * 60 * 60 * 1000,
      );
    } else {
      // New VIP subscription
      player.vip_started_at = now;
      player.vip_expires_at = new Date(now.getTime() + days * 24 * 60 * 60 * 1000);
    }

    player.is_vip = true;
    player.vip_platform = platform;
    await this.playerRepository.save(player);

    // Cache VIP status in Redis
    await this.redis.set(
      `vip:status:${playerId}`,
      JSON.stringify({ is_vip: true, expires_at: player.vip_expires_at }),
      'EX',
      days * 86400,
    );

    return {
      is_vip: player.is_vip,
      vip_started_at: player.vip_started_at,
      vip_expires_at: player.vip_expires_at,
      vip_platform: player.vip_platform,
    };
  }

  async claimDailyBonus(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    if (!player.is_vip) {
      throw new BadRequestException('Player is not a VIP member');
    }

    // Auto-expire if VIP has lapsed
    if (player.vip_expires_at && player.vip_expires_at < new Date()) {
      player.is_vip = false;
      await this.playerRepository.save(player);
      throw new BadRequestException('VIP subscription has expired');
    }

    const todayStr = new Date().toISOString().split('T')[0];
    const redisKey = `vip:daily:${playerId}:${todayStr}`;

    const alreadyClaimed = await this.redis.exists(redisKey);
    if (alreadyClaimed) {
      throw new BadRequestException('Already claimed today');
    }

    const result = await this.dataSource.transaction(async (manager) => {
      player.cauris_balance += this.VIP_DAILY_BONUS;
      await manager.save(Player, player);

      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'vip_daily_bonus',
        amount: this.VIP_DAILY_BONUS,
        balance_after: player.cauris_balance,
        description: 'VIP daily bonus',
      });
      await manager.save(Transaction, transaction);

      await this.redis.set(redisKey, '1', 'EX', 86400);

      return {
        success: true,
        cauris_earned: this.VIP_DAILY_BONUS,
        new_balance: player.cauris_balance,
      };
    });

    return result;
  }

  async claimWeeklyLegendary(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    if (!player.is_vip) {
      throw new BadRequestException('Player is not a VIP member');
    }

    // Auto-expire if VIP has lapsed
    if (player.vip_expires_at && player.vip_expires_at < new Date()) {
      player.is_vip = false;
      await this.playerRepository.save(player);
      throw new BadRequestException('VIP subscription has expired');
    }

    const weekStr = this.getISOWeek(new Date());
    const redisKey = `vip:weekly:${playerId}:${weekStr}`;

    const alreadyClaimed = await this.redis.exists(redisKey);
    if (alreadyClaimed) {
      throw new BadRequestException('Already claimed this week');
    }

    const legendaryName =
      this.LEGENDARIES[Math.floor(Math.random() * this.LEGENDARIES.length)];

    const result = await this.dataSource.transaction(async (manager) => {
      // Find or create inventory
      let inventory = await manager.findOne(Inventory, {
        where: { player_id: playerId },
      });

      if (!inventory) {
        inventory = manager.create(Inventory, { player_id: playerId });
      }

      inventory[legendaryName] = (inventory[legendaryName] || 0) + 1;
      await manager.save(Inventory, inventory);

      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'vip_purchase',
        amount: 0,
        balance_after: player.cauris_balance,
        description: `VIP weekly legendary reward: ${legendaryName}`,
        metadata: {
          legendary_name: legendaryName,
          source: 'vip_weekly_reward',
          week: weekStr,
        },
      });
      await manager.save(Transaction, transaction);

      await this.redis.set(redisKey, '1', 'EX', 7 * 86400);

      return {
        success: true,
        legendary_granted: legendaryName,
        new_count: inventory[legendaryName],
      };
    });

    return result;
  }

  async isVip(playerId: string): Promise<boolean> {
    // Try Redis cache first
    const cached = await this.redis.get(`vip:status:${playerId}`);
    if (cached) {
      const data = JSON.parse(cached);
      if (data.is_vip && new Date(data.expires_at) > new Date()) {
        return true;
      }
    }

    // Fallback to DB
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
      select: ['id', 'is_vip', 'vip_expires_at'],
    });

    if (!player) {
      return false;
    }

    if (player.is_vip && player.vip_expires_at && player.vip_expires_at > new Date()) {
      return true;
    }

    return false;
  }

  private getISOWeek(date: Date): string {
    const d = new Date(date);
    d.setHours(0, 0, 0, 0);
    d.setDate(d.getDate() + 3 - ((d.getDay() + 6) % 7));
    const week1 = new Date(d.getFullYear(), 0, 4);
    const weekNum =
      1 +
      Math.round(
        ((d.getTime() - week1.getTime()) / 86400000 - 3 + ((week1.getDay() + 6) % 7)) / 7,
      );
    return `${d.getFullYear()}-W${weekNum.toString().padStart(2, '0')}`;
  }
}
