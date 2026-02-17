import {
  Injectable,
  BadRequestException,
  NotFoundException,
  Logger,
} from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource } from 'typeorm';
import { ConfigService } from '@nestjs/config';
import { Player, Transaction, Inventory } from '@database/entities';
import { CinetPayTransaction } from '@database/entities/cinetpay-transaction.entity';
import Redis from 'ioredis';
import { redisConfig } from '@config/redis.config';
import axios from 'axios';
import { randomUUID } from 'crypto';
import { InitiatePaymentDto } from './dto';

@Injectable()
export class CinetPayService {
  private readonly logger = new Logger(CinetPayService.name);
  private readonly redis: Redis;

  private readonly CINETPAY_PRODUCTS: Record<
    string,
    { amount_xof: number; cauris: number; vip_days?: number; items?: Record<string, number> }
  > = {
    cauris_500: { amount_xof: 500, cauris: 500 },
    cauris_2000: { amount_xof: 1500, cauris: 2000 },
    cauris_5000: { amount_xof: 2500, cauris: 5000 },
    power_pack: {
      amount_xof: 1000,
      cauris: 200,
      items: { pousse_pousse: 3, allume_feu: 3, melangeur: 2 },
    },
    vip_monthly: { amount_xof: 2000, cauris: 0, vip_days: 30 },
  };

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @InjectRepository(Inventory)
    private readonly inventoryRepository: Repository<Inventory>,
    @InjectRepository(CinetPayTransaction)
    private readonly cinetpayTransactionRepository: Repository<CinetPayTransaction>,
    private readonly configService: ConfigService,
    private readonly dataSource: DataSource,
  ) {
    this.redis = new Redis(redisConfig());
  }

  getAvailableMethods() {
    return [
      { id: 'orange_money', name: 'Orange Money', icon: 'orange' },
      { id: 'mtn_momo', name: 'MTN MoMo', icon: 'mtn' },
      { id: 'wave', name: 'Wave', icon: 'wave' },
    ];
  }

  getProducts() {
    return Object.entries(this.CINETPAY_PRODUCTS).map(([id, product]) => ({
      id,
      amount_xof: product.amount_xof,
      cauris: product.cauris,
      vip_days: product.vip_days || null,
      items: product.items || null,
    }));
  }

  async initiatePayment(playerId: string, dto: InitiatePaymentDto) {
    const product = this.CINETPAY_PRODUCTS[dto.product_id];
    if (!product) {
      throw new BadRequestException(`Unknown product: ${dto.product_id}`);
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });
    if (!player) {
      throw new NotFoundException('Player not found');
    }

    const transaction_id = `MC-${Date.now()}-${randomUUID().slice(0, 8)}`;

    // Create pending CinetPay transaction
    const cinetpayTx = this.cinetpayTransactionRepository.create({
      player_id: playerId,
      transaction_id,
      product_id: dto.product_id,
      amount_xof: product.amount_xof,
      cauris_amount: product.cauris,
      payment_method: dto.payment_method,
      status: 'pending',
    });
    await this.cinetpayTransactionRepository.save(cinetpayTx);

    const apikey = this.configService.get<string>('CINETPAY_API_KEY');
    const site_id = this.configService.get<string>('CINETPAY_SITE_ID');
    const notify_url = this.configService.get<string>('CINETPAY_NOTIFY_URL');
    const return_url = this.configService.get<string>('CINETPAY_RETURN_URL');

    try {
      const response = await axios.post(
        'https://api-checkout.cinetpay.com/v2/payment',
        {
          apikey,
          site_id,
          transaction_id,
          amount: product.amount_xof,
          currency: 'XOF',
          description: `Achat ${product.cauris} cauris - Mamie Cuisine`,
          notify_url,
          return_url,
          channels: 'ALL',
          customer_phone_number: dto.phone_number || '',
          metadata: JSON.stringify({
            player_id: playerId,
            product_id: dto.product_id,
          }),
        },
      );

      // Cache pending transaction in Redis with 10min TTL
      await this.redis.set(
        `cinetpay:pending:${transaction_id}`,
        playerId,
        'EX',
        600,
      );

      this.logger.log(
        `Payment initiated: ${transaction_id} for player ${playerId}, product ${dto.product_id}`,
      );

      return {
        transaction_id,
        payment_url: response.data.data.payment_url,
        status: 'pending',
      };
    } catch (error) {
      // Update transaction to failed
      cinetpayTx.status = 'failed';
      cinetpayTx.webhook_data = {
        error: error?.response?.data || error.message,
      };
      await this.cinetpayTransactionRepository.save(cinetpayTx);

      this.logger.error(
        `CinetPay API call failed for ${transaction_id}: ${error.message}`,
      );
      throw new BadRequestException(
        'Payment initiation failed. Please try again.',
      );
    }
  }

  async handleWebhook(body: Record<string, any>) {
    const cpm_trans_id = body.cpm_trans_id;
    if (!cpm_trans_id) {
      this.logger.warn('Webhook received without cpm_trans_id');
      return { status: 'ok' };
    }

    const apikey = this.configService.get<string>('CINETPAY_API_KEY');
    const site_id = this.configService.get<string>('CINETPAY_SITE_ID');

    // Verify payment with CinetPay
    let verification: any;
    try {
      const verifyResponse = await axios.post(
        'https://api-checkout.cinetpay.com/v2/payment/check',
        {
          apikey,
          site_id,
          transaction_id: cpm_trans_id,
        },
      );
      verification = verifyResponse.data;
    } catch (error) {
      this.logger.error(
        `CinetPay verification failed for ${cpm_trans_id}: ${error.message}`,
      );
      return { status: 'ok' };
    }

    // Find the CinetPay transaction
    const cinetpayTx = await this.cinetpayTransactionRepository.findOne({
      where: { transaction_id: cpm_trans_id },
    });

    if (!cinetpayTx) {
      this.logger.warn(`Unknown transaction_id from webhook: ${cpm_trans_id}`);
      return { status: 'ok' };
    }

    // Already processed
    if (cinetpayTx.status === 'completed' || cinetpayTx.status === 'failed') {
      this.logger.log(
        `Transaction ${cpm_trans_id} already processed as ${cinetpayTx.status}`,
      );
      return { status: 'ok' };
    }

    // Store webhook data
    cinetpayTx.webhook_data = verification;

    const paymentStatus = verification?.data?.status;

    if (paymentStatus === '00') {
      // Payment successful - credit player
      const product = this.CINETPAY_PRODUCTS[cinetpayTx.product_id];
      if (!product) {
        this.logger.error(
          `Unknown product_id ${cinetpayTx.product_id} for transaction ${cpm_trans_id}`,
        );
        cinetpayTx.status = 'failed';
        await this.cinetpayTransactionRepository.save(cinetpayTx);
        return { status: 'ok' };
      }

      try {
        await this.dataSource.transaction(async (manager) => {
          const player = await manager.findOne(Player, {
            where: { id: cinetpayTx.player_id },
          });

          if (!player) {
            throw new Error(`Player ${cinetpayTx.player_id} not found`);
          }

          // Credit cauris
          if (product.cauris > 0) {
            player.cauris_balance += product.cauris;
            await manager.save(Player, player);
          }

          // Grant items if applicable
          if (product.items) {
            let inventory = await manager.findOne(Inventory, {
              where: { player_id: cinetpayTx.player_id },
            });

            if (!inventory) {
              inventory = manager.create(Inventory, {
                player_id: cinetpayTx.player_id,
              });
            }

            for (const [itemName, quantity] of Object.entries(product.items)) {
              inventory[itemName] = (inventory[itemName] || 0) + quantity;
            }
            await manager.save(Inventory, inventory);
          }

          // Grant VIP if applicable
          if (product.vip_days) {
            player.is_vip = true;
            player.vip_platform = 'cinetpay';
            player.vip_started_at = new Date();
            player.vip_expires_at = new Date(
              Date.now() + product.vip_days * 24 * 60 * 60 * 1000,
            );
            await manager.save(Player, player);
          }

          // Log transaction
          const transactionType = product.vip_days
            ? 'vip_purchase'
            : product.items
              ? 'mobile_money_purchase'
              : 'cauris_pack_purchase';

          const transaction = manager.create(Transaction, {
            player_id: cinetpayTx.player_id,
            type: transactionType,
            amount: product.cauris,
            balance_after: player.cauris_balance,
            description: `CinetPay - ${cinetpayTx.product_id} (${product.amount_xof} XOF)`,
            metadata: {
              cinetpay_transaction_id: cpm_trans_id,
              product_id: cinetpayTx.product_id,
              payment_method: cinetpayTx.payment_method,
              amount_xof: product.amount_xof,
              vip_days: product.vip_days || null,
              items: product.items || null,
            },
          });
          await manager.save(Transaction, transaction);

          // Update CinetPay transaction
          cinetpayTx.status = 'completed';
          await manager.save(CinetPayTransaction, cinetpayTx);
        });

        this.logger.log(
          `Payment completed: ${cpm_trans_id}, credited ${product.cauris} cauris to player ${cinetpayTx.player_id}`,
        );

        // Clean up Redis cache
        await this.redis.del(`cinetpay:pending:${cpm_trans_id}`);
      } catch (error) {
        this.logger.error(
          `Failed to process payment ${cpm_trans_id}: ${error.message}`,
        );
        cinetpayTx.status = 'failed';
        cinetpayTx.webhook_data = {
          ...cinetpayTx.webhook_data,
          processing_error: error.message,
        };
        await this.cinetpayTransactionRepository.save(cinetpayTx);
      }
    } else {
      // Payment failed or cancelled
      cinetpayTx.status = 'failed';
      await this.cinetpayTransactionRepository.save(cinetpayTx);
      this.logger.log(
        `Payment failed: ${cpm_trans_id}, status: ${paymentStatus}`,
      );

      // Clean up Redis cache
      await this.redis.del(`cinetpay:pending:${cpm_trans_id}`);
    }

    return { status: 'ok' };
  }

  async checkStatus(playerId: string, transactionId: string) {
    const cinetpayTx = await this.cinetpayTransactionRepository.findOne({
      where: { transaction_id: transactionId, player_id: playerId },
    });

    if (!cinetpayTx) {
      throw new NotFoundException('Transaction not found');
    }

    const result: Record<string, any> = {
      transaction_id: cinetpayTx.transaction_id,
      product_id: cinetpayTx.product_id,
      amount_xof: cinetpayTx.amount_xof,
      payment_method: cinetpayTx.payment_method,
      status: cinetpayTx.status,
      created_at: cinetpayTx.created_at,
    };

    if (cinetpayTx.status === 'completed') {
      result.cauris_granted = cinetpayTx.cauris_amount;

      const player = await this.playerRepository.findOne({
        where: { id: playerId },
        select: ['id', 'cauris_balance'],
      });
      if (player) {
        result.new_balance = player.cauris_balance;
      }
    }

    return result;
  }
}
