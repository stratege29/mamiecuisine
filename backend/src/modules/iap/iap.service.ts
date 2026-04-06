import { Injectable, NotFoundException, BadRequestException, Logger } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource } from 'typeorm';
import { Player, Transaction, Inventory } from '@database/entities';
import { IapReceipt } from '@database/entities/iap-receipt.entity';
import { ConfigService } from '@nestjs/config';
import { ValidateReceiptDto } from './dto';
import axios from 'axios';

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
  private readonly logger = new Logger(IapService.name);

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

  async restorePurchases(playerId: string) {
    // Return all validated receipts for this player
    const receipts = await this.iapReceiptRepository.find({
      where: { player_id: playerId, status: 'validated' },
      order: { created_at: 'DESC' },
    });

    return {
      receipts: receipts.map((r) => ({
        product_id: r.product_id,
        store: r.store,
        created_at: r.created_at,
        is_subscription: IAP_PRODUCTS[r.product_id]?.type === 'subscription',
      })),
      total: receipts.length,
    };
  }

  private async validateGooglePlay(
    productId: string,
    purchaseToken: string,
  ): Promise<{ valid: boolean; response?: any }> {
    const enabled = this.configService.get<string>('STORE_VALIDATION_ENABLED');

    if (enabled !== 'true') {
      return { valid: true, response: { dev_mode: true } };
    }

    const serviceAccountKey = this.configService.get<string>('GOOGLE_SERVICE_ACCOUNT_KEY');
    if (!serviceAccountKey) {
      this.logger.warn('GOOGLE_SERVICE_ACCOUNT_KEY not set — auto-validating');
      return { valid: true, response: { no_key: true } };
    }

    try {
      const credentials = JSON.parse(serviceAccountKey);
      const accessToken = await this.getGoogleAccessToken(credentials);
      const packageName = this.configService.get<string>('GOOGLE_PACKAGE_NAME') || 'com.mamiecuisine.game';

      const product = IAP_PRODUCTS[productId];
      const isSubscription = product?.type === 'subscription';

      const endpoint = isSubscription
        ? `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${packageName}/purchases/subscriptions/${productId}/tokens/${purchaseToken}`
        : `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${packageName}/purchases/products/${productId}/tokens/${purchaseToken}`;

      const response = await axios.get(endpoint, {
        headers: { Authorization: `Bearer ${accessToken}` },
      });

      const data = response.data;

      if (isSubscription) {
        // Subscription: check expiryTimeMillis > now
        const expiryTime = parseInt(data.expiryTimeMillis, 10);
        const valid = expiryTime > Date.now();
        return { valid, response: data };
      } else {
        // Product: purchaseState 0 = purchased
        const valid = data.purchaseState === 0;
        return { valid, response: data };
      }
    } catch (error) {
      this.logger.error(`Google Play validation error: ${error.message}`);
      return { valid: false, response: { error: error.message } };
    }
  }

  private async getGoogleAccessToken(credentials: any): Promise<string> {
    // JWT-based service account authentication
    const jwt = await import('jsonwebtoken');
    const now = Math.floor(Date.now() / 1000);

    const token = jwt.sign(
      {
        iss: credentials.client_email,
        scope: 'https://www.googleapis.com/auth/androidpublisher',
        aud: 'https://oauth2.googleapis.com/token',
        iat: now,
        exp: now + 3600,
      },
      credentials.private_key,
      { algorithm: 'RS256' },
    );

    const response = await axios.post('https://oauth2.googleapis.com/token', {
      grant_type: 'urn:ietf:params:oauth:grant-type:jwt-bearer',
      assertion: token,
    });

    return response.data.access_token;
  }

  private async validateAppStore(
    receiptData: string,
  ): Promise<{ valid: boolean; response?: any }> {
    const enabled = this.configService.get<string>('STORE_VALIDATION_ENABLED');

    if (enabled !== 'true') {
      return { valid: true, response: { dev_mode: true } };
    }

    const sharedSecret = this.configService.get<string>('APPLE_SHARED_SECRET');
    if (!sharedSecret) {
      this.logger.warn('APPLE_SHARED_SECRET not set — auto-validating');
      return { valid: true, response: { no_key: true } };
    }

    const payload = {
      'receipt-data': receiptData,
      'password': sharedSecret,
      'exclude-old-transactions': true,
    };

    try {
      // Try production first
      let response = await axios.post(
        'https://buy.itunes.apple.com/verifyReceipt',
        payload,
      );

      // Status 21007 means it's a sandbox receipt — retry on sandbox
      if (response.data.status === 21007) {
        response = await axios.post(
          'https://sandbox.itunes.apple.com/verifyReceipt',
          payload,
        );
      }

      const status = response.data.status;
      // Status 0 = valid receipt
      const valid = status === 0;

      return { valid, response: response.data };
    } catch (error) {
      this.logger.error(`App Store validation error: ${error.message}`);
      return { valid: false, response: { error: error.message } };
    }
  }
}
