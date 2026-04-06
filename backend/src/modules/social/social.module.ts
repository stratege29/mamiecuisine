import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import {
  Player,
  Friendship,
  LifeGift,
  Transaction,
} from '@database/entities';
import { AnticheatModule } from '../anticheat/anticheat.module';
import { NotificationModule } from '../notification/notification.module';
import { SocialController } from './social.controller';
import { SocialPublicController } from './social-public.controller';
import { SocialService } from './social.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Friendship, LifeGift, Transaction]),
    AnticheatModule, // for REDIS_CLIENT
    NotificationModule,
  ],
  controllers: [SocialController, SocialPublicController],
  providers: [SocialService],
  exports: [SocialService],
})
export class SocialModule {}
