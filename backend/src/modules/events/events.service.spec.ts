import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { NotFoundException, BadRequestException } from '@nestjs/common';
import { DataSource } from 'typeorm';
import { EventsService } from './events.service';
import { EventConfig, EventProgress, Player, Transaction } from '@database/entities';

describe('EventsService', () => {
  let service: EventsService;

  const mockEventConfigRepo = {
    find: jest.fn(),
    findOne: jest.fn(),
  };

  const mockEventProgressRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockPlayerRepo = {
    findOne: jest.fn(),
  };

  const mockTransactionRepo = {
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockManager = {
    save: jest.fn(),
    create: jest.fn(),
  };

  const mockDataSource = {
    transaction: jest.fn((cb: (manager: any) => Promise<any>) => cb(mockManager)),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        EventsService,
        { provide: getRepositoryToken(EventConfig), useValue: mockEventConfigRepo },
        { provide: getRepositoryToken(EventProgress), useValue: mockEventProgressRepo },
        { provide: getRepositoryToken(Player), useValue: mockPlayerRepo },
        { provide: getRepositoryToken(Transaction), useValue: mockTransactionRepo },
        { provide: DataSource, useValue: mockDataSource },
      ],
    }).compile();

    service = module.get<EventsService>(EventsService);

    jest.clearAllMocks();
    mockDataSource.transaction.mockImplementation((cb: any) => cb(mockManager));
  });

  const makeEvent = (overrides: any = {}) => ({
    id: 'event-1',
    event_key: 'test_event',
    title: 'Test Event',
    description: 'A test event',
    is_active: true,
    start_date: new Date(Date.now() - 86400000), // yesterday
    end_date: new Date(Date.now() + 86400000),   // tomorrow
    rewards: [
      { day: 1, cauris: 50 },
      { day: 3, cauris: 100, item: 'pousse_pousse' },
    ],
    ...overrides,
  });

  describe('getActiveEvents', () => {
    it('should return only active events within date range', async () => {
      const event = makeEvent();
      mockEventConfigRepo.find.mockResolvedValue([event]);
      mockEventProgressRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        event_id: 'event-1',
        progress_value: 2,
        claimed_rewards: [],
      });

      const result = await service.getActiveEvents('player-1');

      expect(result.events).toHaveLength(1);
      expect(result.events[0].event.event_key).toBe('test_event');
      expect(result.events[0].progress.progress_value).toBe(2);
    });

    it('should create progress record if none exists', async () => {
      const event = makeEvent();
      mockEventConfigRepo.find.mockResolvedValue([event]);
      mockEventProgressRepo.findOne.mockResolvedValue(null);
      mockEventProgressRepo.create.mockReturnValue({
        player_id: 'player-1',
        event_id: 'event-1',
        progress_value: 0,
        claimed_rewards: [],
      });
      mockEventProgressRepo.save.mockResolvedValue({});

      const result = await service.getActiveEvents('player-1');

      expect(mockEventProgressRepo.create).toHaveBeenCalled();
      expect(mockEventProgressRepo.save).toHaveBeenCalled();
      expect(result.events).toHaveLength(1);
      expect(result.events[0].progress.progress_value).toBe(0);
    });

    it('should return empty array when no active events', async () => {
      mockEventConfigRepo.find.mockResolvedValue([]);

      const result = await service.getActiveEvents('player-1');

      expect(result.events).toHaveLength(0);
    });
  });

  describe('claimReward', () => {
    it('should succeed for valid claim with sufficient progress', async () => {
      const event = makeEvent();
      mockEventConfigRepo.findOne.mockResolvedValue(event);
      mockEventProgressRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        event_id: 'event-1',
        progress_value: 5,
        claimed_rewards: [],
      });
      const player = { id: 'player-1', cauris_balance: 200 };
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockManager.save.mockResolvedValue({});
      mockManager.create.mockImplementation((_entity: any, data: any) => ({ ...data }));

      const result = await service.claimReward('player-1', {
        event_id: 'event-1',
        reward_index: 0,
      });

      expect(result.success).toBe(true);
      expect(result.cauris_earned).toBe(50);
      expect(result.new_balance).toBe(250);
    });

    it('should throw BadRequestException when reward already claimed', async () => {
      const event = makeEvent();
      mockEventConfigRepo.findOne.mockResolvedValue(event);
      mockEventProgressRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        event_id: 'event-1',
        progress_value: 5,
        claimed_rewards: [0],
      });

      await expect(
        service.claimReward('player-1', { event_id: 'event-1', reward_index: 0 }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException when event is inactive', async () => {
      const expiredEvent = makeEvent({
        is_active: false,
      });
      mockEventConfigRepo.findOne.mockResolvedValue(expiredEvent);

      await expect(
        service.claimReward('player-1', { event_id: 'event-1', reward_index: 0 }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw BadRequestException when event has expired (end_date in past)', async () => {
      const expiredEvent = makeEvent({
        is_active: true,
        end_date: new Date(Date.now() - 1000), // past
      });
      mockEventConfigRepo.findOne.mockResolvedValue(expiredEvent);

      await expect(
        service.claimReward('player-1', { event_id: 'event-1', reward_index: 0 }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw NotFoundException when event not found', async () => {
      mockEventConfigRepo.findOne.mockResolvedValue(null);

      await expect(
        service.claimReward('player-1', { event_id: 'unknown', reward_index: 0 }),
      ).rejects.toThrow(NotFoundException);
    });

    it('should throw BadRequestException when insufficient progress', async () => {
      const event = makeEvent();
      mockEventConfigRepo.findOne.mockResolvedValue(event);
      mockEventProgressRepo.findOne.mockResolvedValue({
        player_id: 'player-1',
        event_id: 'event-1',
        progress_value: 0, // need at least day 1
        claimed_rewards: [],
      });

      await expect(
        service.claimReward('player-1', { event_id: 'event-1', reward_index: 0 }),
      ).rejects.toThrow(BadRequestException);
    });
  });
});
