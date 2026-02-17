import { Test, TestingModule } from '@nestjs/testing';
import { getRepositoryToken } from '@nestjs/typeorm';
import { JwtService } from '@nestjs/jwt';
import { UnauthorizedException, BadRequestException, ConflictException } from '@nestjs/common';
import { AuthService } from './auth.service';
import { Player } from '@database/entities';

describe('AuthService', () => {
  let service: AuthService;

  const mockPlayerRepo = {
    findOne: jest.fn(),
    create: jest.fn(),
    save: jest.fn(),
  };

  const mockJwtService = {
    sign: jest.fn().mockReturnValue('mock-jwt-token'),
  };

  beforeEach(async () => {
    const module: TestingModule = await Test.createTestingModule({
      providers: [
        AuthService,
        { provide: getRepositoryToken(Player), useValue: mockPlayerRepo },
        { provide: JwtService, useValue: mockJwtService },
      ],
    }).compile();

    service = module.get<AuthService>(AuthService);

    jest.clearAllMocks();
    mockJwtService.sign.mockReturnValue('mock-jwt-token');
  });

  const makePlayer = (overrides: Partial<any> = {}) => ({
    id: 'player-1',
    firebase_uid: 'guest_123',
    auth_provider: 'guest',
    device_id: 'device-abc',
    display_name: null,
    cauris_balance: 500,
    current_level: 1,
    last_login_at: new Date(),
    last_ip: null,
    ...overrides,
  });

  describe('loginGuest', () => {
    it('should create a new player for unknown device_id', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);
      const newPlayer = makePlayer();
      mockPlayerRepo.create.mockReturnValue(newPlayer);
      mockPlayerRepo.save.mockResolvedValue(newPlayer);

      const result = await service.loginGuest({ device_id: 'new-device' });

      expect(result.token).toBe('mock-jwt-token');
      expect(result.player).toBeDefined();
      // sanitizePlayer should strip firebase_uid, device_id, last_ip
      expect(result.player).not.toHaveProperty('firebase_uid');
      expect(result.player).not.toHaveProperty('device_id');
      expect(result.player).not.toHaveProperty('last_ip');
      expect(mockPlayerRepo.create).toHaveBeenCalled();
      expect(mockPlayerRepo.save).toHaveBeenCalled();
    });

    it('should update last_login_at for existing player', async () => {
      const existingPlayer = makePlayer({ device_id: 'existing-device' });
      mockPlayerRepo.findOne.mockResolvedValue(existingPlayer);
      mockPlayerRepo.save.mockResolvedValue(existingPlayer);

      const result = await service.loginGuest({ device_id: 'existing-device' });

      expect(result.token).toBe('mock-jwt-token');
      expect(mockPlayerRepo.create).not.toHaveBeenCalled();
      expect(mockPlayerRepo.save).toHaveBeenCalled();
      expect(existingPlayer.last_login_at).toBeInstanceOf(Date);
    });
  });

  describe('loginSocial', () => {
    it('should create a new player for unknown firebase_uid', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);
      const newPlayer = makePlayer({
        firebase_uid: 'google-uid-123',
        auth_provider: 'google',
        display_name: 'Test User',
      });
      mockPlayerRepo.create.mockReturnValue(newPlayer);
      mockPlayerRepo.save.mockResolvedValue(newPlayer);

      const result = await service.loginSocial({
        firebase_uid: 'google-uid-123',
        firebase_token: 'token',
        provider: 'google',
        display_name: 'Test User',
      });

      expect(result.token).toBe('mock-jwt-token');
      expect(result.player).toBeDefined();
      expect(mockPlayerRepo.create).toHaveBeenCalledWith(
        expect.objectContaining({
          firebase_uid: 'google-uid-123',
          auth_provider: 'google',
        }),
      );
    });

    it('should update last_login_at for existing social player', async () => {
      const existingPlayer = makePlayer({
        firebase_uid: 'google-uid-123',
        auth_provider: 'google',
      });
      mockPlayerRepo.findOne.mockResolvedValue(existingPlayer);
      mockPlayerRepo.save.mockResolvedValue(existingPlayer);

      const result = await service.loginSocial({
        firebase_uid: 'google-uid-123',
        firebase_token: 'token',
        provider: 'google',
      });

      expect(result.token).toBe('mock-jwt-token');
      expect(mockPlayerRepo.create).not.toHaveBeenCalled();
      expect(mockPlayerRepo.save).toHaveBeenCalled();
    });
  });

  describe('linkAccount', () => {
    it('should successfully link a guest account to social provider', async () => {
      const guestPlayer = makePlayer({ auth_provider: 'guest' });
      mockPlayerRepo.findOne
        .mockResolvedValueOnce(guestPlayer)  // Find player by ID
        .mockResolvedValueOnce(null);         // No existing player with that firebase_uid
      mockPlayerRepo.save.mockResolvedValue(guestPlayer);

      const result = await service.linkAccount('player-1', {
        firebase_uid: 'google-uid-new',
        provider: 'google' as any,
        firebase_token: 'token',
        display_name: 'New Name',
      });

      expect(result.token).toBe('mock-jwt-token');
      expect(guestPlayer.firebase_uid).toBe('google-uid-new');
      expect(guestPlayer.auth_provider).toBe('google');
      expect(guestPlayer.display_name).toBe('New Name');
    });

    it('should throw BadRequestException when account is already linked (non-guest)', async () => {
      const socialPlayer = makePlayer({ auth_provider: 'google' });
      mockPlayerRepo.findOne.mockResolvedValue(socialPlayer);

      await expect(
        service.linkAccount('player-1', {
          firebase_uid: 'new-uid',
          provider: 'facebook' as any,
          firebase_token: 'token',
        }),
      ).rejects.toThrow(BadRequestException);
    });

    it('should throw ConflictException when social account already in use', async () => {
      const guestPlayer = makePlayer({ auth_provider: 'guest' });
      const otherPlayer = makePlayer({ id: 'player-2', firebase_uid: 'taken-uid' });
      mockPlayerRepo.findOne
        .mockResolvedValueOnce(guestPlayer)
        .mockResolvedValueOnce(otherPlayer);

      await expect(
        service.linkAccount('player-1', {
          firebase_uid: 'taken-uid',
          provider: 'google' as any,
          firebase_token: 'token',
        }),
      ).rejects.toThrow(ConflictException);
    });

    it('should throw UnauthorizedException when player not found', async () => {
      mockPlayerRepo.findOne.mockResolvedValue(null);

      await expect(
        service.linkAccount('unknown', {
          firebase_uid: 'uid',
          provider: 'google' as any,
          firebase_token: 'token',
        }),
      ).rejects.toThrow(UnauthorizedException);
    });
  });
});
