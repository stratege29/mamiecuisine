import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { IapReceipt } from '@database/entities/iap-receipt.entity';
import { IapController } from './iap.controller';
import { IapService } from './iap.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory, IapReceipt]),
  ],
  controllers: [IapController],
  providers: [IapService],
  exports: [IapService],
})
export class IapModule {}
