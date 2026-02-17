import { IsString, IsIn, IsOptional } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class InitiatePaymentDto {
  @ApiProperty({ example: 'cauris_500' })
  @IsString()
  product_id: string;

  @ApiProperty({ enum: ['orange_money', 'mtn_momo', 'wave'] })
  @IsIn(['orange_money', 'mtn_momo', 'wave'])
  payment_method: string;

  @ApiProperty({ required: false, description: 'Phone number for USSD push' })
  @IsOptional()
  @IsString()
  phone_number?: string;
}
