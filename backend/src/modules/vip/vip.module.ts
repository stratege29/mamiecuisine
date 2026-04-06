import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { ScheduleModule } from '@nestjs/schedule';
import { Player, Transaction, Inventory } from '@database/entities';
import { AnticheatModule } from '../anticheat/anticheat.module';
import { VipController } from './vip.controller';
import { VipService } from './vip.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory]),
    ScheduleModule.forRoot(),
    AnticheatModule, // for REDIS_CLIENT
  ],
  controllers: [VipController],
  providers: [VipService],
  exports: [VipService],
})
export class VipModule {}
