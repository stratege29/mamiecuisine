import { IsString, IsIn, IsOptional } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class ValidateReceiptDto {
  @ApiProperty({ enum: ['google_play', 'app_store'] })
  @IsIn(['google_play', 'app_store'])
  store: string;

  @ApiProperty({ example: 'cauris_500' })
  @IsString()
  product_id: string;

  @ApiProperty({ description: 'Purchase token (Google) or receipt data (Apple)' })
  @IsString()
  receipt_data: string;

  @ApiProperty({ required: false })
  @IsOptional()
  @IsString()
  transaction_id?: string;
}
