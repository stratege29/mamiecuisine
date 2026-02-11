import { Injectable, NotFoundException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository } from 'typeorm';
import { Player } from '@database/entities';
import { UpdateProfileDto } from './dto';

@Injectable()
export class PlayerService {
  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
  ) {}

  async getProfile(playerId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    return this.sanitizePlayer(player);
  }

  async updateProfile(playerId: string, dto: UpdateProfileDto) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new NotFoundException('Player not found');
    }

    if (dto.display_name !== undefined) {
      player.display_name = dto.display_name;
    }

    if (dto.avatar_id !== undefined) {
      player.avatar_id = dto.avatar_id;
    }

    await this.playerRepository.save(player);

    return this.sanitizePlayer(player);
  }

  private sanitizePlayer(player: Player) {
    const { firebase_uid, device_id, last_ip, ...sanitized } = player;
    return sanitized;
  }
}
