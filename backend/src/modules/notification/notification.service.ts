import { Injectable, Inject, Logger } from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository } from 'typeorm';
import * as admin from 'firebase-admin';
import { Player } from '@database/entities';
import { REDIS_CLIENT } from '../anticheat/redis.provider';
import Redis from 'ioredis';

export enum NotificationType {
  LIFE_RECEIVED = 'life_received',
  CHALLENGE_RECEIVED = 'challenge_received',
  FRIEND_REQUEST = 'friend_request',
  RANK_SURPASSED = 'rank_surpassed',
}

interface NotificationPayload {
  title: string;
  body: string;
  data?: Record<string, string>;
}

@Injectable()
export class NotificationService {
  private readonly logger = new Logger(NotificationService.name);
  private firebaseInitialized = false;

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
  ) {
    this.initFirebase();
  }

  private initFirebase() {
    if (admin.apps.length === 0) {
      try {
        const serviceAccount = process.env.FIREBASE_SERVICE_ACCOUNT_KEY;
        if (serviceAccount) {
          admin.initializeApp({
            credential: admin.credential.cert(JSON.parse(serviceAccount)),
          });
          this.firebaseInitialized = true;
          this.logger.log('Firebase Admin initialized for FCM');
        } else {
          this.logger.warn(
            'FIREBASE_SERVICE_ACCOUNT_KEY not set — push notifications disabled',
          );
        }
      } catch (error) {
        this.logger.error('Failed to initialize Firebase Admin', error);
      }
    } else {
      this.firebaseInitialized = true;
    }
  }

  // ─── Device Token Management ─────────────────────────────

  async registerDeviceToken(
    playerId: string,
    token: string,
    platform: string,
  ) {
    // Store token in Redis set (player can have multiple devices)
    const key = `fcm:tokens:${playerId}`;
    await this.redis.sadd(key, JSON.stringify({ token, platform }));
    // Keep tokens for 90 days
    await this.redis.expire(key, 90 * 86400);
    return { message: 'Device token registered' };
  }

  async removeDeviceToken(playerId: string, token: string) {
    const key = `fcm:tokens:${playerId}`;
    const members = await this.redis.smembers(key);
    for (const member of members) {
      const parsed = JSON.parse(member);
      if (parsed.token === token) {
        await this.redis.srem(key, member);
        break;
      }
    }
    return { message: 'Device token removed' };
  }

  private async getDeviceTokens(playerId: string): Promise<string[]> {
    const key = `fcm:tokens:${playerId}`;
    const members = await this.redis.smembers(key);
    return members.map((m) => JSON.parse(m).token);
  }

  // ─── Send Notifications ──────────────────────────────────

  async sendToPlayer(
    playerId: string,
    type: NotificationType,
    payload: NotificationPayload,
  ) {
    if (!this.firebaseInitialized) return;

    const tokens = await this.getDeviceTokens(playerId);
    if (tokens.length === 0) return;

    const message: admin.messaging.MulticastMessage = {
      tokens,
      notification: {
        title: payload.title,
        body: payload.body,
      },
      data: {
        type,
        ...payload.data,
      },
      android: {
        priority: 'high',
        notification: {
          channelId: 'mamie_cuisine_social',
          icon: 'ic_notification',
        },
      },
      apns: {
        payload: {
          aps: {
            badge: 1,
            sound: 'default',
          },
        },
      },
    };

    try {
      const response = await admin.messaging().sendEachForMulticast(message);
      // Clean up invalid tokens
      if (response.failureCount > 0) {
        const failedTokens: string[] = [];
        response.responses.forEach((resp, idx) => {
          if (!resp.success) {
            const errorCode = resp.error?.code;
            if (
              errorCode === 'messaging/invalid-registration-token' ||
              errorCode === 'messaging/registration-token-not-registered'
            ) {
              failedTokens.push(tokens[idx]);
            }
          }
        });
        for (const token of failedTokens) {
          await this.removeDeviceToken(playerId, token);
        }
      }
      this.logger.debug(
        `FCM sent to ${playerId}: ${response.successCount}/${tokens.length} ok`,
      );
    } catch (error) {
      this.logger.error(`FCM send failed for ${playerId}`, error);
    }
  }

  // ─── Notification Templates ──────────────────────────────

  async notifyLifeReceived(receiverId: string, senderName: string) {
    await this.sendToPlayer(receiverId, NotificationType.LIFE_RECEIVED, {
      title: 'Vie recue !',
      body: `${senderName} t'a envoye une vie. Reviens jouer !`,
      data: { screen: 'friends' },
    });
  }

  async notifyChallengeReceived(
    receiverId: string,
    challengerName: string,
    levelNumber: number,
  ) {
    await this.sendToPlayer(receiverId, NotificationType.CHALLENGE_RECEIVED, {
      title: 'Defi recu !',
      body: `${challengerName} te defie sur le niveau ${levelNumber} !`,
      data: { screen: 'challenge', level: levelNumber.toString() },
    });
  }

  async notifyFriendRequest(receiverId: string, requesterName: string) {
    await this.sendToPlayer(receiverId, NotificationType.FRIEND_REQUEST, {
      title: 'Demande d\'ami',
      body: `${requesterName} veut devenir ton ami(e) !`,
      data: { screen: 'friends' },
    });
  }

  async notifyRankSurpassed(
    playerId: string,
    surpasserName: string,
    newRank: number,
  ) {
    await this.sendToPlayer(playerId, NotificationType.RANK_SURPASSED, {
      title: 'Classement mis a jour',
      body: `${surpasserName} t'a depasse ! Tu es maintenant #${newRank}.`,
      data: { screen: 'leaderboard' },
    });
  }
}
