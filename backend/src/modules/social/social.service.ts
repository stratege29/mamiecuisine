import {
  Injectable,
  Inject,
  BadRequestException,
  NotFoundException,
  ConflictException,
} from '@nestjs/common';
import { InjectRepository } from '@nestjs/typeorm';
import { Repository, DataSource, In } from 'typeorm';
import Redis from 'ioredis';
import {
  Player,
  Friendship,
  FriendshipStatus,
  LifeGift,
  Transaction,
} from '@database/entities';
import { REDIS_CLIENT } from '../anticheat/redis.provider';
import { REDIS_KEYS } from '../../config/redis.config';
import { NotificationService } from '../notification/notification.service';

@Injectable()
export class SocialService {
  private readonly MAX_LIVES = 5;
  private readonly CHALLENGE_TTL = 86400; // 24h in seconds
  private readonly LEADERBOARD_PAGE_SIZE = 100;
  private readonly CHALLENGE_REWARD_CAURIS = 25;

  constructor(
    @InjectRepository(Player)
    private readonly playerRepository: Repository<Player>,
    @InjectRepository(Friendship)
    private readonly friendshipRepository: Repository<Friendship>,
    @InjectRepository(LifeGift)
    private readonly lifeGiftRepository: Repository<LifeGift>,
    @InjectRepository(Transaction)
    private readonly transactionRepository: Repository<Transaction>,
    @Inject(REDIS_CLIENT)
    private readonly redis: Redis,
    private readonly dataSource: DataSource,
    private readonly notificationService: NotificationService,
  ) {}

  // ─── Friend Code ────────────────────────────────────────────

