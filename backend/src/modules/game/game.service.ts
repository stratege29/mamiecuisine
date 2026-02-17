import { Injectable, NotFoundException, BadRequestException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository } from 'typeorm';
import { GameSession, Player, LevelProgress, Transaction } from '@database/entities';
import { StartGameDto, EndGameDto, EndMamieDto, GameStatus } from './dto';
import { AnticheatService } from '../anticheat/anticheat.service';

@Injectable()
export class GameService {
  private readonly MAMIE_VICTORY_REWARD = 100;

  constructor(
    @InjectRepository(GameSession)
    private readonly gameSessionRepository: Repository<GameSession>,
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(LevelProgress)
    private readonly levelProgressRepository: Repository<LevelProgress>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    private readonly anticheatService: AnticheatService,
  ) {}

  async startGame(playerId: string, dto: StartGameDto) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Check if player has unlocked this level
    if (dto.level_number > player.current_level) {
      throw new BadRequestException('Level not unlocked');
    }

    // Create new game session
    const session = this.gameSessionRepository.create({
      player_id: playerId,
      level_number: dto.level_number,
      stage: 'market',
      status: 'in_progress',
      started_at: new Date(),
    });

    await this.gameSessionRepository.save(session);

    return {
      session_id: session.id,
      level_number: session.level_number,
      started_at: session.started_at,
    };
  }

  async endGame(playerId: string, dto: EndGameDto) {
    // Anti-cheat validation
    const anticheatResult = await this.anticheatService.validateEndGame(playerId, dto);
    if (!anticheatResult.valid) {
      throw new BadRequestException({
        message: 'Anti-cheat validation failed',
        reasons: anticheatResult.reasons,
      });
    }

    const session = await this.gameSessionRepository.findOne({
      where: { id: dto.session_id, player_id: playerId },
    });

    if (!session) {
      throw new NotFoundException('Game session not found');
    }

    if (session.status !== 'in_progress') {
      throw new BadRequestException('Game session already ended');
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Update session
    session.status = dto.status;
    session.kitchen_score = dto.kitchen_score;
    session.stars_earned = dto.stars_earned;
    session.dishes_produced = dto.dishes_produced;
    session.ingredients_collected = dto.ingredients_collected || {};
    session.market_budget_spent = dto.market_budget_spent || 0;
    session.completed_at = new Date();
    session.duration_seconds = dto.duration_seconds || 0;

    await this.gameSessionRepository.save(session);

    let caurisEarned = 0;

    // If game completed, update player stats and level progress
    if (dto.status === GameStatus.COMPLETED) {
      // Update player stats
      player.games_played += 1;
      player.games_won += 1;
      player.total_score += dto.kitchen_score;
      player.total_stars += dto.stars_earned;

      // Calculate cauris reward based on stars
      caurisEarned = this.calculateCaurisReward(dto.stars_earned);
      player.cauris_balance += caurisEarned;

      // Update level progress
      let levelProgress = await this.levelProgressRepository.findOne({
        where: { player_id: playerId, level_number: session.level_number },
      });

      if (!levelProgress) {
        levelProgress = this.levelProgressRepository.create({
          player_id: playerId,
          level_number: session.level_number,
          stars_earned: dto.stars_earned,
          best_score: dto.kitchen_score,
          times_played: 1,
          times_completed: 1,
          is_unlocked: true,
          first_completed_at: new Date(),
        });
      } else {
        levelProgress.times_played += 1;
        levelProgress.times_completed += 1;
        if (dto.stars_earned > levelProgress.stars_earned) {
          levelProgress.stars_earned = dto.stars_earned;
        }
        if (dto.kitchen_score > levelProgress.best_score) {
          levelProgress.best_score = dto.kitchen_score;
        }
      }

      levelProgress.last_played_at = new Date();
      await this.levelProgressRepository.save(levelProgress);

      // Unlock next level if player earned at least 1 star
      if (dto.stars_earned >= 1 && session.level_number === player.current_level) {
        player.current_level += 1;
      }

      await this.playerRepository.save(player);

      // Create transaction for cauris reward
      if (caurisEarned > 0) {
        const transaction = this.transactionRepository.create({
          player_id: playerId,
          type: 'level_reward',
          amount: caurisEarned,
          balance_after: player.cauris_balance,
          description: `Level ${session.level_number} completion - ${dto.stars_earned} stars`,
          metadata: {
            level_number: session.level_number,
            stars_earned: dto.stars_earned,
            score: dto.kitchen_score,
          },
        });

        await this.transactionRepository.save(transaction);
      }
    } else {
      // Game failed or abandoned
      player.games_played += 1;
      await this.playerRepository.save(player);
    }

    return {
      session_id: session.id,
      status: session.status,
      stars_earned: dto.stars_earned,
      kitchen_score: dto.kitchen_score,
      cauris_earned: caurisEarned,
      new_balance: player.cauris_balance,
      next_level_unlocked: session.level_number < player.current_level,
    };
  }

  async endMamie(playerId: string, dto: EndMamieDto) {
    const session = await this.gameSessionRepository.findOne({
      where: { id: dto.session_id, player_id: playerId },
    });

    if (!session) {
      throw new NotFoundException('Game session not found');
    }

    if (session.status !== 'in_progress') {
      throw new BadRequestException('Game session already ended');
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    // Update session with mamie data
    session.stage = 'mamie';
    session.status = dto.status;
    session.completed_at = new Date();
    session.duration_seconds = dto.duration_seconds;

    await this.gameSessionRepository.save(session);

    let caurisEarned = 0;

    if (dto.status === GameStatus.COMPLETED) {
      // Grant mamie victory reward
      caurisEarned = this.MAMIE_VICTORY_REWARD;
      player.cauris_balance += caurisEarned;
      await this.playerRepository.save(player);

      // Create transaction for mamie reward
      const transaction = this.transactionRepository.create({
        player_id: playerId,
        type: 'mamie_reward',
        amount: caurisEarned,
        balance_after: player.cauris_balance,
        description: `Mamie challenge completed - Level ${session.level_number}`,
        metadata: {
          level_number: session.level_number,
          mamie_score: dto.mamie_score,
          mamie_stars: dto.mamie_stars,
          constraint_type: dto.constraint_type,
        },
      });

      await this.transactionRepository.save(transaction);
    }

    return {
      session_id: session.id,
      status: session.status,
      mamie_score: dto.mamie_score,
      mamie_stars: dto.mamie_stars,
      cauris_earned: caurisEarned,
      new_balance: player.cauris_balance,
    };
  }

  private calculateCaurisReward(stars: number): number {
    // Reward: 50 cauris per star
    return stars * 50;
  }
}
