import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { CinetPayTransaction } from '@database/entities/cinetpay-transaction.entity';
import { CinetPayController } from './cinetpay.controller';
import { CinetPayService } from './cinetpay.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory, CinetPayTransaction]),
  ],
  controllers: [CinetPayController],
  providers: [CinetPayService],
  exports: [CinetPayService],
})
export class CinetPayModule {}
