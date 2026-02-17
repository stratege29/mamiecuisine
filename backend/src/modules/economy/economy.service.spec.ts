import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { NotFoundException, BadRequestException } from '@nestjs/common';
import { DataSource } from 'typeorm';
import { EconomyService } from './economy.service';
import { Player, Transaction, Inventory, DailyReward, AdRewardToken } from '@database/entities';

describe('EconomyService', () => {
  let service: EconomyService;

  const mockPlayerRepo = {
    findOne: jest.fn(),
    save: jest.fn(),
  };

  const mockTransactionRepo = {
    find: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockInventoryRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockDailyRewardRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockAdRewardTokenRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  // Mock DataSource transaction: call the callback with a mock manager
  const mockManager = {
    save: jest.fn(),
    findOne: jest.fn(),
    create: jest.fn(),
  };

  const mockDataSource = {
    transaction: jest.fn((cb: (manager: any) => Promise<any>) => cb(mockManager)),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        EconomyService,
        { provide: getRepositoryToken(Player), useValue: mockPlayerRepo },
        { provide: getRepositoryToken(Transaction), useValue: mockTransactionRepo },
        { provide: getRepositoryToken(Inventory), useValue: mockInventoryRepo },
        { provide: getRepositoryToken(DailyReward), useValue: mockDailyRewardRepo },
        { provide: getRepositoryToken(AdRewardToken), useValue: mockAdRewardTokenRepo },
        { provide: DataSource, useValue: mockDataSource },
      ],
    }).compile();

    service = module.get<EconomyService>(EconomyService);

    jest.clearAllMocks();
    // Reset default transaction behavior
    mockDataSource.transaction.mockImplementation((cb: any) => cb(mockManager));
  });

  const makePlayer = (overrides: Partial<Player> = {}): Partial<Player> => ({
    id: 'player-1',
    cauris_balance: 500,
    current_level: 5,
    games_played: 10,
    games_won: 8,
    total_stars: 20,
    total_score: 50000,
    last_credit_mamie_at: null,
    ...overrides,
  });

  describe('getBalance', () => {
    it('should return player balance', async () => {
      mockPlayerRepo.findOne.mockResolvedValue({ id: 'player-1', cauris_balance: 500 });

      const result = await service.getBalance('player-1');

      expect(result.player_id).toBe('player-1');
      expect(result.cauris_balance).toBe(500);
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(service.getBalance('unknown')).rejects.toThrow(NotFoundException);
    });
  });

  describe('getTransactions', () => {
    it('should return transaction list', async () => {
      const transactions = [
        { id: 'tx-1', amount: 50 },
        { id: 'tx-2', amount: -30 },
      ];
      mockTransactionRepo.find.mockResolvedValue(transactions);

      const result = await service.getTransactions('player-1');

      expect(result.transactions).toHaveLength(2);
      expect(result.total).toBe(2);
    });

    it('should respect limit parameter', async () => {
      mockTransactionRepo.find.mockResolvedValue([]);

      await service.getTransactions('player-1', 10);

      expect(mockTransactionRepo.find).toHaveBeenCalledWith(
        expect.objectContaining({ take: 10 }),
      );
    });

    it('should default limit to 50', async () => {
      mockTransactionRepo.find.mockResolvedValue([]);

      await service.getTransactions('player-1');

      expect(mockTransactionRepo.find).toHaveBeenCalledWith(
        expect.objectContaining({ take: 50 }),
      );
    });
  });

  describe('purchaseItem', () => {
    it('should successfully purchase a power-up and debit balance', async () => {
      const player = makePlayer({ cauris_balance: 500 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.findOne.mockResolvedValue(null);
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));
      mockManager.save.mockResolvedValue({});

      const result = await service.purchaseItem('player-1', {
        item_type: 'power_up',
        item_name: 'pousse_pousse',
        quantity: 1,
      });

      expect(result.success).toBe(true);
      expect(result.new_balance).toBe(470); // 500 - 30
    });

    it('should throw BadRequestException for insufficient funds', async () => {
      const player = makePlayer({ cauris_balance: 10 });
      mockPlayerRepo.findOne.mockResolvedValue(player);

      await expect(
        service.purchaseItem('player-1', {
          item_type: 'power_up',
          item_name: 'panier_davance',
          quantity: 1,
        }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException for unknown item', async () => {
      await expect(
        service.purchaseItem('player-1', {
          item_type: 'power_up',
          item_name: 'unknown_item',
          quantity: 1,
        }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(
        service.purchaseItem('player-1', {
          item_type: 'power_up',
          item_name: 'pousse_pousse',
          quantity: 1,
        }),
      ).rejects.toThrow(NotFoundException);
    });
  });

  describe('rewardAd', () => {
    it('should credit 50 cauris for a valid ad token', async () => {
      const token = {
        id: 'token-1',
        token: 'valid-token',
        player_id: 'player-1',
        is_consumed: false,
        expires_at: new Date(Date.now() + 60000),
      };
      const player = makePlayer({ cauris_balance: 100 });

      mockAdRewardTokenRepo.findOne.mockResolvedValue(token);
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.rewardAd('player-1', { ad_token: 'valid-token' });

      expect(result.success).toBe(true);
      expect(result.cauris_earned).toBe(50);
      expect(result.new_balance).toBe(150);
    });

    it('should throw BadRequestException for invalid token', async () => {
      mockAdRewardTokenRepo.findOne.mockResolvedValue(null);

      await expect(
        service.rewardAd('player-1', { ad_token: 'invalid' }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException for consumed token', async () => {
      mockAdRewardTokenRepo.findOne.mockResolvedValue({
        token: 'used-token',
        is_consumed: true,
        expires_at: new Date(Date.now() + 60000),
      });

      await expect(
        service.rewardAd('player-1', { ad_token: 'used-token' }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException for expired token', async () => {
      mockAdRewardTokenRepo.findOne.mockResolvedValue({
        token: 'expired-token',
        is_consumed: false,
        expires_at: new Date(Date.now() - 60000),
      });

      await expect(
        service.rewardAd('player-1', { ad_token: 'expired-token' }),
      ).rejects.toThrow(BadRequestException);
    });
  });

  describe('creditMamie', () => {
    it('should credit 200 cauris when balance < 100', async () => {
      const player = makePlayer({ cauris_balance: 50, last_credit_mamie_at: null });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.creditMamie('player-1');

      expect(result.success).toBe(true);
      expect(result.cauris_earned).toBe(200);
      expect(result.new_balance).toBe(250);
    });

    it('should throw BadRequestException when balance >= 100', async () => {
      const player = makePlayer({ cauris_balance: 100 });
      mockPlayerRepo.findOne.mockResolvedValue(player);

      await expect(service.creditMamie('player-1')).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException if already claimed today', async () => {
      const player = makePlayer({
        cauris_balance: 50,
        last_credit_mamie_at: new Date(),
      });
      mockPlayerRepo.findOne.mockResolvedValue(player);

      await expect(service.creditMamie('player-1')).rejects.toThrow(BadRequestException);
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(service.creditMamie('player-1')).rejects.toThrow(NotFoundException);
    });
  });

  describe('getDailyRewardStatus', () => {
    it('should return streak info for existing player', async () => {
      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 3,
        last_claim_date: null,
      });

      const result = await service.getDailyRewardStatus('player-1');

      expect(result.current_day).toBe(3);
      expect(result.has_claimed_today).toBe(false);
      expect(result.rewards).toHaveLength(7);
      expect(result.next_reward).toBe(50); // DAILY_REWARDS[3] = 50
    });

    it('should create daily reward record if none exists', async () => {
      mockDailyRewardRepo.findOne.mockResolvedValue(null);
      mockDailyRewardRepo.create.mockReturnValue({
        player_id: 'player-1',
        current_streak: 0,
        last_claim_date: null,
      });
      mockDailyRewardRepo.save.mockResolvedValue({});

      const result = await service.getDailyRewardStatus('player-1');

      expect(mockDailyRewardRepo.create).toHaveBeenCalled();
      expect(mockDailyRewardRepo.save).toHaveBeenCalled();
      expect(result.current_day).toBe(0);
      expect(result.next_reward).toBe(25); // DAILY_REWARDS[0]
    });

    it('should detect if already claimed today', async () => {
      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 2,
        last_claim_date: new Date(), // today
      });

      const result = await service.getDailyRewardStatus('player-1');

      expect(result.has_claimed_today).toBe(true);
    });
  });

  describe('claimDailyReward', () => {
    it('should succeed for first claim', async () => {
      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 0,
        last_claim_date: null,
      });
      const player = makePlayer({ cauris_balance: 100 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.claimDailyReward('player-1');

      expect(result.success).toBe(true);
      expect(result.cauris_earned).toBe(25); // DAILY_REWARDS[0]
      expect(result.day).toBe(0);
    });

    it('should throw BadRequestException for double claim same day', async () => {
      const today = new Date();
      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 1,
        last_claim_date: today,
      });

      await expect(service.claimDailyReward('player-1')).rejects.toThrow(BadRequestException);
    });

    it('should continue streak when last claim was yesterday', async () => {
      const yesterday = new Date();
      yesterday.setDate(yesterday.getDate() - 1);

      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 3,
        last_claim_date: yesterday,
      });
      const player = makePlayer({ cauris_balance: 200 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.claimDailyReward('player-1');

      expect(result.success).toBe(true);
      expect(result.day).toBe(3);
      expect(result.cauris_earned).toBe(50); // DAILY_REWARDS[3]
    });

    it('should reset streak when gap is more than 1 day', async () => {
      const twoDaysAgo = new Date();
      twoDaysAgo.setDate(twoDaysAgo.getDate() - 3);

      mockDailyRewardRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        current_streak: 5,
        last_claim_date: twoDaysAgo,
      });
      const player = makePlayer({ cauris_balance: 200 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.claimDailyReward('player-1');

      // Streak resets to 0, so reward is DAILY_REWARDS[0] = 25
      expect(result.success).toBe(true);
      expect(result.day).toBe(0);
      expect(result.cauris_earned).toBe(25);
    });
  });

  describe('generateAdToken', () => {
    it('should return token with expiry for existing player', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(makePlayer());
      mockAdRewardTokenRepo.create.mockImplementation((data: any) => ({ ...data }));
      mockAdRewardTokenRepo.save.mockResolvedValue({});

      const result = await service.generateAdToken('player-1');

      expect(result.token).toBeDefined();
      expect(typeof result.token).toBe('string');
      expect(result.expires_at).toBeInstanceOf(Date);
      // Token should expire ~5 minutes from now
      const fiveMinutes = 5 * 60 * 1000;
      const diff = result.expires_at.getTime() - Date.now();
      expect(diff).toBeLessThanOrEqual(fiveMinutes);
      expect(diff).toBeGreaterThan(0);
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(service.generateAdToken('unknown')).rejects.toThrow(NotFoundException);
    });
  });
});
