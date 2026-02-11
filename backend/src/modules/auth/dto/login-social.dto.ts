import { IsString, IsNotEmpty, IsEnum, IsOptional } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class LoginSocialDto {
  @ApiProperty({
    description: 'Firebase UID from social provider',
    example: 'firebase_uid_google_123',
  })
  @IsString()
  @IsNotEmpty()
  firebase_uid: string;

  @ApiProperty({
    description: 'Firebase ID token',
    example: 'eyJhbGciOiJSUzI1NiIsImtpZCI6...',
  })
  @IsString()
  @IsNotEmpty()
  firebase_token: string;

  @ApiProperty({
    description: 'Social provider',
    enum: ['google', 'facebook', 'apple'],
    example: 'google',
  })
  @IsEnum(['google', 'facebook', 'apple'])
  provider: string;

  @ApiProperty({
    description: 'Display name',
    example: 'Mamie Player',
    required: false,
  })
  @IsString()
  @IsOptional()
  display_name?: string;
}
