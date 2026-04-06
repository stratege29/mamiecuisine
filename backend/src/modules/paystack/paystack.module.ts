import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { PaystackTransaction } from '@database/entities/paystack-transaction.entity';
import { AnticheatModule } from '../anticheat/anticheat.module';
import { PaystackController } from './paystack.controller';
import { PaystackService } from './paystack.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([Player, Transaction, Inventory, PaystackTransaction]),
    AnticheatModule, // for REDIS_CLIENT
  ],
  controllers: [PaystackController],
  providers: [PaystackService],
  exports: [PaystackService],
})
export class PaystackModule {}
