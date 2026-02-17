import { IsUUID, IsInt, Min } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class ClaimEventDto {
  @ApiProperty({ description: 'Event UUID' })
  @IsUUID()
  event_id: string;

  @ApiProperty({ description: 'Index of the reward to claim', example: 0 })
  @IsInt()
  @Min(0)
  reward_index: number;
}
