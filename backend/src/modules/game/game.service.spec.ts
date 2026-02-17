import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { NotFoundException, BadRequestException } from '@nestjs/common';
import { GameService } from './game.service';
import { AnticheatService } from '../anticheat/anticheat.service';
import { GameSession, Player, LevelProgress, Transaction } from '@database/entities';
import { GameStatus } from './dto';

describe('GameService', () => {
  let service: GameService;

  const mockGameSessionRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockPlayerRepo = {
    findOne: jest.fn(),
    save: jest.fn(),
  };

  const mockLevelProgressRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockTransactionRepo = {
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockAnticheatService = {
    validateEndGame: jest.fn(),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        GameService,
        { provide: getRepositoryToken(GameSession), useValue: mockGameSessionRepo },
        { provide: getRepositoryToken(Player), useValue: mockPlayerRepo },
        { provide: getRepositoryToken(LevelProgress), useValue: mockLevelProgressRepo },
        { provide: getRepositoryToken(Transaction), useValue: mockTransactionRepo },
        { provide: AnticheatService, useValue: mockAnticheatService },
      ],
    }).compile();

    service = module.get<GameService>(GameService);

    jest.clearAllMocks();
  });

  const makePlayer = (overrides: Partial<any> = {}) => ({
    id: 'player-1',
    cauris_balance: 500,
    current_level: 5,
    games_played: 10,
    games_won: 8,
    total_stars: 20,
    total_score: 50000,
    ...overrides,
  });

  describe('startGame', () => {
    it('should create a new game session for an unlocked level', async () => {
      const player = makePlayer({ current_level: 5 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockGameSessionRepo.create.mockReturnValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 3,
        stage: 'market',
        status: 'in_progress',
        started_at: new Date(),
      });
      mockGameSessionRepo.save.mockImplementation((s: any) => Promise.resolve(s));

      const result = await service.startGame('player-1', { level_number: 3 });

      expect(result.session_id).toBe('session-1');
      expect(result.level_number).toBe(3);
      expect(mockGameSessionRepo.create).toHaveBeenCalled();
      expect(mockGameSessionRepo.save).toHaveBeenCalled();
    });

    it('should reject a locked level (level_number > current_level)', async () => {
      const player = makePlayer({ current_level: 3 });
      mockPlayerRepo.findOne.mockResolvedValue(player);

      await expect(
        service.startGame('player-1', { level_number: 5 }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(
        service.startGame('player-1', { level_number: 1 }),
      ).rejects.toThrow(NotFoundException);
    });
  });

  describe('endGame', () => {
    const makeEndGameDto = (overrides: any = {}) => ({
      session_id: 'session-1',
      status: GameStatus.COMPLETED,
      kitchen_score: 5000,
      stars_earned: 3,
      dishes_produced: 4,
      ingredients_collected: { Atieke: 3, Poulet: 3 },
      duration_seconds: 120,
      market_budget_spent: 80,
      ...overrides,
    });

    it('should reward cauris and update stats on completed game', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({ valid: true, reasons: [] });
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 3,
        status: 'in_progress',
      });
      const player = makePlayer({ current_level: 5, cauris_balance: 500 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockLevelProgressRepo.findOne.mockResolvedValue(null);
      mockLevelProgressRepo.create.mockReturnValue({
        player_id: 'player-1',
        level_number: 3,
        stars_earned: 3,
        best_score: 5000,
        times_played: 1,
        times_completed: 1,
        is_unlocked: true,
      });
      mockLevelProgressRepo.save.mockResolvedValue({});
      mockPlayerRepo.save.mockResolvedValue({});
      mockGameSessionRepo.save.mockResolvedValue({});
      mockTransactionRepo.create.mockReturnValue({});
      mockTransactionRepo.save.mockResolvedValue({});

      const dto = makeEndGameDto();
      const result = await service.endGame('player-1', dto);

      expect(result.status).toBe(GameStatus.COMPLETED);
      expect(result.cauris_earned).toBe(150); // 3 stars * 50
      expect(result.stars_earned).toBe(3);
      expect(mockTransactionRepo.create).toHaveBeenCalled();
      expect(mockTransactionRepo.save).toHaveBeenCalled();
    });

    it('should only increment games_played on failed game', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({ valid: true, reasons: [] });
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 3,
        status: 'in_progress',
      });
      const player = makePlayer({ games_played: 10 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockGameSessionRepo.save.mockResolvedValue({});
      mockPlayerRepo.save.mockResolvedValue({});

      const dto = makeEndGameDto({ status: GameStatus.FAILED, stars_earned: 0 });
      const result = await service.endGame('player-1', dto);

      expect(result.cauris_earned).toBe(0);
      expect(player.games_played).toBe(11);
    });

    it('should throw BadRequestException when anticheat fails', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({
        valid: false,
        reasons: ['Score exceeds maximum'],
      });

      const dto = makeEndGameDto({ kitchen_score: 99999 });

      await expect(service.endGame('player-1', dto)).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException when session already ended', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({ valid: true, reasons: [] });
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        status: 'completed',
      });

      const dto = makeEndGameDto();

      await expect(service.endGame('player-1', dto)).rejects.toThrow(BadRequestException);
    });

    it('should throw NotFoundException when session not found', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({ valid: true, reasons: [] });
      mockGameSessionRepo.findOne.mockResolvedValue(null);

      const dto = makeEndGameDto();

      await expect(service.endGame('player-1', dto)).rejects.toThrow(NotFoundException);
    });

    it('should unlock next level when stars >= 1 and on current level', async () => {
      mockAnticheatService.validateEndGame.mockResolvedValue({ valid: true, reasons: [] });
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 5,
        status: 'in_progress',
      });
      const player = makePlayer({ current_level: 5, cauris_balance: 500 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockLevelProgressRepo.findOne.mockResolvedValue(null);
      mockLevelProgressRepo.create.mockReturnValue({});
      mockLevelProgressRepo.save.mockResolvedValue({});
      mockPlayerRepo.save.mockResolvedValue({});
      mockGameSessionRepo.save.mockResolvedValue({});
      mockTransactionRepo.create.mockReturnValue({});
      mockTransactionRepo.save.mockResolvedValue({});

      const dto = makeEndGameDto({ stars_earned: 1 });
      const result = await service.endGame('player-1', dto);

      expect(player.current_level).toBe(6);
      expect(result.next_level_unlocked).toBe(true);
    });
  });

  describe('endMamie', () => {
    it('should grant mamie victory reward (100 cauris) on completion', async () => {
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 3,
        status: 'in_progress',
      });
      const player = makePlayer({ cauris_balance: 500 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockGameSessionRepo.save.mockResolvedValue({});
      mockPlayerRepo.save.mockResolvedValue({});
      mockTransactionRepo.create.mockReturnValue({});
      mockTransactionRepo.save.mockResolvedValue({});

      const result = await service.endMamie('player-1', {
        session_id: 'session-1',
        status: GameStatus.COMPLETED,
        mamie_score: 500,
        mamie_stars: 2,
        constraint_type: 'rhythm_easy',
        duration_seconds: 60,
      });

      expect(result.cauris_earned).toBe(100);
      expect(result.new_balance).toBe(600);
      expect(mockTransactionRepo.create).toHaveBeenCalled();
    });

    it('should throw NotFoundException when session not found', async () => {
      mockGameSessionRepo.findOne.mockResolvedValue(null);

      await expect(
        service.endMamie('player-1', {
          session_id: 'unknown',
          status: GameStatus.COMPLETED,
          mamie_score: 500,
          mamie_stars: 2,
          constraint_type: 'rhythm_easy',
          duration_seconds: 60,
        }),
      ).rejects.toThrow(NotFoundException);
    });

    it('should throw BadRequestException when session already ended', async () => {
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        status: 'completed',
      });

      await expect(
        service.endMamie('player-1', {
          session_id: 'session-1',
          status: GameStatus.COMPLETED,
          mamie_score: 500,
          mamie_stars: 2,
          constraint_type: 'rhythm_easy',
          duration_seconds: 60,
        }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should not grant cauris on failed mamie challenge', async () => {
      mockGameSessionRepo.findOne.mockResolvedValue({
        id: 'session-1',
        player_id: 'player-1',
        level_number: 3,
        status: 'in_progress',
      });
      const player = makePlayer({ cauris_balance: 500 });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockGameSessionRepo.save.mockResolvedValue({});

      const result = await service.endMamie('player-1', {
        session_id: 'session-1',
        status: GameStatus.FAILED,
        mamie_score: 100,
        mamie_stars: 0,
        constraint_type: 'rhythm_easy',
        duration_seconds: 60,
      });

      expect(result.cauris_earned).toBe(0);
      expect(result.new_balance).toBe(500);
      expect(mockTransactionRepo.create).not.toHaveBeenCalled();
    });
  });
});
