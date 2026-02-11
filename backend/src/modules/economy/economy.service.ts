import { Injectable, NotFoundException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository } from 'typeorm';
import { Player, Transaction } from '@database/entities';

@Injectable()
export class EconomyService {
  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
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
}
