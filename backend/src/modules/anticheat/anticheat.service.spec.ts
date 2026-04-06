import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { AnticheatService } from './anticheat.service';
import { REDIS_CLIENT } from './redis.provider';
import { SuspiciousActivity, GameSession, Player } from '@database/entities';
import { EndGameDto, GameStatus } from '../game/dto';

describe('AnticheatService', () => {
  let service: AnticheatService;

  const mockSuspiciousActivityRepo = {
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockGameSessionRepo = {
    count: jest.fn(),
  };

  const mockPlayerRepo = {
    increment: jest.fn(),
  };

  const mockRedis = {
    get: jest.fn(),
    set: jest.fn(),
    incr: jest.fn(),
    expire: jest.fn(),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        AnticheatService,
        {
          provide: getRepositoryToken(SuspiciousActivity),
          useValue: mockSuspiciousActivityRepo,
        },
        {
          provide: getRepositoryToken(GameSession),
          useValue: mockGameSessionRepo,
        },
        {
          provide: getRepositoryToken(Player),
          useValue: mockPlayerRepo,
        },
        {
          provide: REDIS_CLIENT,
          useValue: mockRedis,
        },
      ],
    }).compile();

    service = module.get<AnticheatService>(AnticheatService);

    jest.clearAllMocks();
  });

  const makeEndGameDto = (overrides: Partial<EndGameDto> = {}): EndGameDto => ({
    session_id: 'session-uuid-1',
    status: GameStatus.COMPLETED,
    kitchen_score: 5000,
    stars_earned: 3,
    dishes_produced: 3,
    ingredients_collected: { Atieke: 4, Poulet: 4, Tomate: 4 },
    duration_seconds: 120,
    market_budget_spent: 80,
    ...overrides,
  });

  describe('validateScore', () => {
    it('should pass when score is within maximum', () => {
      const dto = makeEndGameDto({ kitchen_score: 5000 });
      const result = service.validateScore(dto);
      expect(result.valid).toBe(true);
      expect(result.reason).toBeUndefined();
    });

    it('should pass when score equals maximum (8400)', () => {
      const dto = makeEndGameDto({ kitchen_score: 8400 });
      const result = service.validateScore(dto);
      expect(result.valid).toBe(true);
    });

    it('should fail when score exceeds maximum', () => {
      const dto = makeEndGameDto({ kitchen_score: 9000 });
      const result = service.validateScore(dto);
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('exceeds maximum');
    });
  });

  describe('validateDuration', () => {
    it('should pass when duration is >= 10 seconds', () => {
      const dto = makeEndGameDto({ duration_seconds: 10 });
      const result = service.validateDuration(dto);
      expect(result.valid).toBe(true);
    });

    it('should fail when duration is < 10 seconds', () => {
      const dto = makeEndGameDto({ duration_seconds: 5 });
      const result = service.validateDuration(dto);
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('below minimum');
    });

    it('should pass when duration is undefined', () => {
      const dto = makeEndGameDto({ duration_seconds: undefined });
      const result = service.validateDuration(dto);
      expect(result.valid).toBe(true);
    });
  });

  describe('validateBasket', () => {
    it('should pass when total ingredients <= 24', () => {
      const dto = makeEndGameDto({
        ingredients_collected: { Atieke: 6, Poulet: 6, Tomate: 6 },
      });
      const result = service.validateBasket(dto);
      expect(result.valid).toBe(true);
    });

    it('should fail when total ingredients > 24', () => {
      const dto = makeEndGameDto({
        ingredients_collected: { Atieke: 8, Poulet: 8, Tomate: 8, Oignon: 2 },
      });
      const result = service.validateBasket(dto);
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('exceeds maximum');
    });

    it('should fail when a single ingredient type > 8', () => {
      const dto = makeEndGameDto({
        ingredients_collected: { Atieke: 9, Poulet: 2, Tomate: 2 },
      });
      const result = service.validateBasket(dto);
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('Atieke');
      expect(result.reason).toContain('exceeds maximum');
    });

    it('should pass when ingredients_collected is undefined', () => {
      const dto = makeEndGameDto({ ingredients_collected: undefined });
      const result = service.validateBasket(dto);
      expect(result.valid).toBe(true);
    });
  });

  describe('validateDishCoherence', () => {
    it('should pass when dishes <= ingredients / 3', () => {
      const dto = makeEndGameDto({
        ingredients_collected: { Atieke: 3, Poulet: 3, Tomate: 3 },
        dishes_produced: 3,
      });
      const result = service.validateDishCoherence(dto);
      expect(result.valid).toBe(true);
    });

    it('should fail when dishes > ingredients / 3', () => {
      const dto = makeEndGameDto({
        ingredients_collected: { Atieke: 2, Poulet: 2, Tomate: 2 },
        dishes_produced: 3,
      });
      const result = service.validateDishCoherence(dto);
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('exceeds max possible');
    });

    it('should pass when ingredients_collected is undefined', () => {
      const dto = makeEndGameDto({
        ingredients_collected: undefined,
        dishes_produced: 5,
      });
      const result = service.validateDishCoherence(dto);
      expect(result.valid).toBe(true);
    });
  });

  describe('checkRateLimit', () => {
    it('should pass when under rate limit', async () => {
      mockRedis.incr.mockResolvedValue(3);
      const result = await service.checkRateLimit('player-1');
      expect(result.valid).toBe(true);
    });

    it('should set expiry on first request', async () => {
      mockRedis.incr.mockResolvedValue(1);
      await service.checkRateLimit('player-1');
      expect(mockRedis.expire).toHaveBeenCalledWith('anticheat:rate:player-1', 60);
    });

    it('should fail when at rate limit (> 20)', async () => {
      mockRedis.incr.mockResolvedValue(21);
      const result = await service.checkRateLimit('player-1');
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('Rate limit exceeded');
    });
  });

  describe('checkSuspiciousPattern', () => {
    it('should pass when sessions count is under threshold (50)', async () => {
      mockGameSessionRepo.count.mockResolvedValue(30);
      const result = await service.checkSuspiciousPattern('player-1');
      expect(result.valid).toBe(true);
    });

    it('should fail when sessions count >= 50', async () => {
      mockGameSessionRepo.count.mockResolvedValue(50);
      const result = await service.checkSuspiciousPattern('player-1');
      expect(result.valid).toBe(false);
      expect(result.reason).toContain('completed sessions in the last hour');
    });
  });

  describe('validateEndGame', () => {
    it('should return valid when all checks pass', async () => {
      mockRedis.incr.mockResolvedValue(1);
      mockGameSessionRepo.count.mockResolvedValue(0);

      const dto = makeEndGameDto();
      const result = await service.validateEndGame('player-1', dto);

      expect(result.valid).toBe(true);
      expect(result.reasons).toHaveLength(0);
    });

    it('should return invalid with multiple reasons when multiple checks fail', async () => {
      mockRedis.incr.mockResolvedValue(10);
      mockGameSessionRepo.count.mockResolvedValue(60);

      const dto = makeEndGameDto({
        kitchen_score: 9999,
        duration_seconds: 2,
      });

      const result = await service.validateEndGame('player-1', dto);

      expect(result.valid).toBe(false);
      expect(result.reasons.length).toBeGreaterThanOrEqual(2);
    });

    it('should log suspicious activity and increment cheat score on failure', async () => {
      mockRedis.incr.mockResolvedValue(1);
      mockGameSessionRepo.count.mockResolvedValue(0);
      mockSuspiciousActivityRepo.create.mockReturnValue({});
      mockSuspiciousActivityRepo.save.mockResolvedValue({});
      mockPlayerRepo.increment.mockResolvedValue({});

      const dto = makeEndGameDto({ kitchen_score: 9999 });
      await service.validateEndGame('player-1', dto);

      expect(mockSuspiciousActivityRepo.create).toHaveBeenCalled();
      expect(mockSuspiciousActivityRepo.save).toHaveBeenCalled();
      expect(mockPlayerRepo.increment).toHaveBeenCalledWith(
        { id: 'player-1' },
        'cheat_score',
        1,
      );
    });
  });
});
