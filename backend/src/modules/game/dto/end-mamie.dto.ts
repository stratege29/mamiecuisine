import { IsUUID, IsInt, IsString, IsEnum, Min, Max } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';
import { GameStatus } from './end-game.dto';

export class EndMamieDto {
  @ApiProperty({
    description: 'Game session UUID',
    example: '123e4567-e89b-12d3-a456-426614174000',
  })
  @IsUUID()
  session_id: string;

  @ApiProperty({
    description: 'Game status',
    enum: GameStatus,
    example: GameStatus.COMPLETED,
  })
  @IsEnum(GameStatus)
  status: GameStatus;

  @ApiProperty({ description: 'Mamie challenge score', example: 500 })
  @IsInt()
  @Min(0)
  mamie_score: number;

  @ApiProperty({ description: 'Mamie stars earned (0-3)', example: 2 })
  @IsInt()
  @Min(0)
  @Max(3)
  mamie_stars: number;

  @ApiProperty({ description: 'Constraint type', example: 'rhythm_easy' })
  @IsString()
  constraint_type: string;

  @ApiProperty({ description: 'Duration in seconds', example: 60 })
  @IsInt()
  @Min(0)
  duration_seconds: number;
}
