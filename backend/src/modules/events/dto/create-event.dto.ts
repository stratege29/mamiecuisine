import {
  IsString,
  IsDateString,
  IsBoolean,
  IsOptional,
  IsArray,
  IsInt,
  Min,
  ValidateNested,
} from 'class-validator';
import { Type } from 'class-transformer';
import { ApiProperty } from '@nestjs/swagger';

export class EventRewardDto {
  @ApiProperty({ description: 'Day or threshold to unlock this reward', example: 1 })
  @IsInt()
  @Min(1)
  day: number;

  @ApiProperty({ description: 'Cauris amount for this reward', example: 100 })
  @IsInt()
  @Min(0)
  cauris: number;

  /**
   * Optional item reward key. Supported item types:
   *
   * Power-ups:
   *   'OeilDeMamie', 'Melangeur', 'Adjovan', 'Kankankan', 'SelDuVillage'
   *
   * Cosmetics:
   *   'skin_noel', 'skin_tabaski', 'skin_independence',
   *   'avatar_frame_gold', 'title_master_chef'
   */
  @ApiProperty({
    description:
      'Optional item reward key. ' +
      "Power-ups: 'OeilDeMamie', 'Melangeur', 'Adjovan', 'Kankankan', 'SelDuVillage'. " +
      "Cosmetics: 'skin_noel', 'skin_tabaski', 'skin_independence', 'avatar_frame_gold', 'title_master_chef'.",
    required: false,
    example: 'OeilDeMamie',
  })
  @IsOptional()
  @IsString()
  item?: string;
}

export class CreateEventDto {
  @ApiProperty({ description: 'Unique event key identifier', example: 'plat_de_la_semaine_garba_2026' })
  @IsString()
  event_key: string;

  @ApiProperty({ description: 'Display title for the event', example: 'Plat de la Semaine: Garba' })
  @IsString()
  title: string;

  @ApiProperty({
    description: 'Description of the event',
    example: 'Completez 7 niveaux cette semaine pour gagner des recompenses!',
  })
  @IsString()
  description: string;

  @ApiProperty({ description: 'Start date in ISO format', example: '2026-02-16T00:00:00Z' })
  @IsDateString()
  start_date: string;

  @ApiProperty({ description: 'End date in ISO format', example: '2026-02-23T23:59:59Z' })
  @IsDateString()
  end_date: string;

  @ApiProperty({
    description: 'List of rewards for this event',
    type: [EventRewardDto],
  })
  @IsArray()
  @ValidateNested({ each: true })
  @Type(() => EventRewardDto)
  rewards: EventRewardDto[];

  @ApiProperty({ description: 'Whether the event is active', required: false, default: true })
  @IsOptional()
  @IsBoolean()
  is_active?: boolean;
}
