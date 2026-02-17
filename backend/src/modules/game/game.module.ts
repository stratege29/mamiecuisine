import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { GameSession, Player, LevelProgress, Transaction } from '@database/entities';
import { GameController } from './game.controller';
import { GameService } from './game.service';
import { AnticheatModule } from '../anticheat/anticheat.module';

@Module({
  imports: [
    TypeOrmModule.forFeature([GameSession, Player, LevelProgress, Transaction]),
    AnticheatModule,
  ],
  controllers: [GameController],
  providers: [GameService],
  exports: [GameService],
})
export class GameModule {}
