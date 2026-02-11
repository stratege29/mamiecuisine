import { IsString, IsNotEmpty } from 'class-validator';
import { ApiProperty } from '@nestjs/swagger';

export class LoginGuestDto {
  @ApiProperty({
    description: 'Unique device identifier',
    example: 'device_abc123xyz',
  })
  @IsString()
  @IsNotEmpty()
  device_id: string;
}
