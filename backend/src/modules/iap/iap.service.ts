import { Injectable, NotFoundException, BadRequestException } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource } from 'typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { IapReceipt } from '@database/entities/iap-receipt.entity';
import { ConfigService } from '@nestjs/config';
import { ValidateReceiptDto } from './dto';

interface IapProduct {
  cauris: number;
  price_usd: number;
  type: 'consumable' | 'subscription';
  items?: Record<string, number>;
  vip_days?: number;
}

const IAP_PRODUCTS: Record<string, IapProduct> = {
  cauris_500: { cauris: 500, price_usd: 0.99, type: 'consumable' },
  cauris_2000: { cauris: 2000, price_usd: 2.99, type: 'consumable' },
  cauris_5000: { cauris: 5000, price_usd: 4.99, type: 'consumable' },
  power_pack: {
    cauris: 200,
    items: { pousse_pousse: 3, allume_feu: 3, melangeur: 2 },
    price_usd: 1.99,
    type: 'consumable',
  },
  vip_monthly: { cauris: 0, vip_days: 30, price_usd: 3.99, type: 'subscription' },
};

@Injectable()
export class IapService {
  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @InjectRepository(Inventory)
    private readonly inventoryRepository: Repository<Inventory>,
    @InjectRepository(IapReceipt)
    private readonly iapReceiptRepository: Repository<IapReceipt>,
    private readonly dataSource: DataSource,
    private readonly configService: ConfigService,
  ) {}

  getProducts() {
    return {
      products: Object.entries(IAP_PRODUCTS).map(([id, product]) => ({
        product_id: id,
        ...product,
      })),
    };
  }

  async getHistory(playerId: string, limit: number = 50) {
    const receipts = await this.iapReceiptRepository.find({
      where: { player_id: playerId },
      order: { created_at: 'DESC' },
      take: limit,
    });

    return {
      receipts,
      total: receipts.length,
    };
  }

  async validateReceipt(playerId: string, dto: ValidateReceiptDto) {
    // 1. Check product exists in catalog
    const product = IAP_PRODUCTS[dto.product_id];
    if (!product) {
      throw new BadRequestException(`Unknown product: ${dto.product_id}`);
    }

    // 2. Check for duplicate receipt
    const transactionId = dto.transaction_id || dto.receipt_data;
    const existingReceipt = await this.iapReceiptRepository.findOne({
      where: { store_transaction_id: transactionId },
    });

    if (existingReceipt) {
      throw new BadRequestException('Receipt already processed');
    }

    // 3. Create IapReceipt with status 'pending'
    const receipt = this.iapReceiptRepository.create({
      player_id: playerId,
      product_id: dto.product_id,
      store: dto.store,
      store_transaction_id: transactionId,
      receipt_data: dto.receipt_data,
      status: 'pending',
      cauris_amount: product.cauris,
    });
    await this.iapReceiptRepository.save(receipt);

    // 4. Validate with store
    let validationResult: { valid: boolean; response?: any };
    try {
      if (dto.store === 'google_play') {
        validationResult = await this.validateGooglePlay(dto.product_id, dto.receipt_data);
      } else {
        validationResult = await this.validateAppStore(dto.receipt_data);
      }
    } catch (error) {
      // Update receipt as failed
      receipt.status = 'failed';
      receipt.validation_response = { error: error.message };
      await this.iapReceiptRepository.save(receipt);
      throw new BadRequestException('Store validation failed');
    }

    if (!validationResult.valid) {
      // 6. Invalid: update receipt status to 'failed'
      receipt.status = 'failed';
      receipt.validation_response = validationResult.response || { reason: 'invalid' };
      await this.iapReceiptRepository.save(receipt);
      throw new BadRequestException('Receipt validation failed');
    }

    // 5. Valid: credit player within a transaction
    const result = await this.dataSource.transaction(async (manager) => {
      // Update receipt status to 'validated'
      receipt.status = 'validated';
      receipt.validation_response = validationResult.response || { valid: true };
      await manager.save(IapReceipt, receipt);

      const player = await manager.findOne(Player, {
        where: { id: playerId },
      });

      if (!player) {
        throw new NotFoundException('Player not found');
      }

      let caurisGranted = product.cauris;
      let isVipActivated = false;

      // Credit cauris
      if (caurisGranted > 0) {
        player.cauris_balance += caurisGranted;
      }

      // Grant items if power_pack
      if (product.items) {
        let inventory = await manager.findOne(Inventory, {
          where: { player_id: playerId },
        });

        if (!inventory) {
          inventory = manager.create(Inventory, { player_id: playerId });
        }

        for (const [itemName, quantity] of Object.entries(product.items)) {
          inventory[itemName] = (inventory[itemName] || 0) + quantity;
        }

        await manager.save(Inventory, inventory);
      }

      // Activate VIP if vip_monthly
      if (product.vip_days) {
        player.is_vip = true;
        player.vip_started_at = new Date();
        player.vip_expires_at = new Date(Date.now() + product.vip_days * 24 * 60 * 60 * 1000);
        player.vip_platform = dto.store;
        isVipActivated = true;
      }

      await manager.save(Player, player);

      // Log transaction
      const transactionType = product.type === 'subscription' ? 'vip_purchase' : 'iap_purchase';
      const transaction = manager.create(Transaction, {
        player_id: playerId,
        type: transactionType,
        amount: caurisGranted,
        balance_after: player.cauris_balance,
        description: `IAP: ${dto.product_id} (${dto.store})`,
        metadata: {
          product_id: dto.product_id,
          store: dto.store,
          receipt_id: receipt.id,
          price_usd: product.price_usd,
          items_granted: product.items || null,
          vip_activated: isVipActivated,
        },
      });
      await manager.save(Transaction, transaction);

      return {
        success: true,
        product_id: dto.product_id,
        cauris_granted: caurisGranted,
        new_balance: player.cauris_balance,
        is_vip_activated: isVipActivated,
      };
    });

    return result;
  }

  // TODO: Implement full Google Play receipt validation using googleapis
  // For now, uses a stub that auto-validates in dev mode
  private async validateGooglePlay(
    productId: string,
    purchaseToken: string,
  ): Promise<{ valid: boolean; response?: any }> {
    const enabled = this.configService.get<string>('STORE_VALIDATION_ENABLED');

    if (enabled !== 'true') {
      // Dev mode: auto-validate
      return { valid: true, response: { dev_mode: true } };
    }

    // TODO: Use GOOGLE_SERVICE_ACCOUNT_KEY from ConfigService to authenticate
    // with Google Play Developer API and verify the purchase token.
    // const serviceAccountKey = this.configService.get<string>('GOOGLE_SERVICE_ACCOUNT_KEY');
    // Use googleapis package: google.androidpublisher('v3').purchases.products.get(...)
    throw new BadRequestException(
      'Google Play validation not yet implemented. Set STORE_VALIDATION_ENABLED=false for dev.',
    );
  }

  // TODO: Implement full App Store receipt validation using Apple's verifyReceipt endpoint
  // For now, uses a stub that auto-validates in dev mode
  private async validateAppStore(
    receiptData: string,
  ): Promise<{ valid: boolean; response?: any }> {
    const enabled = this.configService.get<string>('STORE_VALIDATION_ENABLED');

    if (enabled !== 'true') {
      // Dev mode: auto-validate
      return { valid: true, response: { dev_mode: true } };
    }

    // TODO: POST receipt to https://buy.itunes.apple.com/verifyReceipt (production)
    // or https://sandbox.itunes.apple.com/verifyReceipt (sandbox)
    // with { 'receipt-data': receiptData, 'password': APPLE_SHARED_SECRET }
    throw new BadRequestException(
      'App Store validation not yet implemented. Set STORE_VALIDATION_ENABLED=false for dev.',
    );
  }
}
