import {
  Controller,
  Get,
  Post,
  Body,
  Param,
  UseGuards,
} from '@nestjs/common';
import {
  ApiTags,
  ApiOperation,
  ApiResponse,
  ApiBearerAuth,
} from '@nestjs/swagger';
import { CinetPayService } from './cinetpay.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';
import { InitiatePaymentDto } from './dto';

@ApiTags('cinetpay')
@Controller('cinetpay')
export class CinetPayController {
  constructor(private readonly cinetpayService: CinetPayService) {}

  @Get('methods')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Get available mobile money payment methods' })
  @ApiResponse({ status: 200, description: 'Payment methods retrieved' })
  getAvailableMethods() {
    return this.cinetpayService.getAvailableMethods();
  }

  @Post('initiate')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Initiate a CinetPay mobile money payment' })
  @ApiResponse({ status: 201, description: 'Payment initiated successfully' })
  @ApiResponse({ status: 400, description: 'Invalid product or payment failed' })
  async initiatePayment(
    @CurrentUser() user: Player,
    @Body() dto: InitiatePaymentDto,
  ) {
    return this.cinetpayService.initiatePayment(user.id, dto);
  }

  @Post('webhook')
  @ApiOperation({ summary: 'CinetPay webhook endpoint (public)' })
  @ApiResponse({ status: 200, description: 'Webhook processed' })
  async handleWebhook(@Body() body: Record<string, any>) {
    return this.cinetpayService.handleWebhook(body);
  }

  @Get('status/:transactionId')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Check CinetPay transaction status' })
  @ApiResponse({ status: 200, description: 'Transaction status retrieved' })
  @ApiResponse({ status: 404, description: 'Transaction not found' })
  async checkStatus(
    @CurrentUser() user: Player,
    @Param('transactionId') transactionId: string,
  ) {
    return this.cinetpayService.checkStatus(user.id, transactionId);
  }
}
