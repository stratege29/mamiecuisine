import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { NotFoundException } from '@nestjs/common';
import { PlayerService } from './player.service';
import { Player } from '@database/entities';

describe('PlayerService', () => {
  let service: PlayerService;

  const mockPlayerRepo = {
    findOne: jest.fn(),
    save: jest.fn(),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        PlayerService,
        { provide: getRepositoryToken(Player), useValue: mockPlayerRepo },
      ],
    }).compile();

    service = module.get<PlayerService>(PlayerService);

    jest.clearAllMocks();
  });

  const makePlayer = (overrides: any = {}) => ({
    id: 'player-1',
    firebase_uid: 'firebase-123',
    device_id: 'device-abc',
    last_ip: '192.168.1.1',
    display_name: 'TestPlayer',
    avatar_id: 'avatar_01',
    cauris_balance: 500,
    current_level: 5,
    auth_provider: 'guest',
    ...overrides,
  });

  describe('getProfile', () => {
    it('should return sanitized player profile (without sensitive fields)', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(makePlayer());

      const result = await service.getProfile('player-1');

      expect(result.id).toBe('player-1');
      expect(result.display_name).toBe('TestPlayer');
      expect(result.cauris_balance).toBe(500);
      // Sensitive fields should be stripped
      expect(result).not.toHaveProperty('firebase_uid');
      expect(result).not.toHaveProperty('device_id');
      expect(result).not.toHaveProperty('last_ip');
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(service.getProfile('unknown')).rejects.toThrow(NotFoundException);
    });
  });

  describe('updateProfile', () => {
    it('should update display_name and avatar_id', async () => {
      const player = makePlayer();
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockPlayerRepo.save.mockResolvedValue(player);

      const result = await service.updateProfile('player-1', {
        display_name: 'NewName',
        avatar_id: 'avatar_02',
      });

      expect(player.display_name).toBe('NewName');
      expect(player.avatar_id).toBe('avatar_02');
      expect(mockPlayerRepo.save).toHaveBeenCalled();
      // Result should be sanitized
      expect(result).not.toHaveProperty('firebase_uid');
    });

    it('should only update provided fields', async () => {
      const player = makePlayer({ display_name: 'OldName', avatar_id: 'avatar_01' });
      mockPlayerRepo.findOne.mockResolvedValue(player);
      mockPlayerRepo.save.mockResolvedValue(player);

      await service.updateProfile('player-1', { display_name: 'NewName' });

      expect(player.display_name).toBe('NewName');
      expect(player.avatar_id).toBe('avatar_01'); // unchanged
    });

    it('should throw NotFoundException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(
        service.updateProfile('unknown', { display_name: 'Name' }),
      ).rejects.toThrow(NotFoundException);
    });
  });
});
