import { IsInt, IsPositive, Min } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class StartGameDto {
  @ApiProperty({
    description: 'Level number to play',
    example: 1,
    minimum: 1,
  })
  @IsInt()
  @IsPositive()
  @Min(1)
  level_number: number;
}
