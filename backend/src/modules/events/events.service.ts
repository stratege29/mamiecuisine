import { Injectable, NotFoundException, BadRequestException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, LessThanOrEqual, MoreThanOrEqual, MoreThan, DataSource } from 'typeorm';
import { EventConfig, EventProgress, Player, Transaction } from '@database/entities';
import { ClaimEventDto } from './dto/claim-event.dto';
import { CreateEventDto } from './dto/create-event.dto';
import { UpdateEventDto } from './dto/update-event.dto';
import { createEventFromTemplate } from './event-templates';

@Injectable()
export class EventsService {
  constructor(
    @InjectRepository(EventConfig)
    private readonly eventConfigRepository: Repository<EventConfig>,
    @InjectRepository(EventProgress)
    private readonly eventProgressRepository: Repository<EventProgress>,
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    private readonly dataSource: DataSource,
  ) {}

  async getActiveEvents(playerId: string) {
    const now = new Date();

    const activeEvents = await this.eventConfigRepository.find({
      where: {
        is_active: true,
        start_date: LessThanOrEqual(now),
        end_date: MoreThanOrEqual(now),
      },
    });

    const result = [];

    for (const event of activeEvents) {
      let progress = await this.eventProgressRepository.findOne({
        where: { player_id: playerId, event_id: event.id },
      });

      if (!progress) {
        progress = this.eventProgressRepository.create({
          player_id: playerId,
          event_id: event.id,
          progress_value: 0,
          claimed_rewards: [],
        });
        await this.eventProgressRepository.save(progress);
      }

      result.push({
        event: {
          id: event.id,
          event_key: event.event_key,
          title: event.title,
          description: event.description,
          start_date: event.start_date,
          end_date: event.end_date,
          rewards: event.rewards,
        },
        progress: {
          progress_value: progress.progress_value,
          claimed_rewards: progress.claimed_rewards,
        },
      });
    }

    return { events: result };
  }

  async claimReward(playerId: string, dto: ClaimEventDto) {
    const now = new Date();

    const event = await this.eventConfigRepository.findOne({
      where: { id: dto.event_id },
    });

    if (!event) {
      throw new NotFoundException('Event not found');
    }

    if (!event.is_active || event.start_date > now || event.end_date < now) {
      throw new BadRequestException('Event is not active');
    }

    // Validate reward index
    if (dto.reward_index < 0 || dto.reward_index >= event.rewards.length) {
      throw new BadRequestException('Invalid reward index');
    }

    const progress = await this.eventProgressRepository.findOne({
      where: { player_id: playerId, event_id: dto.event_id },
    });

    if (!progress) {
      throw new BadRequestException('No progress found for this event');
    }

    // Check if already claimed
    if (progress.claimed_rewards.includes(dto.reward_index)) {
      throw new BadRequestException('Reward already claimed');
    }

    // Check if player has enough progress
    const reward = event.rewards[dto.reward_index];
    if (progress.progress_value < reward.day) {
      throw new BadRequestException(
        `Insufficient progress. Need ${reward.day}, have ${progress.progress_value}`,
      );
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Claim reward in a transaction
    const result = await this.dataSource.transaction(async (manager) => {
      // Credit cauris
      player.cauris_balance += reward.cauris;
      await manager.save(Player, player);

      // Mark reward as claimed
      progress.claimed_rewards = [...progress.claimed_rewards, dto.reward_index];
      await manager.save(EventProgress, progress);

      // Create transaction record
      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: 'event_reward',
        amount: reward.cauris,
        balance_after: player.cauris_balance,
        description: `Event reward: ${event.title} - Day ${reward.day}`,
        metadata: {
          event_id: event.id,
          event_key: event.event_key,
          reward_index: dto.reward_index,
          reward_day: reward.day,
          item: reward.item || null,
        },
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        cauris_earned: reward.cauris,
        item: reward.item || null,
        new_balance: player.cauris_balance,
      };
    });

    return result;
  }

  // ─── Admin Methods (Sprint 18) ───────────────────────────────────────

