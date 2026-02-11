import { IsUUID, IsInt, IsEnum, IsPositive, Min, Max, IsOptional, IsObject } from 'class-validator';
import { ApiProperty, ApiPropertyOptional } from '@nestjs/swagger';

export enum GameStatus {
  COMPLETED = 'completed',
  FAILED = 'failed',
  ABANDONED = 'abandoned',
}

export class EndGameDto {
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

  @ApiProperty({
    description: 'Kitchen score',
    example: 5000,
    minimum: 0,
  })
  @IsInt()
  @Min(0)
  kitchen_score: number;

  @ApiProperty({
    description: 'Stars earned (0-3)',
    example: 3,
    minimum: 0,
    maximum: 3,
  })
  @IsInt()
  @Min(0)
  @Max(3)
  stars_earned: number;

  @ApiProperty({
    description: 'Number of dishes produced',
    example: 5,
    minimum: 0,
  })
  @IsInt()
  @Min(0)
  dishes_produced: number;

  @ApiPropertyOptional({
    description: 'Ingredients collected (JSONB object)',
    example: { Atieke: 2, Poulet: 1, Tomate: 3 },
  })
  @IsOptional()
  @IsObject()
  ingredients_collected?: Record<string, number>;

  @ApiPropertyOptional({
    description: 'Market budget spent',
    example: 80,
    minimum: 0,
  })
  @IsOptional()
  @IsInt()
  @Min(0)
  market_budget_spent?: number;

  @ApiPropertyOptional({
    description: 'Game duration in seconds',
    example: 180,
    minimum: 0,
  })
  @IsOptional()
  @IsInt()
  @Min(0)
  duration_seconds?: number;
}
