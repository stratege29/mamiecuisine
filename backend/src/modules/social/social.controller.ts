import {
  Controller,
  Get,
  Post,
  Delete,
  Body,
  Param,
  Query,
  UseGuards,
  ParseUUIDPipe,
} from '@nestjs/common';
import {
  ApiTags,
  ApiOperation,
  ApiResponse,
  ApiBearerAuth,
  ApiQuery,
} from '@nestjs/swagger';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators/current-user.decorator';
import { Player } from '@database/entities';
import { SocialService } from './social.service';
import {
  AddFriendDto,
  AcceptFriendDto,
  SendLifeDto,
  ClaimLifeDto,
  ChallengeFriendDto,
  CompleteChallengeDto,
  FacebookFriendsDto,
} from './dto';

@ApiTags('social')
@Controller('social')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class SocialController {
  constructor(private readonly socialService: SocialService) {}

  // ─── Friend Code ────────────────────────────────────────────

  @Get('my-code')
  @ApiOperation({ summary: 'Get or generate own friend code' })
  @ApiResponse({ status: 200, description: 'Friend code returned' })
  async getMyFriendCode(@CurrentUser() user: Player) {
    const code = await this.socialService.ensureFriendCode(user.id);
    return { friend_code: code };
  }

  // ─── Friends ────────────────────────────────────────────────

  @Get('friends')
  @ApiOperation({ summary: 'List accepted friends' })
  @ApiResponse({ status: 200, description: 'Friends list returned' })
  async getFriends(@CurrentUser() user: Player) {
    return this.socialService.getFriends(user.id);
  }

  @Post('add-friend')
  @ApiOperation({ summary: 'Send friend request by code' })
  @ApiResponse({ status: 201, description: 'Friend request sent or accepted' })
  @ApiResponse({ status: 404, description: 'Friend code not found' })
  @ApiResponse({ status: 409, description: 'Already friends or request pending' })
  async addFriend(
    @CurrentUser() user: Player,
    @Body() dto: AddFriendDto,
  ) {
    return this.socialService.addFriend(user.id, dto.friend_code);
  }

  @Post('accept-friend')
  @ApiOperation({ summary: 'Accept a pending friend request' })
  @ApiResponse({ status: 201, description: 'Friend request accepted' })
  @ApiResponse({ status: 404, description: 'No pending request found' })
  async acceptFriend(
    @CurrentUser() user: Player,
    @Body() dto: AcceptFriendDto,
  ) {
    return this.socialService.acceptFriend(user.id, dto.requester_id);
  }

  @Delete('remove-friend/:friendId')
  @ApiOperation({ summary: 'Remove a friend or reject a request' })
  @ApiResponse({ status: 200, description: 'Friend removed' })
  async removeFriend(
    @CurrentUser() user: Player,
    @Param('friendId', ParseUUIDPipe) friendId: string,
  ) {
    return this.socialService.removeFriend(user.id, friendId);
  }

  @Get('pending-requests')
  @ApiOperation({ summary: 'List incoming pending friend requests' })
  @ApiResponse({ status: 200, description: 'Pending requests returned' })
  async getPendingRequests(@CurrentUser() user: Player) {
    return this.socialService.getPendingRequests(user.id);
  }

  // ─── Facebook Import ───────────────────────────────────────

  @Post('import-facebook-friends')
  @ApiOperation({ summary: 'Import friends from Facebook — auto-add those already playing' })
  @ApiResponse({ status: 201, description: 'Facebook friends imported' })
  async importFacebookFriends(
    @CurrentUser() user: Player,
    @Body() dto: FacebookFriendsDto,
  ) {
    return this.socialService.importFacebookFriends(user.id, dto.facebook_ids);
  }

  // ─── Life Gifting ───────────────────────────────────────────

  @Post('send-life')
  @ApiOperation({ summary: 'Send a life to a friend (max 1 per friend per day)' })
  @ApiResponse({ status: 201, description: 'Life sent' })
  @ApiResponse({ status: 400, description: 'Already sent today or not friends' })
  async sendLife(
    @CurrentUser() user: Player,
    @Body() dto: SendLifeDto,
  ) {
    return this.socialService.sendLife(user.id, dto.friend_id);
  }

  @Post('send-life-all')
  @ApiOperation({ summary: 'Send a life to all friends' })
  @ApiResponse({ status: 201, description: 'Lives sent to all friends' })
  async sendLifeToAll(@CurrentUser() user: Player) {
    return this.socialService.sendLifeToAll(user.id);
  }

  @Get('pending-lives')
  @ApiOperation({ summary: 'List unclaimed life gifts received' })
  @ApiResponse({ status: 200, description: 'Pending lives returned' })
  async getPendingLives(@CurrentUser() user: Player) {
    return this.socialService.getPendingLives(user.id);
  }

  @Post('claim-life')
  @ApiOperation({ summary: 'Claim a life gift (max 5 lives)' })
  @ApiResponse({ status: 201, description: 'Life claimed' })
  @ApiResponse({ status: 400, description: 'Lives already full' })
  async claimLife(
    @CurrentUser() user: Player,
    @Body() dto: ClaimLifeDto,
  ) {
    return this.socialService.claimLife(user.id, dto.gift_id);
  }

  // ─── Leaderboards ──────────────────────────────────────────

  @Get('leaderboard')
  @ApiOperation({ summary: 'Get leaderboard (global, friends, or weekly)' })
  @ApiQuery({ name: 'type', enum: ['global', 'friends', 'weekly'], required: true })
  @ApiResponse({ status: 200, description: 'Leaderboard returned' })
  async getLeaderboard(
    @CurrentUser() user: Player,
    @Query('type') type: string,
  ) {
    return this.socialService.getLeaderboard(user.id, type);
  }

  // ─── Challenges ─────────────────────────────────────────────

  @Post('challenge')
  @ApiOperation({ summary: 'Challenge a friend on a specific level' })
  @ApiResponse({ status: 201, description: 'Challenge sent' })
  async challengeFriend(
    @CurrentUser() user: Player,
    @Body() dto: ChallengeFriendDto,
  ) {
    return this.socialService.challengeFriend(
      user.id,
      dto.friend_id,
      dto.level_number,
    );
  }

  @Get('challenges')
  @ApiOperation({ summary: 'Get pending challenges received' })
  @ApiResponse({ status: 200, description: 'Challenges returned' })
  async getPendingChallenges(@CurrentUser() user: Player) {
    return this.socialService.getPendingChallenges(user.id);
  }

  // ─── Deep Links ────────────────────────────────────────────

  @Get('invite-link')
  @ApiOperation({ summary: 'Generate a deep link invitation URL' })
  @ApiResponse({ status: 200, description: 'Invite link generated' })
  async getInviteLink(@CurrentUser() user: Player) {
    return this.socialService.generateInviteLink(user.id);
  }

  @Get('resolve-invite')
  @ApiOperation({ summary: 'Resolve an invite code to inviter info' })
  @ApiQuery({ name: 'code', required: true })
  @ApiResponse({ status: 200, description: 'Invite code resolved' })
  @ApiResponse({ status: 404, description: 'Invalid invite code' })
  async resolveInvite(@Query('code') code: string) {
    return this.socialService.resolveInviteCode(code);
  }

  @Post('complete-challenge')
  @ApiOperation({ summary: 'Complete a challenge and claim reward (+25 cauris if won)' })
  @ApiResponse({ status: 201, description: 'Challenge completed, reward awarded if won' })
  @ApiResponse({ status: 404, description: 'Challenge not found or expired' })
  async completeChallenge(
    @CurrentUser() user: Player,
    @Body() dto: CompleteChallengeDto,
  ) {
    return this.socialService.completeChallenge(
      user.id,
      dto.challenger_id,
      dto.player_score,
    );
  }
}
