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
import { PaystackTransaction } from '@database/entities/paystack-transaction.entity';
import { Inject } from '@nestjs/common';
import { REDIS_CLIENT } from '../anticheat/redis.provider';
import Redis from 'ioredis';
import axios from 'axios';
import { randomUUID } from 'crypto';
import { InitiatePaymentDto } from './dto';

@Injectable()
export class PaystackService {
  private readonly logger = new Logger(PaystackService.name);
  private readonly PAYSTACK_BASE_URL = 'https://api.paystack.co';

  private readonly PAYSTACK_PRODUCTS: Record<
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

  // Paystack uses pesewas/kobo. For XOF, amount is in the smallest unit.
  private readonly XOF_MULTIPLIER = 1; // Paystack XOF is already in francs

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @InjectRepository(Inventory)
    private readonly inventoryRepository: Repository<Inventory>,
    @InjectRepository(PaystackTransaction)
    private readonly paystackTransactionRepository: Repository<PaystackTransaction>,
    private readonly configService: ConfigService,
    private readonly dataSource: DataSource,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
  ) {}

  private get secretKey(): string {
    return this.configService.get<string>('PAYSTACK_SECRET_KEY') || '';
  }

  private get publicKey(): string {
    return this.configService.get<string>('PAYSTACK_PUBLIC_KEY') || '';
  }

  private authHeaders() {
    return {
      Authorization: `Bearer ${this.secretKey}`,
      'Content-Type': 'application/json',
    };
  }

  getAvailableMethods(countryCode?: string) {
    // Mobile money channels available in West Africa
    const methods = [
      { id: 'mobile_money', name: 'Mobile Money', icon: 'mobile_money', channels: ['mobile_money'] },
      { id: 'bank_transfer', name: 'Virement bancaire', icon: 'bank', channels: ['bank_transfer'] },
      { id: 'card', name: 'Carte bancaire', icon: 'card', channels: ['card'] },
    ];

    // In CI/Senegal/Mali/Burkina, prioritize mobile money
    const westAfricaCodes = ['CI', 'SN', 'ML', 'BF', 'GN', 'TG', 'BJ', 'NE', 'CM'];
    if (countryCode && westAfricaCodes.includes(countryCode.toUpperCase())) {
      // Mobile money first
      return methods;
    }

    // Outside West Africa, card first
    return [methods[2], methods[1], methods[0]];
  }

  getProducts() {
    return Object.entries(this.PAYSTACK_PRODUCTS).map(([id, product]) => ({
      id,
      amount_xof: product.amount_xof,
      cauris: product.cauris,
      vip_days: product.vip_days || null,
      items: product.items || null,
    }));
  }

  async initiatePayment(playerId: string, dto: InitiatePaymentDto) {
    const product = this.PAYSTACK_PRODUCTS[dto.product_id];
    if (!product) {
      throw new BadRequestException(`Unknown product: ${dto.product_id}`);
    }

    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });
    if (!player) {
      throw new NotFoundException('Player not found');
    }

    const reference = `MC-${Date.now()}-${randomUUID().slice(0, 8)}`;

    // Create pending transaction record
    const paystackTx = this.paystackTransactionRepository.create({
      player_id: playerId,
      reference,
      product_id: dto.product_id,
      amount_xof: product.amount_xof,
      cauris_amount: product.cauris,
      payment_channel: dto.payment_channel || 'mobile_money',
      status: 'pending',
    });
    await this.paystackTransactionRepository.save(paystackTx);

    const callbackUrl = this.configService.get<string>('PAYSTACK_CALLBACK_URL') || '';
    const webhookMetadata = {
      player_id: playerId,
      product_id: dto.product_id,
      custom_fields: [
        { display_name: 'Joueur', variable_name: 'player_id', value: playerId },
        { display_name: 'Produit', variable_name: 'product_id', value: dto.product_id },
      ],
    };

    // Map payment channel to Paystack channels
    const channels = this.mapChannels(dto.payment_channel);

    try {
      const response = await axios.post(
        `${this.PAYSTACK_BASE_URL}/transaction/initialize`,
        {
          email: dto.email || `${playerId}@mamiecuisine.game`,
          amount: product.amount_xof * 100, // Paystack uses smallest currency unit
          currency: 'XOF',
          reference,
          callback_url: callbackUrl,
          channels,
          metadata: webhookMetadata,
        },
        { headers: this.authHeaders() },
      );

      const data = response.data?.data;

      // Cache pending reference in Redis (30min TTL)
      await this.redis.set(
        `paystack:pending:${reference}`,
        playerId,
        'EX',
        1800,
      );

      this.logger.log(
        `Payment initiated: ${reference} for player ${playerId}, product ${dto.product_id}`,
      );

      return {
        transaction_id: reference,
        authorization_url: data?.authorization_url,
        access_code: data?.access_code,
        reference,
        status: 'pending',
      };
    } catch (error) {
      paystackTx.status = 'failed';
      paystackTx.webhook_data = {
        error: error?.response?.data || error.message,
      };
      await this.paystackTransactionRepository.save(paystackTx);

      this.logger.error(
        `Paystack API call failed for ${reference}: ${error.message}`,
      );
      throw new BadRequestException(
        'Payment initiation failed. Please try again.',
      );
    }
  }

  async handleWebhook(body: Record<string, any>, signature: string) {
    // Verify webhook signature
    const crypto = await import('crypto');
    const hash = crypto
      .createHmac('sha512', this.secretKey)
      .update(JSON.stringify(body))
      .digest('hex');

    if (hash !== signature) {
      this.logger.warn('Invalid Paystack webhook signature');
      return { status: 'ok' };
    }

    const event = body.event;
    const data = body.data;

    if (event !== 'charge.success') {
      this.logger.log(`Ignoring Paystack event: ${event}`);
      return { status: 'ok' };
    }

    const reference = data?.reference;
    if (!reference) {
      this.logger.warn('Webhook received without reference');
      return { status: 'ok' };
    }

    const paystackTx = await this.paystackTransactionRepository.findOne({
      where: { reference },
    });

    if (!paystackTx) {
      this.logger.warn(`Unknown reference from webhook: ${reference}`);
      return { status: 'ok' };
    }

    if (paystackTx.status === 'completed' || paystackTx.status === 'failed') {
      this.logger.log(
        `Transaction ${reference} already processed as ${paystackTx.status}`,
      );
      return { status: 'ok' };
    }

    // Verify with Paystack API
    let verification: any;
    try {
      const verifyResponse = await axios.get(
        `${this.PAYSTACK_BASE_URL}/transaction/verify/${reference}`,
        { headers: this.authHeaders() },
      );
      verification = verifyResponse.data;
    } catch (error) {
      this.logger.error(
        `Paystack verification failed for ${reference}: ${error.message}`,
      );
      return { status: 'ok' };
    }

    paystackTx.webhook_data = verification;
    paystackTx.paystack_id = data?.id?.toString();

    if (verification?.data?.status === 'success') {
      const product = this.PAYSTACK_PRODUCTS[paystackTx.product_id];
      if (!product) {
        this.logger.error(
          `Unknown product_id ${paystackTx.product_id} for transaction ${reference}`,
        );
        paystackTx.status = 'failed';
        await this.paystackTransactionRepository.save(paystackTx);
        return { status: 'ok' };
      }

      try {
        await this.creditPlayer(paystackTx, product);
        this.logger.log(
          `Payment completed: ${reference}, credited ${product.cauris} cauris to player ${paystackTx.player_id}`,
        );
        await this.redis.del(`paystack:pending:${reference}`);
      } catch (error) {
        this.logger.error(
          `Failed to process payment ${reference}: ${error.message}`,
        );
        paystackTx.status = 'failed';
        paystackTx.webhook_data = {
          ...paystackTx.webhook_data,
          processing_error: error.message,
        };
        await this.paystackTransactionRepository.save(paystackTx);
      }
    } else {
      paystackTx.status = 'failed';
      await this.paystackTransactionRepository.save(paystackTx);
      this.logger.log(
        `Payment failed: ${reference}, status: ${verification?.data?.status}`,
      );
      await this.redis.del(`paystack:pending:${reference}`);
    }

    return { status: 'ok' };
  }

  private async creditPlayer(
    paystackTx: PaystackTransaction,
    product: { cauris: number; vip_days?: number; items?: Record<string, number>; amount_xof: number },
  ) {
    await this.dataSource.transaction(async (manager) => {
      const player = await manager.findOne(Player, {
        where: { id: paystackTx.player_id },
      });

      if (!player) {
        throw new Error(`Player ${paystackTx.player_id} not found`);
      }

      if (product.cauris > 0) {
        player.cauris_balance += product.cauris;
      }

      if (product.items) {
        let inventory = await manager.findOne(Inventory, {
          where: { player_id: paystackTx.player_id },
        });

        if (!inventory) {
          inventory = manager.create(Inventory, {
            player_id: paystackTx.player_id,
          });
        }

        for (const [itemName, quantity] of Object.entries(product.items)) {
          inventory[itemName] = (inventory[itemName] || 0) + quantity;
        }
        await manager.save(Inventory, inventory);
      }

      if (product.vip_days) {
        player.is_vip = true;
        player.vip_platform = 'paystack';
        player.vip_started_at = new Date();
        player.vip_expires_at = new Date(
          Date.now() + product.vip_days * 24 * 60 * 60 * 1000,
        );
      }

      await manager.save(Player, player);

      const transactionType = product.vip_days
        ? 'vip_purchase'
        : product.items
          ? 'mobile_money_purchase'
          : 'cauris_pack_purchase';

      const transaction = manager.create(Transaction, {
        player_id: paystackTx.player_id,
        type: transactionType,
        amount: product.cauris,
        balance_after: player.cauris_balance,
        description: `Paystack - ${paystackTx.product_id} (${product.amount_xof} XOF)`,
        metadata: {
          paystack_reference: paystackTx.reference,
          product_id: paystackTx.product_id,
          payment_channel: paystackTx.payment_channel,
          amount_xof: product.amount_xof,
          vip_days: product.vip_days || null,
          items: product.items || null,
        },
      });
      await manager.save(Transaction, transaction);

      paystackTx.status = 'completed';
      await manager.save(PaystackTransaction, paystackTx);
    });
  }

  async checkStatus(playerId: string, reference: string) {
    const paystackTx = await this.paystackTransactionRepository.findOne({
      where: { reference, player_id: playerId },
    });

    if (!paystackTx) {
      throw new NotFoundException('Transaction not found');
    }

    const result: Record<string, any> = {
      transaction_id: paystackTx.reference,
      product_id: paystackTx.product_id,
      amount_xof: paystackTx.amount_xof,
      payment_channel: paystackTx.payment_channel,
      status: paystackTx.status,
      created_at: paystackTx.created_at,
    };

    if (paystackTx.status === 'completed') {
      result.cauris_granted = paystackTx.cauris_amount;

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

  private mapChannels(paymentChannel: string): string[] {
    switch (paymentChannel) {
      case 'mobile_money':
        return ['mobile_money'];
      case 'bank_transfer':
        return ['bank_transfer'];
      case 'card':
        return ['card'];
      default:
        return ['mobile_money', 'card', 'bank_transfer'];
    }
  }
}
