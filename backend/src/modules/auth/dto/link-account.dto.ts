import { IsString, IsNotEmpty, IsEnum } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export enum SocialProvider {
  GOOGLE = 'google',
  FACEBOOK = 'facebook',
  APPLE = 'apple',
}

export class LinkAccountDto {
  @ApiProperty({
    description: 'Firebase UID from social provider',
    example: 'firebase_google_abc123xyz',
  })
  @IsString()
  @IsNotEmpty()
  firebase_uid: string;

  @ApiProperty({
    description: 'Social provider type',
    enum: SocialProvider,
    example: SocialProvider.GOOGLE,
  })
  @IsEnum(SocialProvider)
  provider: SocialProvider;

  @ApiProperty({
    description: 'Firebase ID token for verification',
    example: 'eyJhbGciOiJSUzI1NiIsImtpZCI6...',
  })
  @IsString()
  @IsNotEmpty()
  firebase_token: string;

  @ApiProperty({
    description: 'Display name from social provider (optional)',
    example: 'John Doe',
    required: false,
  })
  @IsString()
  @IsNotEmpty()
  display_name?: string;
}