  async ensureFriendCode(playerId: string): Promise<string> {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });
    if (!player) throw new NotFoundException('Player not found');

    if (player.friend_code) return player.friend_code;

    const code = await this.generateUniqueFriendCode();
    player.friend_code = code;
    await this.playerRepository.save(player);
    return code;
  }

  private async generateUniqueFriendCode(): Promise<string> {
    const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'; // no I/O/0/1 for readability
    for (let attempt = 0; attempt < 10; attempt++) {
      let code = '';
      for (let i = 0; i < 6; i++) {
        code += chars.charAt(Math.floor(Math.random() * chars.length));
      }
      const existing = await this.playerRepository.findOne({
        where: { friend_code: code },
      });
      if (!existing) return code;
    }
    throw new Error('Failed to generate unique friend code after 10 attempts');
  }

  // ─── Friends ────────────────────────────────────────────────

  async getFriends(playerId: string) {
    const friendships = await this.friendshipRepository.find({
      where: [
        { requester_id: playerId, status: FriendshipStatus.ACCEPTED },
        { addressee_id: playerId, status: FriendshipStatus.ACCEPTED },
      ],
      relations: ['requester', 'addressee'],
    });

    return friendships.map((f) => {
      const friend =
        f.requester_id === playerId ? f.addressee : f.requester;
      return {
        friendship_id: f.id,
        player_id: friend.id,
        display_name: friend.display_name,
        avatar_id: friend.avatar_id,
        current_level: friend.current_level,
        total_score: friend.total_score,
        last_login_at: friend.last_login_at,
        friend_since: f.updated_at,
      };
    });
  }

  async addFriend(playerId: string, friendCode: string) {
    if (!friendCode || friendCode.length !== 6) {
      throw new BadRequestException('Invalid friend code');
    }

    const target = await this.playerRepository.findOne({
      where: { friend_code: friendCode },
    });
    if (!target) {
      throw new NotFoundException('No player found with this friend code');
    }

    if (target.id === playerId) {
      throw new BadRequestException('Cannot add yourself as a friend');
    }

    // Check existing friendship in either direction
    const existing = await this.friendshipRepository.findOne({
      where: [
        { requester_id: playerId, addressee_id: target.id },
        { requester_id: target.id, addressee_id: playerId },
      ],
    });

    if (existing) {
      if (existing.status === FriendshipStatus.ACCEPTED) {
        throw new ConflictException('Already friends');
      }
      if (existing.status === FriendshipStatus.PENDING) {
        // If the target already sent us a request, auto-accept
        if (existing.requester_id === target.id) {
          existing.status = FriendshipStatus.ACCEPTED;
          await this.friendshipRepository.save(existing);
          return { status: 'accepted', message: 'Friend request accepted' };
        }
        throw new ConflictException('Friend request already sent');
      }
      if (existing.status === FriendshipStatus.BLOCKED) {
        throw new BadRequestException('Cannot send friend request');
      }
    }

    const friendship = this.friendshipRepository.create({
      requester_id: playerId,
      addressee_id: target.id,
      status: FriendshipStatus.PENDING,
    });
    await this.friendshipRepository.save(friendship);

    // Push notification to target
    const requester = await this.playerRepository.findOne({
      where: { id: playerId },
    });
    this.notificationService.notifyFriendRequest(
      target.id,
      requester?.display_name || 'Un joueur',
    );

    return {
      status: 'pending',
      message: 'Friend request sent',
      target_name: target.display_name,
    };
  }

  async acceptFriend(playerId: string, requesterId: string) {
    const friendship = await this.friendshipRepository.findOne({
      where: {
        requester_id: requesterId,
        addressee_id: playerId,
        status: FriendshipStatus.PENDING,
      },
    });

    if (!friendship) {
      throw new NotFoundException('No pending friend request found');
    }

    friendship.status = FriendshipStatus.ACCEPTED;
    await this.friendshipRepository.save(friendship);

    return { status: 'accepted', message: 'Friend request accepted' };
  }

  async removeFriend(playerId: string, friendId: string) {
    const friendship = await this.friendshipRepository.findOne({
      where: [
        { requester_id: playerId, addressee_id: friendId },
        { requester_id: friendId, addressee_id: playerId },
      ],
    });

    if (!friendship) {
      throw new NotFoundException('Friendship not found');
    }

    await this.friendshipRepository.remove(friendship);
    return { message: 'Friend removed' };
  }

  async getPendingRequests(playerId: string) {
    const requests = await this.friendshipRepository.find({
      where: {
        addressee_id: playerId,
        status: FriendshipStatus.PENDING,
      },
      relations: ['requester'],
      order: { created_at: 'DESC' },
    });

    return requests.map((r) => ({
      friendship_id: r.id,
      requester_id: r.requester_id,
      display_name: r.requester.display_name,
      avatar_id: r.requester.avatar_id,
      current_level: r.requester.current_level,
      created_at: r.created_at,
    }));
  }

  // ─── Facebook Import ───────────────────────────────────────

  async importFacebookFriends(playerId: string, facebookIds: string[]) {
    if (!facebookIds || facebookIds.length === 0) {
      return { friends: [], auto_added_count: 0 };
    }

    // Find players who have linked their Facebook account
    const matchedPlayers = await this.playerRepository
      .createQueryBuilder('player')
      .where('player.facebook_id IN (:...facebookIds)', { facebookIds })
      .andWhere('player.id != :playerId', { playerId })
      .getMany();

    const results: {
      facebook_id: string;
      display_name: string;
      player_id: string;
      is_registered: boolean;
    }[] = [];
    let autoAddedCount = 0;

    for (const matched of matchedPlayers) {
      results.push({
        facebook_id: matched.facebook_id,
        display_name: matched.display_name || 'Joueur',
        player_id: matched.id,
        is_registered: true,
      });

      // Auto-send friend request
      try {
        const existing = await this.friendshipRepository.findOne({
          where: [
            { requester_id: playerId, addressee_id: matched.id },
            { requester_id: matched.id, addressee_id: playerId },
          ],
        });

        if (!existing) {
          const friendship = this.friendshipRepository.create({
            requester_id: playerId,
            addressee_id: matched.id,
            status: FriendshipStatus.PENDING,
          });
          await this.friendshipRepository.save(friendship);
          autoAddedCount++;

          // Notify the matched player
          const player = await this.playerRepository.findOne({
            where: { id: playerId },
          });
          this.notificationService.notifyFriendRequest(
            matched.id,
            player?.display_name || 'Un ami Facebook',
          );
        }
      } catch {
        // Skip duplicates or errors — best effort
      }
    }

    // Add non-registered Facebook IDs with is_registered: false
    const registeredFbIds = new Set(matchedPlayers.map((p) => p.facebook_id));
    for (const fbId of facebookIds) {
      if (!registeredFbIds.has(fbId)) {
        results.push({
          facebook_id: fbId,
          display_name: '',
          player_id: '',
          is_registered: false,
        });
      }
    }

    return { friends: results, auto_added_count: autoAddedCount };
  }

  // ─── Life Gifting ───────────────────────────────────────────

  async sendLife(senderId: string, receiverId: string) {
    // Verify friendship
    const friendship = await this.friendshipRepository.findOne({
      where: [
        {
          requester_id: senderId,
          addressee_id: receiverId,
          status: FriendshipStatus.ACCEPTED,
        },
        {
          requester_id: receiverId,
          addressee_id: senderId,
          status: FriendshipStatus.ACCEPTED,
        },
      ],
    });
    if (!friendship) {
      throw new BadRequestException('Not friends with this player');
    }

    // Check daily limit via Redis
    const today = new Date().toISOString().slice(0, 10);
    const dailyKey = `${REDIS_KEYS.LIFE_DAILY(senderId, receiverId)}:${today}`;
    const alreadySent = await this.redis.get(dailyKey);
    if (alreadySent) {
      throw new BadRequestException(
        'Already sent a life to this friend today',
      );
    }

    // Create life gift
    const gift = this.lifeGiftRepository.create({
      sender_id: senderId,
      receiver_id: receiverId,
    });
    await this.lifeGiftRepository.save(gift);

    // Mark in Redis (expires at midnight + buffer)
    const secondsUntilMidnight = this.getSecondsUntilMidnight();
    await this.redis.set(dailyKey, '1', 'EX', secondsUntilMidnight + 3600);

    // Push notification to receiver
    const sender = await this.playerRepository.findOne({
      where: { id: senderId },
    });
    this.notificationService.notifyLifeReceived(
      receiverId,
      sender?.display_name || 'Un ami',
    );

    return { message: 'Life sent', gift_id: gift.id };
  }

  async sendLifeToAll(senderId: string) {
    const friends = await this.getFriends(senderId);
    const results = [];

    for (const friend of friends) {
      try {
        const result = await this.sendLife(senderId, friend.player_id);
        results.push({
          friend_id: friend.player_id,
          success: true,
          ...result,
        });
      } catch {
        results.push({
          friend_id: friend.player_id,
          success: false,
          reason: 'Already sent today',
        });
      }
    }

    const sentCount = results.filter((r) => r.success).length;
    return { sent_count: sentCount, total_friends: friends.length, results };
  }

  async getPendingLives(playerId: string) {
    const gifts = await this.lifeGiftRepository.find({
      where: { receiver_id: playerId, is_claimed: false },
      relations: ['sender'],
      order: { created_at: 'DESC' },
    });

    return gifts.map((g) => ({
      gift_id: g.id,
      sender_id: g.sender_id,
      sender_name: g.sender.display_name,
      sender_avatar: g.sender.avatar_id,
      sent_at: g.created_at,
    }));
  }

  async claimLife(playerId: string, giftId: string) {
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });
    if (!player) throw new NotFoundException('Player not found');

    if (player.lives >= this.MAX_LIVES) {
      throw new BadRequestException('Lives already full (max 5)');
    }

    const gift = await this.lifeGiftRepository.findOne({
      where: { id: giftId, receiver_id: playerId, is_claimed: false },
    });
    if (!gift) {
      throw new NotFoundException('Life gift not found or already claimed');
    }

    gift.is_claimed = true;
    player.lives = Math.min(player.lives + 1, this.MAX_LIVES);

    await this.lifeGiftRepository.save(gift);
    await this.playerRepository.save(player);

    return { lives: player.lives, message: 'Life claimed' };
  }

  // ─── Leaderboards ──────────────────────────────────────────

  async getLeaderboard(
    playerId: string,
    type: string,
  ) {
    let redisKey: string;

    switch (type) {
      case 'global':
        redisKey = REDIS_KEYS.LEADERBOARD_ALLTIME;
        break;
      case 'weekly':
        redisKey = REDIS_KEYS.LEADERBOARD_WEEKLY;
        break;
      case 'friends':
        return this.getFriendsLeaderboard(playerId);
      default:
        throw new BadRequestException('Invalid leaderboard type');
    }

    // Get top entries from Redis
    const entries = await this.redis.zrevrange(
      redisKey,
      0,
      this.LEADERBOARD_PAGE_SIZE - 1,
      'WITHSCORES',
    );

    const leaderboard = await this.formatLeaderboardEntries(entries);

    // Get player position
    const playerRank = await this.redis.zrevrank(redisKey, playerId);
    const playerScore = await this.redis.zscore(redisKey, playerId);

    const totalPlayers = await this.redis.zcard(redisKey);

    return {
      type,
      entries: leaderboard,
      player_rank: playerRank !== null ? playerRank + 1 : null,
      player_score: playerScore ? parseInt(playerScore) : 0,
      total_players: totalPlayers,
    };
  }

  private async getFriendsLeaderboard(playerId: string) {
    const friends = await this.getFriends(playerId);
    const friendIds = friends.map((f) => f.player_id);
    friendIds.push(playerId); // Include self

    // Get scores for all friends from Redis
    const pipeline = this.redis.pipeline();
    for (const id of friendIds) {
      pipeline.zscore(REDIS_KEYS.LEADERBOARD_ALLTIME, id);
    }
    const scores = await pipeline.exec();

    // Build entries with player info
    const entries: { player_id: string; score: number }[] = [];
    for (let i = 0; i < friendIds.length; i++) {
      const score = scores[i][1] ? parseInt(scores[i][1] as string) : 0;
      entries.push({ player_id: friendIds[i], score });
    }

    // Sort by score descending
    entries.sort((a, b) => b.score - a.score);

    // Fetch player details
    const playerIds = entries.map((e) => e.player_id);
    const players = await this.playerRepository.find({
      where: { id: In(playerIds) },
    });
    const playerMap = new Map(players.map((p) => [p.id, p]));

    const leaderboard = entries.map((e, index) => {
      const player = playerMap.get(e.player_id);
      return {
        rank: index + 1,
        player_id: e.player_id,
        display_name: player?.display_name || 'Unknown',
        avatar_id: player?.avatar_id,
        score: e.score,
        current_level: player?.current_level || 1,
        is_self: e.player_id === playerId,
      };
    });

    const playerRank =
      leaderboard.findIndex((e) => e.player_id === playerId) + 1;

    return {
      type: 'friends',
      entries: leaderboard,
      player_rank: playerRank || null,
      player_score:
        leaderboard.find((e) => e.player_id === playerId)?.score || 0,
      total_players: leaderboard.length,
    };
  }

  private async formatLeaderboardEntries(
    redisEntries: string[],
  ) {
    const entries: { player_id: string; score: number }[] = [];
    for (let i = 0; i < redisEntries.length; i += 2) {
      entries.push({
        player_id: redisEntries[i],
        score: parseInt(redisEntries[i + 1]),
      });
    }

    if (entries.length === 0) return [];

    const playerIds = entries.map((e) => e.player_id);
    const players = await this.playerRepository.find({
      where: { id: In(playerIds) },
    });
    const playerMap = new Map(players.map((p) => [p.id, p]));

    return entries.map((e, index) => {
      const player = playerMap.get(e.player_id);
      return {
        rank: index + 1,
        player_id: e.player_id,
        display_name: player?.display_name || 'Unknown',
        avatar_id: player?.avatar_id,
        score: e.score,
        current_level: player?.current_level || 1,
      };
    });
  }

  async updateLeaderboard(playerId: string, score: number) {
    // Check who we might surpass before updating
    const oldRank = await this.redis.zrevrank(
      REDIS_KEYS.LEADERBOARD_ALLTIME,
      playerId,
    );

    // Update all-time leaderboard
    await this.redis.zadd(
      REDIS_KEYS.LEADERBOARD_ALLTIME,
      score,
      playerId,
    );
    // Update weekly leaderboard
    await this.redis.zadd(
      REDIS_KEYS.LEADERBOARD_WEEKLY,
      score,
      playerId,
    );

    // Notify surpassed players
    const newRank = await this.redis.zrevrank(
      REDIS_KEYS.LEADERBOARD_ALLTIME,
      playerId,
    );
    if (newRank !== null && (oldRank === null || newRank < oldRank)) {
      this.notifySurpassedPlayers(playerId, newRank, oldRank);
    }
  }

  private async notifySurpassedPlayers(
    playerId: string,
    newRank: number,
    oldRank: number | null,
  ) {
    try {
      // Get players between new rank and old rank who were surpassed
      const startRank = newRank + 1;
      const endRank = oldRank !== null ? oldRank : newRank + 5;
      const surpassedIds = await this.redis.zrevrange(
        REDIS_KEYS.LEADERBOARD_ALLTIME,
        startRank,
        Math.min(endRank, startRank + 4), // notify at most 5 players
      );

      if (surpassedIds.length === 0) return;

      const player = await this.playerRepository.findOne({
        where: { id: playerId },
      });
      const playerName = player?.display_name || 'Un joueur';

      for (let i = 0; i < surpassedIds.length; i++) {
        const surpassedId = surpassedIds[i];
        if (surpassedId === playerId) continue;
        this.notificationService.notifyRankSurpassed(
          surpassedId,
          playerName,
          startRank + i + 1, // their new rank (pushed down by 1)
        );
      }
    } catch {
      // Non-critical, don't fail the leaderboard update
    }
  }

  // ─── Challenges ─────────────────────────────────────────────

  async challengeFriend(
    playerId: string,
    friendId: string,
    levelNumber: number,
  ) {
    // Verify friendship
    const friendship = await this.friendshipRepository.findOne({
      where: [
        {
          requester_id: playerId,
          addressee_id: friendId,
          status: FriendshipStatus.ACCEPTED,
        },
        {
          requester_id: friendId,
          addressee_id: playerId,
          status: FriendshipStatus.ACCEPTED,
        },
      ],
    });
    if (!friendship) {
      throw new BadRequestException('Not friends with this player');
    }

    const challenger = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    const challengeKey = REDIS_KEYS.CHALLENGE(playerId, friendId);
    const challengeData = JSON.stringify({
      challenger_id: playerId,
      challenger_name: challenger?.display_name,
      friend_id: friendId,
      level_number: levelNumber,
      created_at: new Date().toISOString(),
    });

    await this.redis.set(challengeKey, challengeData, 'EX', this.CHALLENGE_TTL);

    // Push notification to challenged friend
    this.notificationService.notifyChallengeReceived(
      friendId,
      challenger?.display_name || 'Un ami',
      levelNumber,
    );

    return {
      message: 'Challenge sent',
      level_number: levelNumber,
      friend_id: friendId,
    };
  }

  async getPendingChallenges(playerId: string) {
    // Scan for challenges targeting this player
    const pattern = `challenge:*:${playerId}`;
    const keys = await this.redis.keys(pattern);

    const challenges = [];
    for (const key of keys) {
      const data = await this.redis.get(key);
      if (data) {
        challenges.push(JSON.parse(data));
      }
    }

    return challenges;
  }

  async completeChallenge(
    playerId: string,
    challengerId: string,
    playerScore: number,
  ) {
    const challengeKey = REDIS_KEYS.CHALLENGE(challengerId, playerId);
    const data = await this.redis.get(challengeKey);
    if (!data) {
      throw new NotFoundException('Challenge not found or expired');
    }

    const challenge = JSON.parse(data);
    await this.redis.del(challengeKey);

    // Winner gets +25 cauris
    const won = playerScore > (challenge.challenger_score || 0);
    if (won) {
      await this.dataSource.transaction(async (manager) => {
        const player = await manager.findOne(Player, {
          where: { id: playerId },
        });
        if (player) {
          player.cauris_balance += this.CHALLENGE_REWARD_CAURIS;
          await manager.save(player);

          const transaction = manager.create(Transaction, {
            player_id: playerId,
            type: 'challenge_reward',
            amount: this.CHALLENGE_REWARD_CAURIS,
            balance_after: player.cauris_balance,
            description: `Defi gagne contre ${challenge.challenger_name}`,
          });
          await manager.save(transaction);
        }
      });
    }

    return {
      won,
      player_score: playerScore,
      challenger_score: challenge.challenger_score || 0,
      challenger_name: challenge.challenger_name,
      level_number: challenge.level_number,
      reward_cauris: won ? this.CHALLENGE_REWARD_CAURIS : 0,
    };
  }

  // ─── Deep Links ───────────────────────────────────────────

  async generateInviteLink(playerId: string) {
    const code = await this.ensureFriendCode(playerId);
    const player = await this.playerRepository.findOne({
      where: { id: playerId },
    });

    // Firebase Dynamic Links format
    const baseUrl = process.env.DEEP_LINK_BASE_URL || 'https://mamiecuisine.page.link';
    const appLink = process.env.APP_LINK || 'https://play.google.com/store/apps/details?id=com.mamiecuisine.game';
    const appPackage = process.env.APP_PACKAGE || 'com.mamiecuisine.game';
    const iosBundleId = process.env.IOS_BUNDLE_ID || 'com.mamiecuisine.game';

    // Construct deep link with friend code as parameter
    const deepLink = `${appLink}?invite=${code}&name=${encodeURIComponent(player?.display_name || '')}`;

    // Firebase Dynamic Link (manual construction)
    const dynamicLink = `${baseUrl}/?link=${encodeURIComponent(deepLink)}&apn=${appPackage}&ibi=${iosBundleId}&st=${encodeURIComponent('Mamie Cuisine - Invitation')}&sd=${encodeURIComponent(`${player?.display_name || 'Un ami'} t'invite a jouer !`)}&si=${encodeURIComponent(process.env.OG_IMAGE_URL || '')}`;

    return {
      invite_url: dynamicLink,
      friend_code: code,
      short_message: `Rejoins-moi sur Mamie Cuisine ! Code ami : ${code} - ${dynamicLink}`,
    };
  }

  async resolveInviteCode(inviteCode: string) {
    const player = await this.playerRepository.findOne({
      where: { friend_code: inviteCode },
    });
    if (!player) {
      throw new NotFoundException('Invalid invite code');
    }
    return {
      friend_code: inviteCode,
      inviter_name: player.display_name,
      inviter_avatar: player.avatar_id,
    };
  }

  // ─── Helpers ────────────────────────────────────────────────

  private getSecondsUntilMidnight(): number {
    const now = new Date();
    const midnight = new Date(now);
    midnight.setHours(24, 0, 0, 0);
    return Math.floor((midnight.getTime() - now.getTime()) / 1000);
  }
}
