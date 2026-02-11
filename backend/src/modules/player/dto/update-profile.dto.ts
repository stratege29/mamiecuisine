import { IsString, IsOptional, MaxLength } from 'class-validator';
import { ApiPropertyOptional } from '@nestjs/swagger';

export class UpdateProfileDto {
  @ApiPropertyOptional({
    description: 'Player display name',
    example: 'MamieCuisine2024',
    maxLength: 50,
  })
  @IsString()
  @IsOptional()
  @MaxLength(50)
  display_name?: string;

  @ApiPropertyOptional({
    description: 'Avatar identifier',
    example: 'avatar_01',
  })
  @IsString()
  @IsOptional()
  avatar_id?: string;
}
