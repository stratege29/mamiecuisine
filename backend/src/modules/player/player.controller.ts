import { Controller, Get, Patch, Body, UseGuards } from '@nestjs/common';
import { ApiTags, ApiOperation, ApiResponse, ApiBearerAuth } from '@nestjs/swagger';
import { PlayerService } from './player.service';
import { UpdateProfileDto } from './dto';
import { JwtAuthGuard } from '../auth/guards/jwt-auth.guard';
import { CurrentUser } from '../auth/decorators';
import { Player } from '@database/entities';

@ApiTags('player')
@Controller('player')
@UseGuards(JwtAuthGuard)
@ApiBearerAuth()
export class PlayerController {
  constructor(private readonly playerService: PlayerService) {}

  @Get('me')
  @ApiOperation({ summary: 'Get current player profile' })
  @ApiResponse({ status: 200, description: 'Player profile retrieved successfully' })
  async getProfile(@CurrentUser() user: Player) {
    return this.playerService.getProfile(user.id);
  }

  @Patch('profile')
  @ApiOperation({ summary: 'Update player profile' })
  @ApiResponse({ status: 200, description: 'Profile updated successfully' })
  async updateProfile(@CurrentUser() user: Player, @Body() dto: UpdateProfileDto) {
    return this.playerService.updateProfile(user.id, dto);
  }
}
