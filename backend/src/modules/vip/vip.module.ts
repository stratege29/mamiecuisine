import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { VipController } from './vip.controller';
import { VipService } from './vip.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory]),
  ],
  controllers: [VipController],
  providers: [VipService],
  exports: [VipService],
})
export class VipModule {}
