import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { Player, Transaction, Inventory, DailyReward, AdRewardToken } from '@database/entities';
import { EconomyController } from './economy.controller';
import { EconomyService } from './economy.service';
import { AnticheatModule } from '../anticheat/anticheat.module';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory, DailyReward, AdRewardToken]),
    AnticheatModule,
  ],
  controllers: [EconomyController],
  providers: [EconomyService],
  exports: [EconomyService],
})
export class EconomyModule {}
