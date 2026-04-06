import { IsString, IsOptional, IsIn, IsEmail } from 'class-validator';
import { ApiProperty, ApiPropertyOptional } from '@nestjs/swagger';

export class InitiatePaymentDto {
  @ApiProperty({ example: 'cauris_500', description: 'Product ID from catalog' })
  @IsString()
  product_id: string;

  @ApiProperty({
    enum: ['mobile_money', 'card', 'bank_transfer'],
    description: 'Payment channel',
  })
  @IsIn(['mobile_money', 'card', 'bank_transfer'])
  payment_channel: string;

  @ApiPropertyOptional({ description: 'Email for Paystack (auto-generated if not provided)' })
  @IsOptional()
  @IsEmail()
  email?: string;
}