  /**
   * Creates a new seasonal event.
   */
  async createEvent(dto: CreateEventDto) {
    const existing = await this.eventConfigRepository.findOne({
      where: { event_key: dto.event_key },
    });

    if (existing) {
      throw new BadRequestException(`Event with key '${dto.event_key}' already exists`);
    }

    const event = this.eventConfigRepository.create({
      event_key: dto.event_key,
      title: dto.title,
      description: dto.description,
      start_date: new Date(dto.start_date),
      end_date: new Date(dto.end_date),
      rewards: dto.rewards,
      is_active: dto.is_active !== undefined ? dto.is_active : true,
    });

    const saved = await this.eventConfigRepository.save(event);

    return {
      id: saved.id,
      event_key: saved.event_key,
      title: saved.title,
      description: saved.description,
      start_date: saved.start_date,
      end_date: saved.end_date,
      rewards: saved.rewards,
      is_active: saved.is_active,
    };
  }

  /**
   * Updates an existing event by ID.
   */
  async updateEvent(id: string, dto: UpdateEventDto) {
    const event = await this.eventConfigRepository.findOne({
      where: { id },
    });

    if (!event) {
      throw new NotFoundException(`Event with id '${id}' not found`);
    }

    // Check event_key uniqueness if being changed
    if (dto.event_key && dto.event_key !== event.event_key) {
      const duplicate = await this.eventConfigRepository.findOne({
        where: { event_key: dto.event_key },
      });
      if (duplicate) {
        throw new BadRequestException(`Event with key '${dto.event_key}' already exists`);
      }
    }

    // Apply updates
    if (dto.event_key !== undefined) event.event_key = dto.event_key;
    if (dto.title !== undefined) event.title = dto.title;
    if (dto.description !== undefined) event.description = dto.description;
    if (dto.start_date !== undefined) event.start_date = new Date(dto.start_date);
    if (dto.end_date !== undefined) event.end_date = new Date(dto.end_date);
    if (dto.rewards !== undefined) event.rewards = dto.rewards;
    if (dto.is_active !== undefined) event.is_active = dto.is_active;

    const saved = await this.eventConfigRepository.save(event);

    return {
      id: saved.id,
      event_key: saved.event_key,
      title: saved.title,
      description: saved.description,
      start_date: saved.start_date,
      end_date: saved.end_date,
      rewards: saved.rewards,
      is_active: saved.is_active,
    };
  }

  /**
   * Soft-deletes an event by deactivating it, then removes it.
   */
  async deleteEvent(id: string) {
    const event = await this.eventConfigRepository.findOne({
      where: { id },
    });

    if (!event) {
      throw new NotFoundException(`Event with id '${id}' not found`);
    }

    await this.eventConfigRepository.remove(event);

    return { deleted: true, event_key: event.event_key };
  }

  /**
   * Returns events expiring within the given hours threshold.
   * Useful for admin dashboards and automated notifications.
   */
  async getExpiringSoonEvents(hoursThreshold: number) {
    const now = new Date();
    const thresholdDate = new Date(now.getTime() + hoursThreshold * 60 * 60 * 1000);

    const events = await this.eventConfigRepository.find({
      where: {
        is_active: true,
        end_date: MoreThan(now),
      },
    });

    // Filter to only those expiring before the threshold
    const expiring = events.filter(
      (e) => e.end_date <= thresholdDate,
    );

    return {
      count: expiring.length,
      events: expiring.map((e) => ({
        id: e.id,
        event_key: e.event_key,
        title: e.title,
        end_date: e.end_date,
        hours_remaining: Math.round(
          (e.end_date.getTime() - now.getTime()) / (1000 * 60 * 60),
        ),
      })),
    };
  }

  /**
   * Creates a new event from a predefined template.
   * Templates are defined in event-templates.ts.
   */
  async createFromTemplate(
    templateKey: string,
    overrides: Partial<CreateEventDto> & { dish_name?: string; target?: number } = {},
  ) {
    const dto = createEventFromTemplate(templateKey, overrides);
    return this.createEvent(dto);
  }
}
