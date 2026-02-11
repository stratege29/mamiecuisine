import { Injectable, UnauthorizedException, BadRequestException, ConflictException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { JwtService } from '@nestjs/jwt';
import { Repository } from 'typeorm';
import { Player } from '@database/entities';
import { LoginGuestDto, LoginSocialDto, LinkAccountDto } from './dto';

@Injectable()
export class AuthService {
  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    private readonly jwtService: JwtService,
  ) {}

  async loginGuest(dto: LoginGuestDto) {
    // Check if player with device_id already exists
    let player = await this.playerRepository.findOne({
      where: { device_id: dto.device_id },
    });

    if (!player) {
      // Create new guest player
      player = this.playerRepository.create({
        firebase_uid: `guest_${Date.now()}_${Math.random().toString(36).substring(7)}`,
        auth_provider: 'guest',
        device_id: dto.device_id,
        cauris_balance: parseInt(process.env.INITIAL_CAURIS_BALANCE || '500', 10),
        current_level: 1,
        last_login_at: new Date(),
      });

      await this.playerRepository.save(player);
    } else {
      // Update last login
      player.last_login_at = new Date();
      await this.playerRepository.save(player);
    }

    return {
      player: this.sanitizePlayer(player),
      token: this.generateToken(player),
    };
  }

  async loginSocial(dto: LoginSocialDto) {
    // TODO: Verify Firebase token
    // const decodedToken = await admin.auth().verifyIdToken(dto.firebase_token);

    let player = await this.playerRepository.findOne({
      where: { firebase_uid: dto.firebase_uid },
    });

    if (!player) {
      // Create new social player
      player = this.playerRepository.create({
        firebase_uid: dto.firebase_uid,
        auth_provider: dto.provider,
        display_name: dto.display_name,
        cauris_balance: parseInt(process.env.INITIAL_CAURIS_BALANCE || '500', 10),
        current_level: 1,
        last_login_at: new Date(),
      });

      await this.playerRepository.save(player);
    } else {
      // Update last login
      player.last_login_at = new Date();
      await this.playerRepository.save(player);
    }

    return {
      player: this.sanitizePlayer(player),
      token: this.generateToken(player),
    };
  }

  async linkAccount(playerId: string, dto: LinkAccountDto) {
    // TODO: Verify Firebase token
    // const decodedToken = await admin.auth().verifyIdToken(dto.firebase_token);

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    if (!player) {
      throw new UnauthorizedException('Player not found');
    }

    // Check if player is already linked to a social account
    if (player.auth_provider !== 'guest') {
      throw new BadRequestException('Account is already linked to a social provider');
    }

    // Check if the social account is already used by another player
    const existingPlayer = await this.playerRepository.findOne({
      where: { firebase_uid: dto.firebase_uid },
    });

    if (existingPlayer) {
      throw new ConflictException('This social account is already linked to another player');
    }

    // Link the account
    player.firebase_uid = dto.firebase_uid;
    player.auth_provider = dto.provider;
    if (dto.display_name) {
      player.display_name = dto.display_name;
    }

    await this.playerRepository.save(player);

    return {
      player: this.sanitizePlayer(player),
      token: this.generateToken(player),
    };
  }

  private sanitizePlayer(player: Player) {
    const { firebase_uid, device_id, last_ip, ...sanitized } = player;
    return sanitized;
  }

  private generateToken(player: Player): string {
    const payload = {
      sub: player.id,
      firebase_uid: player.firebase_uid,
      auth_provider: player.auth_provider,
    };

    return this.jwtService.sign(payload);
  }
}
