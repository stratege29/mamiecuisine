import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { SuspiciousActivity, GameSession, Player } from '@database/entities';
import { AnticheatService } from './anticheat.service';
import { RedisProvider, REDIS_CLIENT } from './redis.provider';

@Module({
  imports: [TypeOrmModule.forFeature([SuspiciousActivity, GameSession, Player])],
  providers: [AnticheatService, RedisProvider],
  exports: [AnticheatService, REDIS_CLIENT],
})
export class AnticheatModule {}
