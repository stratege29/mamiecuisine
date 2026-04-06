import { Controller, Get, Post, Body, Query, Req, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth, ApiQuery } from '@nestjs/swagger';
import { Request } from 'express';
import { EconomyService } from './economy.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';
import { PurchaseDto, RewardAdDto } from './dto';

@ApiTags('economy')
@Controller('economy')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class EconomyController {
  constructor(private readonly economyService: EconomyService) {}

  @Get('balance')
  @ApiOperation({ summary: 'Get player cauris balance' })
  @ApiResponse({ status: 200, description: 'Balance retrieved successfully' })
  async getBalance(@CurrentUser() user: Player) {
    return this.economyService.getBalance(user.id);
  }

  @Get('transactions')
  @ApiOperation({ summary: 'Get player transaction history' })
  @ApiResponse({ status: 200, description: 'Transactions retrieved successfully' })
  @ApiQuery({ name: 'limit', required: false, type: Number, example: 50 })
  async getTransactions(
    @CurrentUser() user: Player,
    @Query('limit') limitStr?: string,
  ) {
    const limit = limitStr ? parseInt(limitStr, 10) : 50;
    return this.economyService.getTransactions(user.id, isNaN(limit) ? 50 : limit);
  }

  @Post('purchase')
  @ApiOperation({ summary: 'Purchase a power-up or legendary item' })
  @ApiResponse({ status: 201, description: 'Item purchased successfully' })
  @ApiResponse({ status: 400, description: 'Insufficient balance or invalid item' })
  async purchaseItem(@CurrentUser() user: Player, @Body() dto: PurchaseDto) {
    return this.economyService.purchaseItem(user.id, dto);
  }

  @Post('reward-ad')
  @ApiOperation({ summary: 'Claim reward for watching an ad' })
  @ApiResponse({ status: 201, description: 'Ad reward claimed successfully' })
  @ApiResponse({ status: 400, description: 'Invalid or expired token' })
  async rewardAd(@CurrentUser() user: Player, @Body() dto: RewardAdDto) {
    return this.economyService.rewardAd(user.id, dto);
  }

  @Post('credit-mamie')
  @ApiOperation({ summary: 'Claim Credit Mamie (low balance aid)' })
  @ApiResponse({ status: 201, description: 'Credit Mamie claimed successfully' })
  @ApiResponse({ status: 400, description: 'Balance too high or already claimed today' })
  async creditMamie(@CurrentUser() user: Player) {
    return this.economyService.creditMamie(user.id);
  }

  @Get('daily-reward')
  @ApiOperation({ summary: 'Get daily reward status' })
  @ApiResponse({ status: 200, description: 'Daily reward status retrieved' })
  async getDailyRewardStatus(@CurrentUser() user: Player) {
    return this.economyService.getDailyRewardStatus(user.id);
  }

  @Post('daily-reward/claim')
  @ApiOperation({ summary: 'Claim daily reward' })
  @ApiResponse({ status: 201, description: 'Daily reward claimed successfully' })
  @ApiResponse({ status: 400, description: 'Already claimed today' })
  async claimDailyReward(@CurrentUser() user: Player) {
    return this.economyService.claimDailyReward(user.id);
  }

  @Get('ad-token')
  @ApiOperation({ summary: 'Generate a new ad reward token' })
  @ApiResponse({ status: 200, description: 'Ad token generated' })
  async generateAdToken(@CurrentUser() user: Player) {
    return this.economyService.generateAdToken(user.id);
  }

  @Post('ad-impression')
  @ApiOperation({ summary: 'Log an ad impression (rewarded or interstitial)' })
  @ApiResponse({ status: 201, description: 'Ad impression logged' })
  async logAdImpression(
    @CurrentUser() user: Player,
    @Body() body: { ad_type: string; placement: string },
  ) {
    return this.economyService.logAdImpression(user.id, body.ad_type, body.placement);
  }

  @Get('detect-country')
  @ApiOperation({ summary: 'Detect player country from IP for payment method selection' })
  @ApiResponse({ status: 200, description: 'Country detected' })
  async detectCountry(@Req() req: Request) {
    return this.economyService.detectCountry(req);
  }
}
