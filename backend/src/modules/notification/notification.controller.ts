import {
  Controller,
  Post,
  Delete,
  Body,
  UseGuards,
} from '@nestjs/common';
import {
  ApiTags,
  ApiOperation,
  ApiResponse,
  ApiBearerAuth,
} from '@nestjs/swagger';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators/current-user.decorator';
import { Player } from '@database/entities';
import { NotificationService } from './notification.service';
import { RegisterDeviceTokenDto, RemoveDeviceTokenDto } from './dto';

@ApiTags('notifications')
@Controller('notifications')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class NotificationController {
  constructor(private readonly notificationService: NotificationService) {}

  @Post('register-token')
  @ApiOperation({ summary: 'Register FCM device token for push notifications' })
  @ApiResponse({ status: 201, description: 'Device token registered' })
  async registerToken(
    @CurrentUser() user: Player,
    @Body() dto: RegisterDeviceTokenDto,
  ) {
    return this.notificationService.registerDeviceToken(
      user.id,
      dto.device_token,
      dto.platform,
    );
  }

  @Delete('remove-token')
  @ApiOperation({ summary: 'Remove an FCM device token' })
  @ApiResponse({ status: 200, description: 'Device token removed' })
  async removeToken(
    @CurrentUser() user: Player,
    @Body() dto: RemoveDeviceTokenDto,
  ) {
    return this.notificationService.removeDeviceToken(
      user.id,
      dto.device_token,
    );
  }
}
