import { IsString } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class RewardAdDto {
  @ApiProperty({ description: 'Single-use ad reward token' })
  @IsString()
  ad_token: string;
}
