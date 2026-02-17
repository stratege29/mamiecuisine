import { IsString, IsInt, IsPositive, IsIn } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class PurchaseDto {
  @ApiProperty({ enum: ['power_up', 'legendary'] })
  @IsString()
  @IsIn(['power_up', 'legendary'])
  item_type: string;

  @ApiProperty({ example: 'pousse_pousse' })
  @IsString()
  item_name: string;

  @ApiProperty({ example: 1, minimum: 1 })
  @IsInt()
  @IsPositive()
  quantity: number;
}
