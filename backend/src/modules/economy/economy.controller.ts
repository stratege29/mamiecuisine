import { Controller, Get, Query, ParseIntPipe, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth, ApiQuery } from '@nestjs/swagger';
import { EconomyService } from './economy.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';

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
    @Query('limit', new ParseIntPipe({ optional: true })) limit?: number,
  ) {
    return this.economyService.getTransactions(user.id, limit || 50);
  }
}
