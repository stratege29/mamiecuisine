import { IsString, IsIn } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class RegisterDeviceTokenDto {
  @ApiProperty({ description: 'FCM device token' })
  @IsString()
  device_token: string;

  @ApiProperty({
    description: 'Device platform',
    enum: ['android', 'ios'],
  })
  @IsString()
  @IsIn(['android', 'ios'])
  platform: string;
}

export class RemoveDeviceTokenDto {
  @ApiProperty({ description: 'FCM device token to remove' })
  @IsString()
  device_token: string;
}
