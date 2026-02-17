import { Controller, Get, Post, Body, Query, ParseIntPipe, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth, ApiQuery } from '@nestjs/swagger';
import { IapService } from './iap.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';
import { ValidateReceiptDto } from './dto';

@ApiTags('iap')
@Controller('iap')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class IapController {
  constructor(private readonly iapService: IapService) {}

  @Post('validate')
  @ApiOperation({ summary: 'Validate a store receipt and credit IAP purchase' })
  @ApiResponse({ status: 201, description: 'Receipt validated and purchase credited' })
  @ApiResponse({ status: 400, description: 'Invalid receipt or duplicate purchase' })
  async validateReceipt(@CurrentUser() user: Player, @Body() dto: ValidateReceiptDto) {
    return this.iapService.validateReceipt(user.id, dto);
  }

  @Get('products')
  @ApiOperation({ summary: 'Get available IAP products catalog' })
  @ApiResponse({ status: 200, description: 'Product catalog retrieved successfully' })
  async getProducts() {
    return this.iapService.getProducts();
  }

  @Get('history')
  @ApiOperation({ summary: 'Get player IAP purchase history' })
  @ApiResponse({ status: 200, description: 'Purchase history retrieved successfully' })
  @ApiQuery({ name: 'limit', required: false, type: Number, example: 50 })
  async getHistory(
    @CurrentUser() user: Player,
    @Query('limit', new ParseIntPipe({ optional: true })) limit?: number,
  ) {
    return this.iapService.getHistory(user.id, limit || 50);
  }
}
