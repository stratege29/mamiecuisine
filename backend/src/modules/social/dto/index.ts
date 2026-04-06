import {
  IsString,
  IsUUID,
  IsInt,
  IsIn,
  IsPositive,
  Length,
  Matches,
} from 'class-validator';
import { ApiProperty, ApiPropertyOptional } from '@nestjs/swagger';

export class AddFriendDto {
  @ApiProperty({ description: 'Friend code (6 alphanumeric characters)', example: 'ABC123' })
  @IsString()
  @Length(6, 6)
  @Matches(/^[A-Z0-9]{6}$/, { message: 'Friend code must be 6 uppercase alphanumeric characters' })
  friend_code: string;
}

export class AcceptFriendDto {
  @ApiProperty({ description: 'UUID of the player who sent the request' })
  @IsUUID()
  requester_id: string;
}

export class SendLifeDto {
  @ApiProperty({ description: 'UUID of the friend to send a life to' })
  @IsUUID()
  friend_id: string;
}

export class ClaimLifeDto {
  @ApiProperty({ description: 'UUID of the life gift to claim' })
  @IsUUID()
  gift_id: string;
}

export class ChallengeFriendDto {
  @ApiProperty({ description: 'UUID of the friend to challenge' })
  @IsUUID()
  friend_id: string;

  @ApiProperty({ description: 'Level number for the challenge', example: 5 })
  @IsInt()
  @IsPositive()
  level_number: number;
}

export class FacebookFriendsDto {
  @ApiProperty({
    description: 'List of Facebook friend IDs from the Graph API',
    type: [String],
  })
  @IsString({ each: true })
  facebook_ids: string[];
}

export class CompleteChallengeDto {
  @ApiProperty({ description: 'UUID of the challenger' })
  @IsUUID()
  challenger_id: string;

  @ApiProperty({ description: 'Player score on the challenged level' })
  @IsInt()
  @IsPositive()
  player_score: number;
}
