import {
  Controller,
  Get,
  Post,
  Body,
  Param,
  Query,
  Headers,
  UseGuards,
} from '@nestjs/common';
import {
  ApiTags,
  ApiOperation,
  ApiResponse,
  ApiBearerAuth,
  ApiQuery,
} from '@nestjs/swagger';
import { PaystackService } from './paystack.service';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';
import { InitiatePaymentDto } from './dto';

@ApiTags('paystack')
@Controller('paystack')
export class PaystackController {
  constructor(private readonly paystackService: PaystackService) {}

  @Get('methods')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Get available payment methods (ordered by country)' })
  @ApiQuery({ name: 'country', required: false, description: 'ISO country code (e.g. CI, SN)' })
  @ApiResponse({ status: 200, description: 'Payment methods retrieved' })
  getAvailableMethods(@Query('country') country?: string) {
    return this.paystackService.getAvailableMethods(country);
  }

  @Get('products')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Get available products with XOF pricing' })
  @ApiResponse({ status: 200, description: 'Products retrieved' })
  getProducts() {
    return this.paystackService.getProducts();
  }

  @Post('initiate')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Initiate a Paystack payment (mobile money, card, or bank transfer)' })
  @ApiResponse({ status: 201, description: 'Payment initiated — returns authorization URL' })
  @ApiResponse({ status: 400, description: 'Invalid product or payment failed' })
  async initiatePayment(
    @CurrentUser() user: Player,
    @Body() dto: InitiatePaymentDto,
  ) {
    return this.paystackService.initiatePayment(user.id, dto);
  }

  @Post('webhook')
  @ApiOperation({ summary: 'Paystack webhook endpoint (public, signature-verified)' })
  @ApiResponse({ status: 200, description: 'Webhook processed' })
  async handleWebhook(
    @Body() body: Record<string, any>,
    @Headers('x-paystack-signature') signature: string,
  ) {
    return this.paystackService.handleWebhook(body, signature);
  }

  @Get('status/:reference')
  @UseGuards(JwtAuthGuard)
  @ApiBearerAuth()
  @ApiOperation({ summary: 'Check payment status by reference' })
  @ApiResponse({ status: 200, description: 'Transaction status retrieved' })
  @ApiResponse({ status: 404, description: 'Transaction not found' })
  async checkStatus(
    @CurrentUser() user: Player,
    @Param('reference') reference: string,
  ) {
    return this.paystackService.checkStatus(user.id, reference);
  }
}
