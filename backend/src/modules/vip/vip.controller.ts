import { Controller, Get, Post, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth } from '@nestjs/swagger';
import { VipService } from './vip.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';

@ApiTags('vip')
@Controller('vip')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class VipController {
  constructor(private readonly vipService: VipService) {}

  @Get('status')
  @ApiOperation({ summary: 'Get VIP status and benefits' })
  @ApiResponse({ status: 200, description: 'VIP status retrieved successfully' })
  async getStatus(@CurrentUser() user: Player) {
    return this.vipService.getStatus(user.id);
  }

  @Post('claim-daily')
  @ApiOperation({ summary: 'Claim VIP daily 100 cauris bonus' })
  @ApiResponse({ status: 201, description: 'Daily bonus claimed successfully' })
  @ApiResponse({ status: 400, description: 'Not VIP or already claimed today' })
  async claimDailyBonus(@CurrentUser() user: Player) {
    return this.vipService.claimDailyBonus(user.id);
  }

  @Post('claim-legendary')
  @ApiOperation({ summary: 'Claim VIP weekly random legendary item' })
  @ApiResponse({ status: 201, description: 'Weekly legendary claimed successfully' })
  @ApiResponse({ status: 400, description: 'Not VIP or already claimed this week' })
  async claimWeeklyLegendary(@CurrentUser() user: Player) {
    return this.vipService.claimWeeklyLegendary(user.id);
  }
}
